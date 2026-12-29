# Building KeePassage

```
git submodule update --init
dotnet build -c Release
```

This needs Windows and the [.NET SDK](https://dotnet.microsoft.com/download), version 10 or later. KeePass doesn't have
to be installed: the build downloads its official portable version into `.keepass`, once, and checks it.

A Release build also makes, in `KeePassagePlugin\bin`:

- `package\KeePassage`: the plugin, the DLLs it needs, and their licenses.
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

This builds the plugin and runs all of its tests, on hidden desktops and in a temporary folder:

- [DialogTests](../tests/DialogTests) drives the plugin's dialogs, with a stand-in for age plugins
  ([FakePlugin](../tests/FakePlugin)).
- [SaveTests](../tests/SaveTests) is a KeePass plugin that tests this one in a real KeePass: that each database keeps
  the right `key.age` when its master key is changed, and when it is saved, synchronized, imported into or exported.
- [RecoveryTest.ps1](../tests/RecoveryTest.ps1) opens databases with age instead of the plugin. It is skipped if age
  isn't in `C:\Program Files\bin`, or the folder given with `-AgeDir`.

The first two use internal parts of KeePass and of the plugin, so a new version of KeePass can break them without
breaking the plugin. `-Only "save *"` runs only the tests with such names.
