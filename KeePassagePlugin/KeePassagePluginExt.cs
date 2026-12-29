using KeePass.Ecas;
using KeePass.Plugins;
using KeePassLib;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace KeePassagePlugin
{
    public class KeePassagePluginExt : Plugin
    {
        // The simple names of the DLLs that ship with the plugin, recorded by the project file.
        static readonly HashSet<string> shippedAssemblies = new HashSet<string>(
            typeof(KeePassagePluginExt).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
                .Where(attribute => attribute.Key == "ShippedAssembly")
                .Select(attribute => attribute.Value),
            StringComparer.OrdinalIgnoreCase);

        KeePassageProvider provider;

        static class EcasEventIDs
        {
            public static readonly PwUuid SavingDatabaseFile = new PwUuid(new byte[] {
                0x95, 0xC1, 0xA6, 0xFD, 0x72, 0x7C, 0x40, 0xC7, 0xA2, 0xF9, 0x5B, 0x0F, 0xA0, 0x99, 0x63, 0x1C
            });
        }

        public KeePassagePluginExt()
        {
            // Not in Initialize: before calling that, KeePass checks the plugin's compatibility by loading every
            // type it refers to, which already needs the DLLs that ship with it.
            AppDomain.CurrentDomain.AssemblyResolve += CurrentDomain_AssemblyResolve;
        }

        public override bool Initialize(IPluginHost host)
        {
            if (host == null)
            {
                return false;
            }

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

        /// <summary>
        /// Loads the plugin's own copy of a DLL it ships, whatever version was asked for. The library's
        /// dependencies ask for several versions of the same DLLs, and KeePass has no binding redirects for them.
        /// This event is raised for the whole process, so anything the plugin doesn't ship is left alone.
        /// </summary>
        static Assembly CurrentDomain_AssemblyResolve(object sender, ResolveEventArgs args)
        {
            string name = new AssemblyName(args.Name).Name;

            // LoadFrom, unlike LoadFile, returns the copy that is already loaded, if there is one.
            return shippedAssemblies.Contains(name)
                ? Assembly.LoadFrom(Path.Combine(GetAssemblyDirectory(), name + ".dll"))
                : null;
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
