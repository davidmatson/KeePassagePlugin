# Tests that a database protected by the plugin can be opened without it: decrypting its key.age with the age CLI must
# give a file that KeePass accepts as an ordinary key file. No windows are shown, and only a temporary folder is used.
#
#   dotnet build -c Release
#   powershell -NoProfile -ExecutionPolicy Bypass -File tests\RecoveryTest.ps1
#
# The databases are made and opened by the KeePassLib in KeePass.exe, and the keys by the plugin's own code. Needs
# Windows PowerShell (for .NET Framework), ssh-keygen, and age, age-keygen and age-plugin-batchpass in AgeDir.
param(
    [string]$KeePassDir = $env:KeePassDir, # Or else the KeePass that the build downloaded, or the installed one.
    [string]$AgeDir = "$env:ProgramFiles\bin",
    [string]$PluginDir = "$PSScriptRoot\..\KeePassagePlugin\bin\package\KeePassage"
)

Set-StrictMode -Version 2
$ErrorActionPreference = 'Stop'

if (-not $KeePassDir) {
    $KeePassDir = (Get-Item "$PSScriptRoot\..\.keepass\KeePass-*\KeePass.exe", "$env:ProgramFiles\KeePass\KeePass.exe" `
        -ErrorAction SilentlyContinue | Select-Object -First 1).DirectoryName
}

$env:PATH = "$AgeDir;$env:PATH"
$PluginDir = (Resolve-Path $PluginDir).Path
$instance = [Reflection.BindingFlags]'Instance, Public, NonPublic'
$failures = 0

function Assert-That([bool]$Condition, [string]$What) {
    if ($Condition) { Write-Host "  ok    $What" }
    else { Write-Host "  FAIL  $What" -ForegroundColor Red; $script:failures++ }
}

# Runs a program without PowerShell turning what it writes to stderr into errors.
function Invoke-Tool([string]$Name, [string[]]$Arguments) {
    $ErrorActionPreference = 'Continue'
    $output = & $Name @Arguments 2>&1 | ForEach-Object { "$_" }
    if ($LASTEXITCODE -ne 0) { throw "$Name failed: $output" }
}

$null = [Reflection.Assembly]::LoadFrom((Join-Path $KeePassDir 'KeePass.exe'))
$plugin = [Reflection.Assembly]::LoadFrom((Join-Path $PluginDir 'KeePassagePlugin.dll'))
$null = New-Object KeePassagePlugin.KeePassagePluginExt # Its constructor resolves the DLLs that ship with it.
$null = [Reflection.Assembly]::LoadFrom((Join-Path $PluginDir 'AgeSharp.dll'))

function New-Database([string]$Path, [AgeSharp.IRecipient[]]$Recipients, [string]$StoredIdentityFile) {
    # What KeyCreationForm does when OK is clicked.
    $creator = [Activator]::CreateInstance($plugin.GetType('KeePassagePlugin.KeyCreationFormResultProvider'), $true)
    $result = $creator.GetType().GetMethod('Create').Invoke($creator, [object[]](, $Recipients))
    $masterKey = $result.GetType().GetField('MasterKey').GetValue($result)

    if ($StoredIdentityFile) {
        # What the form does for an identity file that is to be stored in the database.
        $embedded = $plugin.GetType('KeePassagePlugin.EmbeddedIdentities')
        $noIdentities = New-Object 'System.Collections.Generic.List[AgeSharp.IIdentity]'
        $source = $embedded.GetMethod('FromFile').Invoke($null,
            [object[]]([IO.File]::ReadAllBytes($StoredIdentityFile), $noIdentities.PSObject.BaseObject, $null))
        $sources = [Array]::CreateInstance($source.GetType(), 1)
        $sources.SetValue($source, 0)
        $result.GetType().GetField('EmbeddedIdentities').SetValue($result,
            $embedded.GetMethod('Format').Invoke($null, [object[]](, $sources)))
    }

    # What KeePassageProvider.GetKey does with that, and KeePass with what GetKey returns. DirectKey is what tells
    # KeePass not to hash the key.
    $provider = [Activator]::CreateInstance($plugin.GetType('KeePassagePlugin.KeePassageProvider'), $true)
    $pendingKeys = $provider.GetType().GetField('pendingKeys', $instance).GetValue($provider)
    $null = $pendingKeys.GetType().GetMethod('Add').Invoke($pendingKeys, [object[]]$result.PSObject.BaseObject)
    $compositeKey = New-Object KeePassLib.Keys.CompositeKey
    $compositeKey.AddUserKey((New-Object KeePassLib.Keys.KcpCustomKey `
        $provider.Name, ([byte[]]$masterKey.Clone()), (-not $provider.DirectKey)))

    $ioInfo = [KeePassLib.Serialization.IOConnectionInfo]::FromPath($Path)
    $database = New-Object KeePassLib.PwDatabase
    $database.New($ioInfo, $compositeKey)
    $database.RootGroup.Notes = 'secret notes'

    # What the plugin's FileSaving handler does, and then the save itself.
    $null = $provider.GetType().GetMethod('AttachPendingKey').Invoke($provider, [object[]]$database.PSObject.BaseObject)
    $database.Save($null)
    $database.Close()
}

# Gets key.age from the file's header, which needs neither a key nor the plugin.
function Export-KeyDotAge([string]$DatabasePath, [string]$Path) {
    $ioInfo = [KeePassLib.Serialization.IOConnectionInfo]::FromPath($DatabasePath)
    $keyDotAge = [KeePassLib.PwDatabase]::LoadHeader($ioInfo).PublicCustomData.GetByteArray('key.age')
    [IO.File]::WriteAllBytes($Path, $keyDotAge)
}

function Test-OpensWithKeyFile([string]$DatabasePath, [string]$KeyFile) {
    $compositeKey = New-Object KeePassLib.Keys.CompositeKey
    $compositeKey.AddUserKey((New-Object KeePassLib.Keys.KcpKeyFile $KeyFile))
    $database = New-Object KeePassLib.PwDatabase

    try {
        $database.Open([KeePassLib.Serialization.IOConnectionInfo]::FromPath($DatabasePath), $compositeKey, $null)
        return $database.RootGroup.Notes -eq 'secret notes'
    }
    catch {
        if ($_.Exception.InnerException -isnot [KeePassLib.Keys.InvalidCompositeKeyException]) { throw }
        return $false
    }
    finally { $database.Close() }
}

function Test-Recovery([string]$Name, [AgeSharp.IRecipient[]]$Recipients, [string[][]]$AgeArguments) {
    Write-Host $Name
    $database = Join-Path $folder "$Name.kdbx"
    New-Database $database $Recipients
    Export-KeyDotAge $database "$database.key.age"

    foreach ($arguments in $AgeArguments) {
        $keyFile = "$database.key"
        Invoke-Tool age (@('-d') + $arguments + @('-o', $keyFile, "$database.key.age"))
        Assert-That ((Get-Item $keyFile).Length -eq 32) "age -d $($arguments[0]) gives 32 bytes"
        Assert-That (Test-OpensWithKeyFile $database $keyFile) 'the database opens with them as a key file'

        $wrongKey = [IO.File]::ReadAllBytes($keyFile)
        $wrongKey[31] = $wrongKey[31] -bxor 1
        [IO.File]::WriteAllBytes($keyFile, $wrongKey)
        Assert-That (-not (Test-OpensWithKeyFile $database $keyFile)) 'and not with one bit of them changed'
        Remove-Item $keyFile
    }
}

function Get-Recipient([string]$Text) { return [AgeSharp.Recipients]::ParseOne($Text, $null) }

$folder = Join-Path ([IO.Path]::GetTempPath()) ('KeePassage-' + [Guid]::NewGuid())
$null = New-Item -ItemType Directory $folder

try {
    $classic = Join-Path $folder 'classic.txt'
    $postQuantum = Join-Path $folder 'pq.txt'
    $ssh = Join-Path $folder 'id_ed25519'
    $sshRsa = Join-Path $folder 'id_rsa'
    Invoke-Tool age-keygen @('-pq=false', '-o', $classic)
    Invoke-Tool age-keygen @('-o', $postQuantum)
    Invoke-Tool ssh-keygen @('-q', '-t', 'ed25519', '-N', '""', '-f', $ssh)
    Invoke-Tool ssh-keygen @('-q', '-t', 'rsa', '-N', '""', '-f', $sshRsa)
    $classicRecipient = Get-Recipient (& age-keygen -y $classic)
    $postQuantumRecipient = Get-Recipient (& age-keygen -y $postQuantum)
    $sshRecipient = Get-Recipient ((Get-Content "$ssh.pub") -join '').Trim()
    $sshRsaRecipient = Get-Recipient ((Get-Content "$sshRsa.pub") -join '').Trim()

    Test-Recovery 'x25519' @($classicRecipient) @(, @('-i', $classic))
    Test-Recovery 'post-quantum' @($postQuantumRecipient) @(, @('-i', $postQuantum))
    Test-Recovery 'ssh-ed25519' @($sshRecipient) @(, @('-i', $ssh))
    Test-Recovery 'ssh-rsa' @($sshRsaRecipient) @(, @('-i', $sshRsa))
    Test-Recovery 'two recipients, either one' @($classicRecipient, $sshRecipient) @(@('-i', $classic), @('-i', $ssh))

    # Typing the passphrase needs a terminal; age-plugin-batchpass takes it from this variable instead.
    $env:AGE_PASSPHRASE = 'test ' + [Guid]::NewGuid()
    $passphrase = New-Object AgeSharp.Passphrase (, $env:AGE_PASSPHRASE.ToCharArray())
    Test-Recovery 'passphrase' @($passphrase) @(, @('-j', 'batchpass'))

    Write-Host 'identity file stored in the database'
    $protected = Join-Path $folder 'protected.txt'
    $database = Join-Path $folder 'stored.kdbx'
    Invoke-Tool age @('-e', '-j', 'batchpass', '-o', $protected, $postQuantum)
    New-Database $database @($postQuantumRecipient) $protected
    Export-KeyDotAge $database "$database.key.age"
    $header = [KeePassLib.PwDatabase]::LoadHeader([KeePassLib.Serialization.IOConnectionInfo]::FromPath($database))
    $stored = "$database.id.txt"
    [IO.File]::WriteAllBytes($stored, $header.PublicCustomData.GetByteArray('age.identities'))
    # With "-i $stored", age would ask for the passphrase in a terminal.
    Invoke-Tool age @('-d', '-j', 'batchpass', '-o', "$stored.decrypted", $stored)
    Assert-That ((Get-FileHash "$stored.decrypted").Hash -eq (Get-FileHash $postQuantum).Hash) 'age decrypts it'
    Invoke-Tool age @('-d', '-i', "$stored.decrypted", '-o', "$database.key", "$database.key.age")
    Assert-That (Test-OpensWithKeyFile $database "$database.key") 'and with it, the database opens'
}
finally {
    Remove-Item Env:\AGE_PASSPHRASE -ErrorAction SilentlyContinue
    Remove-Item -Recurse -Force $folder
}

if ($failures -gt 0) { Write-Host "$failures failed" -ForegroundColor Red; exit 1 }
Write-Host 'All passed'
