using System;
using Microsoft.Win32;

namespace YouTubeMCE
{
    /// <summary>
    /// Reads and writes the saved settings in HKCU\Software\YouTubeMCE. The installer saves the
    /// server for all users, under the same path in HKLM.
    /// </summary>
    public static class AppSettings
    {
        public const string DefaultServer = "http://localhost:5000";
        public const string DefaultQuality = "hd720";

        private const string DetailedView = "detailed";
        private const string RegistryPath = @"Software\YouTubeMCE";

        /// <summary>BackTube quality tags, lowest first, and the names shown on screen.</summary>
        public static readonly string[] Qualities = { "small", "medium", "large", "hd720", "hd1080" };
        public static readonly string[] QualityNames = { "240p", "360p", "480p", "720p", "1080p" };

        public static string ReadServer()
        {
            string server = GDataClient.NormalizeServer(Read("Server"));
            return server.Length > 0 ? server : ReadDefaultServer();
        }

        /// <summary>The server that was entered during setup.</summary>
        public static string ReadDefaultServer()
        {
            string server = GDataClient.NormalizeServer(Read(Registry.LocalMachine, "Server"));
            return server.Length > 0 ? server : DefaultServer;
        }

        public static string ReadQuality()
        {
            string quality = Read("Quality");
            return Array.IndexOf(Qualities, quality) >= 0 ? quality : DefaultQuality;
        }

        /// <summary>Whether galleries show details next to each video, rather than only thumbnails.</summary>
        public static bool ReadDetailedView() { return Read("View") == DetailedView; }
        public static void WriteDetailedView(bool detailed) { Write("View", detailed ? DetailedView : "thumbnails"); }

        public static void WriteServer(string server) { Write("Server", server); }
        public static void WriteQuality(string quality) { Write("Quality", quality); }

        /// <summary>A saved value, or an empty string. Never throws: settings are best-effort.</summary>
        public static string Read(string name) { return Read(Registry.CurrentUser, name); }

        private static string Read(RegistryKey root, string name)
        {
            try
            {
                using (RegistryKey key = root.OpenSubKey(RegistryPath))
                    return key == null ? "" : (key.GetValue(name) as string ?? "");
            }
            catch (Exception) { return ""; }
        }

        public static void Write(string name, string value)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RegistryPath))
                    key.SetValue(name, value);
            }
            catch (Exception) { }
        }
    }
}
