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
        private readonly VideoPlayer player;
        private GalleryModel search;

        /// <summary>Used by the McmlPad preview, where there is no Media Center.</summary>
        public App() : this(null, null) { }

        public App(AppSession session, AddInHost host)
        {
            this.session = session;
            this.host = host;
            settings = new SettingsModel(this);
            player = new VideoPlayer(this);
        }

        public SettingsModel Settings { get { return settings; } }
        public VideoPlayer Player { get { return player; } }

        public GDataClient CreateClient()
        {
            return new GDataClient(settings.ServerAddress);
        }

        // ---- Navigation -------------------------------------------------------

        /// <summary>Opens the first page: the one named by the start menu tile, or else the home page.</summary>
        public void Start(string page)
        {
            if (page == "search") ShowSearch();
            else GoTo("Home", "Gallery", GalleryModel.CreateHome(this));
            settings.Updates.CheckDaily();
        }

        public void ShowSearch()
        {
            search = GalleryModel.CreateSearch(this);
            GoTo("Search", "Gallery", search);
        }

        public void ShowSettings()
        {
            GoTo("Settings", "Settings", settings);
        }

        public void OnNavigatedBack()
        {
            player.Cancel();
            // The search page may have been left with a video's details still open.
            if (search != null) search.CloseDetails();
            search = null;
        }

        private void GoTo(string page, string property, object value)
        {
            player.Cancel();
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

        /// <summary>Asks a yes or no question in Media Center's own dialog.</summary>
        public bool Confirm(string text, string caption)
        {
            return ShowDialog(text, caption, DialogButtons.Yes | DialogButtons.No) == DialogResult.Yes;
        }

        public void Tell(string text, string caption)
        {
            ShowDialog(text, caption, DialogButtons.Ok);
        }

        private DialogResult ShowDialog(string text, string caption, DialogButtons buttons)
        {
            if (host == null)
            {
                Debug.WriteLine("YouTubeMCE: dialog " + text);
                return DialogResult.No;
            }
            // 0: stays open until it is answered.
            return host.MediaCenterEnvironment.Dialog(text, caption, buttons, 0, true);
        }

        /// <summary>Opens Media Center's on-screen keyboard. The text changes while the user types.</summary>
        public void ShowKeyboard(EditableText text)
        {
            if (host == null) Debug.WriteLine("YouTubeMCE: show keyboard");
            else host.MediaCenterEnvironment.ShowOnscreenKeyboard(text, false, 255);
        }

        /// <summary>Plays a video full screen. Returns false if Media Center refused it.</summary>
        public bool Play(string url, Video video)
        {
            if (host == null)
            {
                Debug.WriteLine("YouTubeMCE: play " + url);
                return true;
            }
            MediaCenterEnvironment mce = host.MediaCenterEnvironment;
            bool playing;
            try
            {
                playing = mce.PlayMedia(MediaType.MediaCollection, NowPlayingInfo.Describe(url, video, true), false);
            }
            catch (Exception error)
            {
                // The details have to be copied to Media Center's own process, which may refuse them.
                Debug.WriteLine("YouTubeMCE: playing without details: " + error);
                playing = mce.PlayMedia(MediaType.MediaCollection, NowPlayingInfo.Describe(url, video, false), false);
            }
            if (!playing) return false;
            if (mce.MediaExperience != null) mce.MediaExperience.GoToFullScreen();
            return true;
        }
    }
}
