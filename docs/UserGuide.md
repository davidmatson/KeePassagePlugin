# KeePassage user guide

- [Creating a key](#creating-a-key)
- [Opening a database](#opening-a-database)
- [Backups](#backups)
- [Opening a database without the plugin](#opening-a-database-without-the-plugin)
- [Security notes](#security-notes)

## Creating a key

Create a database, or choose File > Change Master Key. In KeePass's dialog, turn on "Show expert options", turn on "Key
file/provider" and choose `age`. It can't be combined with a master password, a key file or a Windows user account. The
plugin then asks for a passphrase. KeePass's own rules for master passwords apply to it.

A changed master key takes effect when the database is saved.

## Opening a database

Choose `age` as the "Key file/provider" again, and enter the passphrase.

## Backups

If you forget the passphrase, nobody can open the database.

If you make copies with File > Export, choose the format "KeePass KDBX (2.x)". **Don't use "KeePass KDBX (2.34, Old
Format)"**: it leaves out `key.age`, so the plugin can't open the copy. If you gave the copy a new age key, nothing can.
If the copy has the same master key as the database, you can still open it as described below, with the database's
`key.age`.

## Opening a database without the plugin

The master key is an ordinary 32-byte key file, encrypted with age. With `key.age`, the
[age](https://github.com/FiloSottile/age) program and the passphrase, you can open the database in KeePass without this
plugin.

1. Get `key.age`. In KeePass with the plugin, open the database and choose Tools > "Export age-Encrypted Key (key.age)".
   It is encrypted the same way as in the database, so it can be kept with your backups. Export it again after
   changing the master key.

   KeePass without the plugin can get it out of the database file, without opening it. In Windows PowerShell:

   ```powershell
   $null = [Reflection.Assembly]::LoadFrom("C:\Program Files\KeePass\KeePass.exe")
   $file = [KeePassLib.Serialization.IOConnectionInfo]::FromPath("C:\full\path\Database.kdbx")
   $header = [KeePassLib.PwDatabase]::LoadHeader($file).PublicCustomData
   [IO.File]::WriteAllBytes("C:\full\path\key.age", $header.GetByteArray("key.age"))
   ```

2. Decrypt it:

   ```powershell
   age -d -o db.key key.age
   ```

   Use `-o` rather than `>`, which damages the key in Windows PowerShell. `db.key` must be exactly 32 bytes.
3. Open the database with `db.key` as the "Key file/provider", and no master password. KeePassXC can
   open it that way too.

`db.key` isn't encrypted: anyone who has it and the database can open it. Delete it when you are done, or change the
master key.

This was tested with KeePass 2.61 and age 1.4.0, with the passphrase given to age through age-plugin-batchpass rather
than typed. [RecoveryTest.ps1](../tests/RecoveryTest.ps1) repeats it.
It was also tested by hand with KeePassXC.

## Security notes

- Anyone who has the database file can read `key.age`, without opening the database. It doesn't show the master key.
- With a passphrase, an attacker who has the file can guess passphrases against `key.age`, at the cost of one run of
  scrypt each (with age's usual work factor, 18). KeePass's key derivation settings (File > Database Settings >
  Security) don't slow that down, so choose a strong passphrase.
- Changing the master key makes a new random key, but doesn't affect copies of the database that were saved before.
