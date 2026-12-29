# Building KeePassage

```
git submodule update --init
dotnet build -c Release
```

This needs Windows and the [.NET SDK](https://dotnet.microsoft.com/download), version 10 or later. KeePass doesn't have
to be installed: the build downloads its official portable version into `.keepass`, once, and checks it.

A Release build also makes, in `KeePassagePlugin\bin`:

- `package\KeePassage`: the plugin and the DLLs it needs.
- `KeePassage.zip`: the same folder, zipped.

To build against an installed KeePass instead of downloading one, add `-p:KeePassDir="C:\Program Files\KeePass"`, or set
an environment variable named `KeePassDir`.

## Trying it

```
dotnet build KeePassagePlugin -t:RunKeePass
```

This builds the plugin and starts the downloaded KeePass with it. That copy keeps its own settings in `.keepass`. Close
it before running this again.

## Installing it

The plugin needs the KeePass version it was built against (`KeePassVersion` in the project file) or later. After a
Release build, close KeePass and run this from an administrator's prompt, in the repository's folder:

```
dotnet msbuild KeePassagePlugin -t:InstallPlugin
```

This installs into `C:\Program Files\KeePass`, or the folder in `KeePassDir`.

## Testing it

```
powershell -NoProfile -ExecutionPolicy Bypass -File tests\RunTests.ps1
```

This builds the plugin and runs all of its tests, on hidden desktops and in a temporary folder.
[DialogTests](../tests/DialogTests) drives the plugin's dialogs. It uses internal parts of the plugin.
