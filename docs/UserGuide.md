# KeePassage user guide

- [Creating a key](#creating-a-key)
  - [Storing identities in the database](#storing-identities-in-the-database)
- [Opening a database](#opening-a-database)
- [Using a YubiKey](#using-a-yubikey)
- [Backups](#backups)
- [Opening a database without the plugin](#opening-a-database-without-the-plugin)
- [Security notes](#security-notes)

## Creating a key

Create a database, or choose File > Change Master Key. In KeePass's dialog, turn on "Show expert options", turn on "Key
file/provider" and choose `age`. It can't be combined with a master password, a key file or a Windows user account. The
plugin then asks for one of:

- **Recipients**. Any one of them will be able to open the database.
  - *Add Recipients*: paste one or more, one per line: `age1...`, `age1pq1...`, `age1tag1...` or `age1tagpq1...` keys,
    recipients of a plugin (such as `age1yubikey1...`), or SSH public keys (`ssh-ed25519` or `ssh-rsa`).
  - *Add Recipients File*: a file of the same, such as an SSH `.pub` file. Lines that start with `#` are ignored.
    For each recipient added either way, the plugin offers to check that you can open what is encrypted to it, with its
    identity file or SSH private key. If you do, the recipient is treated as if it came from *Add Recipients from
    Identity File*.
  - *Add Recipients from Identity File*: an age identity file, which may be protected with a passphrase, or an SSH
    private key. Only its public keys are used. A plugin's recipients can't be worked out from its identities, so they
    are read from the `# Recipient: age1...` comments that `age-plugin-yubikey`, for one, writes beside them. If there
    are none, the plugin asks for the recipients. It then offers to check that the file can open what is encrypted to
    them.
  - *Add Plugin*: a plugin by its name, like `age -j NAME`, for plugins that work without an identity or a recipient.
- **A passphrase**, on its own: age can't combine one with recipients. KeePass's own rules for master passwords apply.

If nothing shows that you can open the database yourself, because every recipient was added without its identity or
wasn't checked, you are warned before the key is created. One identity of yours is enough to avoid that.

The order of the recipients is the order their identities are tried in when opening the database, so put the most
convenient first.

age plugins must be on the `PATH`.

A changed master key takes effect when the database is saved.

### Storing identities in the database

An identity file can be stored in the database itself, so that opening it on another computer doesn't need the file.
Select a recipient that came from *Add Recipients from Identity File*, or was checked with its identity file, and turn
on "Store the selected recipient's identity file in the database". It is stored where anyone who has the database file
can read it, so only these can be:

- **An age identity file protected with a passphrase**. With a YubiKey first and such a file second, for example, you
  can open the database with the YubiKey, or else with the passphrase. Anyone who has the database file can try to
  guess the passphrase, so it must meet KeePass's own rules for master passwords, and should be much stronger than
  that. **Use a file made for this database alone**: whoever guesses its passphrase can also open anything else that
  is encrypted to its keys. To make one:

  ```powershell
  age-keygen -o backup.txt
  age -p -a -o backup-protected.txt backup.txt
  ```

  Then delete `backup.txt`, or keep it somewhere safe and offline.
- **A YubiKey's identity file**. It isn't secret, but shows the YubiKey's serial number, and so which databases are for
  the same one. Only the identity is stored, without the comments in the file.

Unprotected identity files, SSH keys and other plugins' identities can't be stored. To store an identity in a database
that you already have, or stop storing it, use File > Change Master Key. Copies that were saved before keep what they
had.

## Opening a database

Choose `age` as the "Key file/provider" again. A database with a passphrase asks for it. For any other, make a list of
the identities to try:

- *Add Identity File*: an age identity file or an SSH private key. Either may be protected with a passphrase.
- *Add Plugin*: a plugin by its name, like `age -j NAME`.

Identities [stored in the database](#storing-identities-in-the-database) are in the list already. They can't be removed
from it, only moved: to stop storing one, use File > Change Master Key.

They are tried in order until one works, so put the most convenient first. One that fails, such as a file on a drive
that isn't there, is skipped, and you see why only if none of them work. An identity file's passphrase is asked for only
if its turn comes, and an SSH key's only if the database is also encrypted to that key. Cancelling a prompt, or a plugin
that is waiting for you, goes back to the list.

The list is remembered for next time, unless KeePass's option "Remember key sources" is off. The identity files and
plugins used to create a key are remembered too, but pasted recipients and recipients files say nothing about where
their identities are, unless you had them checked, so add those the first time you open the database.

## Using a YubiKey

This needs [age-plugin-yubikey](https://github.com/str4d/age-plugin-yubikey) on the `PATH`.

1. If the YubiKey has no age key yet, make one with `age-plugin-yubikey --generate`.
2. Save its identity file. In PowerShell:

   ```powershell
   age-plugin-yubikey --identity | Set-Content -Encoding ascii yubikey.txt
   ```

   Don't use `>` in Windows PowerShell: it writes UTF-16, which the plugin can't read as an identity file. The file
   isn't secret: it only says which key on which YubiKey to use. If you make the file yourself, put the recipient in it
   as a comment, `# Recipient: age1yubikey1...`, above the identity. This plugin also accepts it without the
   `# Recipient:` if the file isn't protected with a passphrase, but age doesn't.
3. When creating the key, choose *Add Recipients from Identity File* and that file, and let the plugin check it with
   the YubiKey. When opening the database, it is already in the list; on another computer, add it with *Add Identity
   File*, unless you stored it in the database. Don't use *Add Plugin* for a YubiKey.

If the YubiKey isn't plugged in, the plugin asks for it. Choose No to skip it and go on to the next identity in the
list.

On an NFC reader, being on the reader takes the place of a touch, if the YubiKey's age key needs one, but only for the
first 15 seconds, which entering the PIN can use up. The plugin then offers to try again: lift the YubiKey off, put it
back, and choose Yes. The plugin enters the same PIN for you. It keeps the PIN only until it is done with that YubiKey.

age-plugin-yubikey 0.6.0 makes keys with `age1tagpq1...` recipients by default. Encrypting to one doesn't need the
YubiKey or its plugin. Opening the database needs both.

## Backups

If the database has one recipient and you lose its key, nobody can open the database. **Add a second recipient when you
create the key**, such as a second YubiKey, or an age identity file made with `age-keygen` and kept somewhere safe and
offline. Check that it opens the database by itself.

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

   If the identity file is stored in the database, get it out as in step 1:

   ```powershell
   [IO.File]::WriteAllBytes("C:\full\path\id.txt", $header.GetByteArray("age.identities"))
   ```

   If several are stored, they are separated by empty lines. Put each in a file of its own.
3. Open the database with `db.key` as the "Key file/provider", and no master password. KeePassXC can
   open it that way too.

`db.key` isn't encrypted: anyone who has it and the database can open it. Delete it when you are done, or change the
master key.

This was tested with KeePass 2.61 and age 1.4.0, with X25519, post-quantum, SSH Ed25519 and SSH RSA keys, either of two
recipients, a passphrase, and a protected identity file stored in the database (their passphrases given to age through
age-plugin-batchpass rather than typed). [RecoveryTest.ps1](../tests/RecoveryTest.ps1) repeats it.
It was also tested by hand with a YubiKey, and with KeePassXC.

## Security notes

- Anyone who has the database file can read `key.age`, without opening the database. It shows what kinds of recipients
  there are, but not the master key.
- With a passphrase, an attacker who has the file can guess passphrases against `key.age`, at the cost of one run of
  scrypt each (with age's usual work factor, 18). KeePass's key derivation settings (File > Database Settings >
  Security) don't slow that down, so choose a strong passphrase. With recipients, the master key is random and those
  settings hardly matter.
- The same goes for the passphrase of an identity file that is stored in the database, however good its other recipients
  are.
- A database can't make the plugin do much before it is known to be genuine. Of the identities stored in it, the plugin
  only uses protected identity files and YubiKey identities, only when you click OK with them in the list, and never
  starts any other age plugin for them.
- Changing the master key makes a new random key, but doesn't affect copies of the database that were saved before.
- The list of identity files and plugins is remembered in KeePass's configuration on this computer, along with the
  database's path. It is never put in the database. Of identities that are stored in the database, only a hash is
  remembered.
- When KeePass checks for updates, it also downloads the number of this plugin's latest version from GitHub. It
  doesn't install anything.
