using KeePass.Forms;
using KeePass.Plugins;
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

        IPluginHost host;
        KeePassageProvider provider;
        KeyTracker keyTracker;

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

            this.host = host;
            provider = new KeePassageProvider();
            host.KeyProviderPool.Add(provider);
            host.MainWindow.FileSaving += MainWindow_FileSaving;
            host.MainWindow.MasterKeyChanged += MainWindow_MasterKeyChanged;
            keyTracker = new KeyTracker(host, provider.Name);
            return true;
        }

        public override void Terminate()
        {
            if (host == null)
            {
                return;
            }

            keyTracker.Detach();
            host.MainWindow.FileSaving -= MainWindow_FileSaving;
            host.MainWindow.MasterKeyChanged -= MainWindow_MasterKeyChanged;
            host.KeyProviderPool.Remove(provider);
            AppDomain.CurrentDomain.AssemblyResolve -= CurrentDomain_AssemblyResolve;
            keyTracker = null;
            provider = null;
            host = null;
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

        void MainWindow_FileSaving(object sender, FileSavingEventArgs e)
        {
            if (provider == null)
            {
                throw new InvalidOperationException();
            }

            keyTracker.RestoreKey(e.Database);
            provider.AttachPendingKey(e.Database);
            provider.RemoveStaleKey(e.Database, masterKeyChosen: false);
            keyTracker.RememberKey(e.Database);
        }

        void MainWindow_MasterKeyChanged(object sender, MasterKeyChangedEventArgs e)
        {
            // Only in memory: the file keeps its key until the database is saved.
            provider.RemoveStaleKey(e.Database, masterKeyChosen: true);
        }
    }
}
