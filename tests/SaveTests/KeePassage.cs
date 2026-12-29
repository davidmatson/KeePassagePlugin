using AgeSharp;
using KeePass.Forms;
using KeePass.Plugins;
using System;
using System.Collections;
using System.Linq;
using System.Reflection;

namespace SaveTests
{
    /// <summary>The parts that tests use of the plugin that KeePass has loaded. They are internal to it.</summary>
    static class KeePassage
    {
        public const BindingFlags AnyMember =
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

        static MainForm mainForm;
        static object provider;

        /// <summary>The keys that were created, but aren't in a file yet.</summary>
        public static IList PendingKeys => (IList)GetField(provider, "pendingKeys");

        public static void Initialize(IPluginHost host)
        {
            mainForm = host.MainWindow;
            provider = host.KeyProviderPool.Single(p => p.Name == "age");
        }

        public static object GetField(object instance, string name)
        {
            return instance.GetType().GetField(name, AnyMember).GetValue(instance);
        }

        /// <summary>Raises one of the main window's events, as KeePass does.</summary>
        public static void Raise(string name, EventArgs e)
        {
            ((Delegate)typeof(MainForm).GetField(name, AnyMember).GetValue(mainForm))?.DynamicInvoke(mainForm, e);
        }

        /// <summary>Makes a master key as the plugin's dialog does: a KeyCreationFormResult.</summary>
        public static object CreateKey(IRecipient recipient)
        {
            object creator = CreateInstance("KeyCreationFormResultProvider");
            return creator.GetType().GetMethod("Create").Invoke(creator, new object[] { new[] { recipient } });
        }

        /// <summary>Decrypts a key.age as the plugin's dialog does. Returns null if it is for another one.</summary>
        public static byte[] DecryptKey(byte[] keyDotAge, IIdentity identity)
        {
            object decryptor = CreateInstance("KeyPromptFormResultProvider", keyDotAge);

            try
            {
                return (byte[])GetField(decryptor.GetType().GetMethod("Create")
                    .Invoke(decryptor, new object[] { new[] { identity } }), "MasterKey");
            }
            catch (TargetInvocationException exception) when (exception.InnerException is AgeException)
            {
                return null;
            }
        }

        static object CreateInstance(string type, params object[] arguments)
        {
            return Activator.CreateInstance(provider.GetType().Assembly.GetType("KeePassagePlugin." + type), AnyMember,
                null, arguments, null);
        }
    }
}
