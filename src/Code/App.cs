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
        private readonly LocalFeed favorites;
        private readonly LocalFeed history;
        private GalleryModel search;

        /// <summary>Used by the McmlPad preview, where there is no Media Center.</summary>
        public App() : this(null, null) { }

        public App(AppSession session, AddInHost host)
        {
            this.session = session;
            this.host = host;
            settings = new SettingsModel(this);
            player = new VideoPlayer(this);
            favorites = LocalFeed.CreateFavorites(DataFolder);
            history = LocalFeed.CreateHistory(DataFolder);
        }

        public SettingsModel Settings { get { return settings; } }
        public VideoPlayer Player { get { return player; } }

        public LocalFeed Favorites { get { return favorites; } }
        public LocalFeed History { get { return history; } }

        public GDataClient CreateClient()
        {
            return new GDataClient(settings.ServerAddress);
        }

        // ---- Favorites and history --------------------------------------------

        private static string DataFolder
        {
            get
            {
#if DEBUG
                // So that trying things out doesn't change the real lists.
                string folder = AppSettings.Read("DataFolder");
                if (folder.Length > 0) return folder;
#endif
                return LocalFeed.DefaultFolder;
            }
        }

        public bool IsFavorite(string id)
        {
            try { return favorites.Contains(id); }
            catch (Exception error)
            {
                Debug.WriteLine("YouTubeMCE: can't read the favorites: " + error);
                return false;
            }
        }

        public void ToggleFavorite(VideoItem item)
        {
            try
            {
                if (favorites.Contains(item.Id)) favorites.Remove(item.Id);
                else favorites.Add(item.Video);
            }
            catch (Exception error)
            {
                Debug.WriteLine("YouTubeMCE: can't save the favorites: " + error);
                Tell("The favorites couldn't be saved.", "YouTube");
            }
            item.RefreshFavorite();
        }

        public void AddToHistory(Video video)
        {
            // The video is already playing, so a failure isn't worth interrupting for.
            try { history.Add(video); }
            catch (Exception error) { Debug.WriteLine("YouTubeMCE: can't save the history: " + error); }
        }

        // ---- Navigation -------------------------------------------------------

        /// <summary>Opens the first page: the one named by the start menu tile, or else the home page.</summary>
        public void Start(string page)
        {
            switch (page)
            {
                case "search": ShowSearch(); break;
                // The library looks like the home page, with other lists.
                case "favorites": GoTo("Home", "Gallery", GalleryModel.CreateLibrary(this, false)); break;
                case "history": GoTo("Home", "Gallery", GalleryModel.CreateLibrary(this, true)); break;
                default: GoTo("Home", "Gallery", GalleryModel.CreateHome(this)); break;
            }
            settings.Updates.CheckDaily();
        }

        public void ShowSearch()
        {
            search = GalleryModel.CreateSearch(this);
            GoTo("Search", "Gallery", search);
        }

        public void ShowSettings()
        {
            settings.Reset();
            GoTo("Settings", "Settings", settings);
        }

        /// <summary>Returns to the page before this one, like the Back key.</summary>
        public void GoBack()
        {
            if (session != null) session.BackPage();
            else Debug.WriteLine("YouTubeMCE: go back");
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
