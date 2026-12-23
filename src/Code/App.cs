using System;
using System.Collections.Generic;
using System.Diagnostics;
using Microsoft.MediaCenter;
using Microsoft.MediaCenter.Hosting;
using Microsoft.MediaCenter.UI;

namespace YouTubeMCE
{
    /// <summary>Root model: navigation, settings and access to Media Center.</summary>
    public class App : ModelItem
    {
        private const string ResourceRoot = "resx://YouTubeMCE/YouTubeMCE.Resources/";

        private readonly AppSession session;
        private readonly AddInHost host;
        private readonly SettingsModel settings;
        private VideoDetails details;

        /// <summary>Used by the McmlPad preview, where there is no Media Center.</summary>
        public App() : this(null, null) { }

        public App(AppSession session, AddInHost host)
        {
            this.session = session;
            this.host = host;
            settings = new SettingsModel(this);
        }

        public SettingsModel Settings { get { return settings; } }

        public GDataClient CreateClient()
        {
            return new GDataClient(settings.ServerAddress);
        }

        // ---- Navigation -------------------------------------------------------

        public void Start()
        {
            GoTo("Home", "Gallery", GalleryModel.CreateHome(this));
        }

        public void ShowSearch()
        {
            GoTo("Search", "Gallery", GalleryModel.CreateSearch(this));
        }

        public void ShowSettings()
        {
            GoTo("Settings", "Settings", settings);
        }

        public void ShowDetails(VideoItem item, GalleryModel gallery)
        {
            details = new VideoDetails(this, item, gallery);
            GoTo("Details", "Details", details);
        }

        public void OnNavigatedBack()
        {
            // Don't start playing a video the user has walked away from.
            if (details != null) details.CancelPlay();
            details = null;
        }

        private void GoTo(string page, string property, object value)
        {
            var properties = new Dictionary<string, object>();
            properties[property] = value;
            if (session != null) session.GoToPage(MarkupRoot + page + MarkupExtension, properties);
            else Debug.WriteLine("YouTubeMCE: go to " + page);
        }

#if DEBUG
        // Debug builds can load pages straight from the source folder, so a markup change
        // only needs the page to be reopened. The folder is the DevMarkup registry value.
        private static readonly string DevMarkup = AppSettings.Read("DevMarkup");
        private static string MarkupRoot { get { return DevMarkup.Length > 0 ? DevMarkup : ResourceRoot; } }
        private static string MarkupExtension { get { return DevMarkup.Length > 0 ? ".mcml" : ""; } }
#else
        private const string MarkupRoot = ResourceRoot;
        private const string MarkupExtension = "";
#endif

        // ---- Media Center -----------------------------------------------------

        /// <summary>Plays a video full screen. Returns false if Media Center refused it.</summary>
        public bool Play(string url)
        {
            if (host == null)
            {
                Debug.WriteLine("YouTubeMCE: play " + url);
                return true;
            }
            MediaCenterEnvironment mce = host.MediaCenterEnvironment;
            if (!mce.PlayMedia(MediaType.Video, url, false)) return false;
            if (mce.MediaExperience != null) mce.MediaExperience.GoToFullScreen();
            return true;
        }
    }
}
