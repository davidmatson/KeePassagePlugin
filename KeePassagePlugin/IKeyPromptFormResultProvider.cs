using Age.Recipients;

namespace KeePassagePlugin
{
    interface IKeyPromptFormResultProvider
    {
        KeyPromptFormResult Create(params IIdentity[] identities);
    }
}
