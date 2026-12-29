# Builds the plugin and runs all of its tests. It takes a minute or two.
#
#   powershell -NoProfile -ExecutionPolicy Bypass -File tests\RunTests.ps1
#
# The tests use the plugin's real dialogs, and the plugin in a real KeePass, on hidden desktops, so that no windows are
# seen. They only use a temporary folder, with keys made for the test and copies of KeePass with settings of their own.
# If something fails, that folder is kept. Needs Windows PowerShell and ssh-keygen. RecoveryTest.ps1 needs more, and is
# skipped without it.
param(
    [string]$Only = '*',                   # The names of the tests to run, such as "dialog cancel-*" or "save *".
    [string]$KeePassDir = $env:KeePassDir, # Or else the KeePass that the build downloads.
    [string]$AgeDir = "$env:ProgramFiles\bin",
    [int]$Parallel = [Math]::Max(2, [Math]::Min(8, [Environment]::ProcessorCount / 2)),
    [switch]$NoFileTransactions            # Turns off the option "Use file transactions for writing databases".
)

Set-StrictMode -Version 2
$ErrorActionPreference = 'Stop'
$repository = Split-Path $PSScriptRoot
$timeout = 120 # Seconds for each test.

function Invoke-Build([string]$Project, [string]$BuildKeePassDir) {
    $arguments = @('build', $Project, '-c', 'Release', '-nologo', '-v', 'quiet')
    if ($BuildKeePassDir) { $arguments += "-p:KeePassDir=$BuildKeePassDir" }
    & dotnet $arguments | Out-Host
    if ($LASTEXITCODE -ne 0) { throw "Building $Project failed." }
}

Invoke-Build "$repository\KeePassagePlugin.slnx" $KeePassDir

if (-not $KeePassDir) {
    $project = [xml](Get-Content "$repository\KeePassagePlugin\KeePassagePlugin.csproj")
    $KeePassDir = "$repository\.keepass\KeePass-" + $project.SelectSingleNode('//KeePassVersion').InnerText
}

Invoke-Build "$PSScriptRoot\Tests.slnx" $KeePassDir

$package = "$repository\KeePassagePlugin\bin\package\KeePassage"
$hiddenRun = "$PSScriptRoot\HiddenRun\bin\Release\net48\HiddenRun.exe"
$dialogTests = "$PSScriptRoot\DialogTests\bin\Release\net48\DialogTests.exe"
$root = Join-Path ([IO.Path]::GetTempPath()) ('KeePassageTests-' + [Guid]::NewGuid())
$null = New-Item -ItemType Directory $root
$oldPath = $env:PATH

# Starts a program for the test in $folder, hidden, with what it writes going to files there.
function Start-Hidden([string]$Program, [string[]]$Arguments) {
    $quoted = $Arguments | ForEach-Object { '"' + $_ + '"' }
    $process = Start-Process $Program $quoted -PassThru -WindowStyle Hidden `
        -RedirectStandardOutput "$folder\output.txt" -RedirectStandardError "$folder\errors.txt"
    $null = $process.Handle # Without this, there is no exit code later.
    return $process
}

function Start-DialogTest([string]$Group) {
    return Start-Hidden $hiddenRun @($timeout, $dialogTests, $Group, $folder)
}

# Identities says which keys have identities stored beside them: see AgeKey.cs.
function Start-SaveTest([string]$Group, [string]$Identities) {
    $keePass = "$folder\KeePass"
    $null = New-Item -ItemType Directory "$keePass\Plugins", "$folder\files"
    Get-ChildItem $KeePassDir -Exclude 'Plugins', '*.config.xml' | Copy-Item -Destination $keePass -Recurse
    Copy-Item $package "$keePass\Plugins" -Recurse
    # KeePass only loads a plugin if it can find the DLLs that it uses, and this one uses the plugin's AgeSharp.dll.
    Copy-Item "$PSScriptRoot\SaveTests\bin\Release\net48\SaveTests.dll" "$keePass\Plugins\KeePassage"
    Set-Content "$keePass\KeePass.config.xml" -Encoding UTF8 @"
<?xml version="1.0" encoding="utf-8"?>
<Configuration>
  <Meta><PreferUserConfiguration>false</PreferUserConfiguration></Meta>
  <Application><Start>
    <CheckForUpdate>false</CheckForUpdate>
    <CheckForUpdateConfigured>true</CheckForUpdateConfigured>
    <OpenLastFile>false</OpenLastFile>
  </Start><UseTransactedFileWrites>$("$(-not $NoFileTransactions)".ToLower())</UseTransactedFileWrites></Application>
  <Integration><LimitToSingleInstance>false</LimitToSingleInstance></Integration>
</Configuration>
"@
    $env:SAVETESTS_GROUP = $Group
    $env:SAVETESTS_IDENTITIES = $Identities
    $env:SAVETESTS_FOLDER = "$folder\files"
    return Start-Hidden $hiddenRun @($timeout, "$keePass\KeePass.exe", "-cfg-local:$keePass\KeePass.config.xml")
}

function Start-RecoveryTest {
    return Start-Hidden 'powershell' @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File',
        "$PSScriptRoot\RecoveryTest.ps1", '-KeePassDir', $KeePassDir, '-AgeDir', $AgeDir, '-PluginDir', $package)
}

$passed = $false

try {
    # The stand-in plugin comes first in the PATH, so that no real one is started.
    $null = New-Item -ItemType Directory "$root\path"
    Copy-Item "$PSScriptRoot\FakePlugin\bin\Release\net48\age-plugin-kptest.exe" "$root\path"
    Copy-Item "$root\path\age-plugin-kptest.exe" "$root\path\age-plugin-yubikey.exe"
    $env:PATH = "$root\path;$oldPath"

    $dialogGroups = & $dialogTests list
    $tests = @(
        # The slowest first, so that none is left running alone at the end.
        foreach ($group in $dialogGroups | Where-Object { $_ -like 'create*' -or $_ -like 'store*' }) {
            @{ Name = "dialog $group"; Start = 'Start-DialogTest'; Arguments = @($group) }
        }
        foreach ($identities in 'all', 'odd', 'even') {
            foreach ($group in 'import', 'export', 'synchronize', 'save') {
                @{ Name = "save $group, identities stored for $identities keys"; Start = 'Start-SaveTest'
                    Arguments = @($group, $identities) }
            }
        }
        foreach ($group in $dialogGroups | Where-Object { $_ -notlike 'create*' -and $_ -notlike 'store*' }) {
            @{ Name = "dialog $group"; Start = 'Start-DialogTest'; Arguments = @($group) }
        }
        if (Test-Path "$AgeDir\age-plugin-batchpass.exe") {
            @{ Name = 'recovery'; Start = 'Start-RecoveryTest'; Arguments = @() }
        }
        else { Write-Host "skipped  recovery: there is no age-plugin-batchpass.exe in $AgeDir" }
    ) | Where-Object { $_.Name -like $Only }

    $waiting = New-Object System.Collections.Queue (, @($tests))
    $running = @()
    $failed = 0
    $checks = 0

    while ($waiting.Count -gt 0 -or $running.Count -gt 0) {
        while ($waiting.Count -gt 0 -and $running.Count -lt $Parallel) {
            $test = $waiting.Dequeue()
            $test.Folder = $folder = Join-Path $root ($test.Name -replace ',.*for', '' -replace ' ', '-')
            $null = New-Item -ItemType Directory $folder
            $arguments = $test.Arguments
            $test.Started = Get-Date
            $test.Process = & $test.Start @arguments
            $running += $test
        }

        Start-Sleep -Milliseconds 100

        foreach ($test in @($running | Where-Object { $_.Process.HasExited })) {
            $running = @($running | Where-Object { $_ -ne $test })
            $logPath = 'files\results.log', 'results.log', 'output.txt' | ForEach-Object { "$($test.Folder)\$_" } |
                Where-Object { Test-Path $_ } | Select-Object -First 1
            $log = @(Get-Content $logPath -Encoding UTF8)
            $ok = @($log -match '^\s*ok ').Count
            $checks += $ok

            if ($test.Process.ExitCode -eq 0 -and $ok -gt 0) { Write-Host "passed   $($test.Name) ($ok) $([int]((Get-Date) - $test.Started).TotalSeconds)s" }
            else {
                $failed++
                Write-Host "FAILED   $($test.Name) (exit code $($test.Process.ExitCode))" -ForegroundColor Red
                $log + @(Get-Content "$($test.Folder)\errors.txt") | ForEach-Object { Write-Host "    $_" }
            }
        }
    }

    if ($checks -eq 0) { throw "No tests are named $Only." }
    $passed = $failed -eq 0
}
finally {
    $env:PATH = $oldPath
    Remove-Item Env:\SAVETESTS_* -ErrorAction SilentlyContinue

    if ($passed) { Remove-Item -Recurse -Force $root }
    else { Write-Host "The files are in $root" }
}

if (-not $passed) { Write-Host "$failed failed" -ForegroundColor Red; exit 1 }
Write-Host "All passed: $checks checks in $(@($tests).Count) tests"
