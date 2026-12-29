# Builds the plugin and runs all of its tests. It takes less than a minute.
#
#   powershell -NoProfile -ExecutionPolicy Bypass -File tests\RunTests.ps1
#
# The tests use the plugin's real dialogs, on hidden desktops, so that no windows are seen. They only use a temporary
# folder. If something fails, it is kept. Needs Windows PowerShell.
param(
    [string]$Only = '*',                   # The names of the tests to run, such as "dialog passphrase*".
    [string]$KeePassDir = $env:KeePassDir, # Or else the KeePass that the build downloads.
    [int]$Parallel = [Math]::Max(2, [Math]::Min(8, [Environment]::ProcessorCount / 2))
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

$hiddenRun = "$PSScriptRoot\HiddenRun\bin\Release\net48\HiddenRun.exe"
$dialogTests = "$PSScriptRoot\DialogTests\bin\Release\net48\DialogTests.exe"
$root = Join-Path ([IO.Path]::GetTempPath()) ('KeePassageTests-' + [Guid]::NewGuid())
$null = New-Item -ItemType Directory $root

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

$passed = $false

try {
    $tests = @(
        foreach ($group in & $dialogTests list) {
            @{ Name = "dialog $group"; Start = 'Start-DialogTest'; Arguments = @($group) }
        }
    ) | Where-Object { $_.Name -like $Only }

    $waiting = New-Object System.Collections.Queue (, @($tests))
    $running = @()
    $failed = 0
    $checks = 0

    while ($waiting.Count -gt 0 -or $running.Count -gt 0) {
        while ($waiting.Count -gt 0 -and $running.Count -lt $Parallel) {
            $test = $waiting.Dequeue()
            $test.Folder = $folder = Join-Path $root ($test.Name -replace ' ', '-')
            $null = New-Item -ItemType Directory $folder
            $arguments = $test.Arguments
            $test.Started = Get-Date
            $test.Process = & $test.Start @arguments
            $running += $test
        }

        Start-Sleep -Milliseconds 100

        foreach ($test in @($running | Where-Object { $_.Process.HasExited })) {
            $running = @($running | Where-Object { $_ -ne $test })
            $log = @(Get-Content "$($test.Folder)\results.log" -Encoding UTF8)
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
    if ($passed) { Remove-Item -Recurse -Force $root }
    else { Write-Host "The files are in $root" }
}

if (-not $passed) { Write-Host "$failed failed" -ForegroundColor Red; exit 1 }
Write-Host "All passed: $checks checks in $(@($tests).Count) tests"
