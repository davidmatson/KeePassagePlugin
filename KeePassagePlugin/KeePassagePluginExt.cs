using KeePass.Ecas;
using KeePass.Plugins;
using KeePassLib;
using System;
using System.IO;
using System.Reflection;

namespace KeePassagePlugin
{
    public class KeePassagePluginExt : Plugin
    {
        KeePassageProvider provider;

        static class EcasEventIDs
        {
            public static readonly PwUuid SavingDatabaseFile = new PwUuid(new byte[] {
                0x95, 0xC1, 0xA6, 0xFD, 0x72, 0x7C, 0x40, 0xC7, 0xA2, 0xF9, 0x5B, 0x0F, 0xA0, 0x99, 0x63, 0x1C
            });
        }

        public override bool Initialize(IPluginHost host)
        {
            if (host == null)
            {
                return false;
            }

            AppDomain.CurrentDomain.AssemblyResolve += CurrentDomain_AssemblyResolve;
            provider = new KeePassageProvider(host);
            host.KeyProviderPool.Add(provider);
            host.TriggerSystem.Enabled = true;
            host.TriggerSystem.RaisingEvent += TriggerSystem_RaisingEvent;
            return true;
        }

        static string GetAssemblyDirectory()
        {
            return Directory.GetParent(typeof(KeePassagePluginExt).Assembly.Location).FullName;
        }


        Assembly CurrentDomain_AssemblyResolve(object sender, ResolveEventArgs args)
        {
            if (args.Name == "System.Buffers, Version=4.0.2.0, Culture=neutral, PublicKeyToken=cc7b13ffcd2ddd51")
            {
                return Assembly.LoadFile(Path.Combine(GetAssemblyDirectory(), "System.Buffers.dll"));
            }

            if (args.Name.StartsWith("System.Memory,"))
            {
                return Assembly.LoadFile(Path.Combine(GetAssemblyDirectory(), "System.Memory.dll"));
            }

            return null;
        }

        void TriggerSystem_RaisingEvent(object sender, EcasRaisingEventArgs e)
        {
            if (provider == null)
            {
                throw new InvalidOperationException();
            }

            if (EcasEventIDs.SavingDatabaseFile.Equals(e.Event.Type))
            {
                provider.SaveIfNeeded();
            }
        }
    }
}
