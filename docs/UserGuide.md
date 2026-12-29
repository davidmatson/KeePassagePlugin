# KeePassage user guide

- [Creating a key](#creating-a-key)
- [Opening a database](#opening-a-database)
- [Backups](#backups)
- [Opening a database without the plugin](#opening-a-database-without-the-plugin)
- [Security notes](#security-notes)

## Creating a key

Create a database, or choose File > Change Master Key. In KeePass's dialog, turn on "Show expert options", turn on "Key
file/provider" and choose `age`. It can't be combined with a master password, a key file or a Windows user account. The
plugin then asks for one of:

- **Recipients**. Any one of them will be able to open the database.
  - *Add Recipients*: paste one or more, one per line: `age1...` or `age1pq1...` keys, or SSH public keys
    (`ssh-ed25519` or `ssh-rsa`).
  - *Add Recipients File*: a file of the same, such as an SSH `.pub` file. Lines that start with `#` are ignored.
  - *Add Recipients from Identity File*: an age identity file, which may be protected with a passphrase, or an SSH
    private key. Only its public keys are used.
- **A passphrase**, on its own: age can't combine one with recipients. KeePass's own rules for master passwords apply.

The order of the recipients is the order their identities are tried in when opening the database, so put the most
convenient first.

A changed master key takes effect when the database is saved.

## Opening a database

Choose `age` as the "Key file/provider" again. A database with a passphrase asks for it. For any other, make a list of
the identities to try:

- *Add Identity File*: an age identity file or an SSH private key. Either may be protected with a passphrase.

They are tried in order until one works, so put the most convenient first. One that fails, such as a file on a drive
that isn't there, is skipped, and you see why only if none of them work. An identity file's passphrase is asked for only
if its turn comes, and an SSH key's only if the database is also encrypted to that key. Cancelling a prompt goes back to
the list.

The list is remembered for next time, unless KeePass's option "Remember key sources" is off. The identity files used to
create a key are remembered too, but pasted recipients and recipients files say nothing about where their identities
are, so add those the first time you open the database.

## Backups

If the database has one recipient and you lose its key, nobody can open the database. **Add a second recipient when you
create the key**, such as an age identity file made with `age-keygen` and kept somewhere safe and offline. Check that it
opens the database by itself.

To add or remove a recipient later, use File > Change Master Key. The list there starts empty, so add every recipient
you want, not only the new one. Older copies of the database can still be opened with the older recipients' keys.

If you make copies with File > Export, choose the format "KeePass KDBX (2.x)". **Don't use "KeePass KDBX (2.34, Old
Format)"**: it leaves out `key.age`, so the plugin can't open the copy. If you gave the copy a new age key, nothing can.
If the copy has the same master key as the database, you can still open it as described below, with the database's
`key.age`.

## Opening a database without the plugin

The master key is an ordinary 32-byte key file, encrypted with age. With `key.age`, the
[age](https://github.com/FiloSottile/age) program and one of your keys, you can open the database in KeePass without
this plugin.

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

2. Decrypt it with an identity file or SSH private key:

   ```powershell
   age -d -i id.txt -o db.key key.age
   ```

   For a passphrase, leave out `-i id.txt`, and age asks for it. Use `-o` rather than `>`, which damages the key in
   Windows PowerShell. `db.key` must be exactly 32 bytes.
3. Open the database with `db.key` as the "Key file/provider", and no master password. KeePassXC can
   open it that way too.

`db.key` isn't encrypted: anyone who has it and the database can open it. Delete it when you are done, or change the
master key.

This was tested with KeePass 2.61 and age 1.4.0, with X25519, post-quantum, SSH Ed25519 and SSH RSA keys, either of two
recipients, and a passphrase (given to age through age-plugin-batchpass rather than typed).
[RecoveryTest.ps1](../tests/RecoveryTest.ps1) repeats it.
It was also tested by hand with KeePassXC.

## Security notes

- Anyone who has the database file can read `key.age`, without opening the database. It shows what kinds of recipients
  there are, but not the master key.
- With a passphrase, an attacker who has the file can guess passphrases against `key.age`, at the cost of one run of
  scrypt each (with age's usual work factor, 18). KeePass's key derivation settings (File > Database Settings >
  Security) don't slow that down, so choose a strong passphrase. With recipients, the master key is random and those
  settings hardly matter.
- Changing the master key makes a new random key, but doesn't affect copies of the database that were saved before.
- The list of identity files is remembered in KeePass's configuration on this computer, along with the database's path.
  It is never put in the database.
