# KeePassage

A plugin for [KeePass](https://keepass.info) 2.x that protects a database with [age](https://age-encryption.org) keys
instead of a master password.

![The plugin's dialog for creating a master key, with a YubiKey and a backup key as recipients](docs/CreateKey.png)

- **Several keys for one database**: for example, a YubiKey for every day, a second one, and a backup key in a safe.
  Any one of them opens it.
- **Kinds of keys**: age keys, including post-quantum ones, SSH keys, hardware such as a YubiKey through
  [age plugins](https://github.com/FiloSottile/awesome-age#plugins), or a passphrase.
- **Nothing extra to carry**: the encrypted key is in the database file. A YubiKey's identity file, or one that is
  protected with a passphrase, can be stored there too.
- **No lock-in**: with the `age` program and one of your keys, you can
  [open the database without this plugin](docs/UserGuide.md#opening-a-database-without-the-plugin).

## Before you use it

- **It is new, and nobody has audited it**, nor [the library](https://github.com/davidmatson/AgeSharpNetStandard) that
  it uses for age. That is a port of [AgeSharp](https://github.com/pscheid92/AgeSharp), which hasn't been audited
  either. Keep a backup of your database that opens without this plugin until you trust it.
- **If you lose every key, nobody can open the database.** Use at least two recipients.
- Only KeePass 2.x can open the database directly. Other programs, such as KeePassXC and the mobile apps, don't have
  this plugin.

## Installing

You need KeePass 2.61 or later, on Windows. It is tested with KeePass 2.61 on Windows 11.

1. Download `KeePassage.zip` from the [latest release](https://github.com/davidmatson/KeePassagePlugin/releases/latest).
2. In KeePass, choose Tools > Plugins > Open Folder, and then close KeePass.
3. Unzip the file into that folder, so that it has a folder named `KeePassage` with the DLLs in it.
4. Start KeePass.

To update, replace the `KeePassage` folder. KeePass's own update check, Help > Check for Updates, tells you about new
versions of the plugin too. To uninstall, first change the master key of every database that uses the plugin, and then
delete the folder.

## Quick start

This protects a new database with an age key in a file, and is a good way to try the plugin. Anyone who has that file can
open the database.

1. Install age, and make a key:

   ```powershell
   winget install FiloSottile.age
   age-keygen -o key.txt
   ```

2. In KeePass, choose File > New. In the dialog for the master key, turn off "Master password", turn on "Show expert
   options", turn on "Key file/provider" and choose `age`.
3. In the plugin's dialog, choose "Add Recipients from Identity File", and then `key.txt`. Add any other recipients too.
4. Save the database, close it and open it again. Choose `age` as the "Key file/provider". The key file is in the list
   already.

The [user guide](docs/UserGuide.md) has the rest:

- [Using a YubiKey](docs/UserGuide.md#using-a-yubikey)
- [Storing identity files in the database](docs/UserGuide.md#storing-identities-in-the-database), so that opening it on
  another computer doesn't need them
- [Backups](docs/UserGuide.md#backups), and changing the keys later
- [Security notes](docs/UserGuide.md#security-notes)

## How it works

The plugin is a key provider. It gives the database a random 256-bit master key, encrypts that with age to your
recipients, and stores the result in the database file's unencrypted header. To open the database, it decrypts the
master key with one of your identities. KeePass does the rest as always.

## Building

See [Building KeePassage](docs/Building.md).

## License

[MIT](LICENSE). The libraries that it comes with have [licenses of their own](KeePassagePlugin/ThirdPartyNotices.txt).
