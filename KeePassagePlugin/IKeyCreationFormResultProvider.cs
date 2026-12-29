using AgeSharp;

namespace KeePassagePlugin
{
    interface IKeyCreationFormResultProvider
    {
        KeyCreationFormResult Create(params IRecipient[] recipients);
    }
}
