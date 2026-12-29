using KeePass.Forms;
using KeePass.Plugins;
using KeePassLib;
using KeePassLib.Serialization;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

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
        KeyExporter keyExporter;

        /// <summary>
        /// Where KeePass's own update check looks up the plugin's latest version. The name in that file must be the
        /// assembly's title.
        /// </summary>
        public override string UpdateUrl =>
            "https://raw.githubusercontent.com/davidmatson/KeePassagePlugin/master/version.txt";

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
            IOConnection.IOAccessPre += IOConnection_IOAccessPre;
            keyTracker = new KeyTracker(host, provider.Name);
            keyExporter = new KeyExporter(host, keyTracker, provider.Name);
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
            IOConnection.IOAccessPre -= IOConnection_IOAccessPre;
            host.KeyProviderPool.Remove(provider);
            AppDomain.CurrentDomain.AssemblyResolve -= CurrentDomain_AssemblyResolve;
            keyExporter = null;
            keyTracker = null;
            provider = null;
            host = null;
        }

        public override ToolStripMenuItem GetMenuItem(PluginMenuType t)
        {
            return t == PluginMenuType.Main ? keyExporter?.CreateMenuItem() : null;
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

        void IOConnection_IOAccessPre(object sender, IOAccessEventArgs e)
        {
            // The only event between File > Export asking for the copy's own master key and writing the copy. It is
            // raised for every file that KeePass writes, on any thread, but exporting is on the main window's.
            if (e.Type == IOAccessType.Write && !host.MainWindow.InvokeRequired)
            {
                provider.AttachExportedKey(host.MainWindow.ActiveDatabase, e.IOConnectionInfo);
            }
        }

        void MainWindow_MasterKeyChanged(object sender, MasterKeyChangedEventArgs e)
        {
            // Only in memory: the file keeps its key until the database is saved.
            provider.RemoveStaleKey(e.Database, masterKeyChosen: true);
        }
    }
}
