using Age.Recipients;

namespace KeePassagePlugin
{
    interface IKeyCreationFormResultProvider
    {
        KeyCreationFormResult Create(params IRecipient[] recipients);
    }
}
