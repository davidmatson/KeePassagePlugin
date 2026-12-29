using AgeSharp;

namespace KeePassagePlugin
{
    interface IKeyPromptFormResultProvider
    {
        KeyPromptFormResult Create(params IIdentity[] identities);
    }
}
