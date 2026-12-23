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
        private readonly LocalFeed subscriptions;
        private readonly LocalFeed savedPlaylists;
        // The galleries of the pages in Media Center's history, with null for the settings.
        private readonly Stack<GalleryModel> pages = new Stack<GalleryModel>();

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
            subscriptions = LocalFeed.CreateSubscriptions(DataFolder);
            savedPlaylists = LocalFeed.CreatePlaylists(DataFolder);
        }

        public SettingsModel Settings { get { return settings; } }
        public VideoPlayer Player { get { return player; } }

        public LocalFeed Favorites { get { return favorites; } }
        public LocalFeed History { get { return history; } }
        public LocalFeed Subscriptions { get { return subscriptions; } }
        public LocalFeed SavedPlaylists { get { return savedPlaylists; } }

        public GDataClient CreateClient()
        {
            return new GDataClient(settings.ServerAddress);
        }

        // ---- Library ----------------------------------------------------------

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

        public bool IsIn(LocalFeed list, string id)
        {
            try { return list.Contains(id); }
            catch (Exception error)
            {
                Debug.WriteLine("YouTubeMCE: can't read a list: " + error);
                return false;
            }
        }

        public void ToggleFavorite(VideoItem item)
        {
            Toggle(favorites, item.Video, "The favorites couldn't be saved.");
            item.RefreshFavorite();
        }

        /// <summary>Adds a channel or playlist to the library, or removes it.</summary>
        public void ToggleSaved(LibraryItem item)
        {
            Toggle(item.SavedIn, item.Entry, "The library couldn't be saved.");
            item.RefreshSaved();
        }

        private void Toggle(LocalFeed list, FeedEntry entry, string failure)
        {
            try
            {
                if (list.Contains(entry.Id)) list.Remove(entry.Id);
                else list.Add(entry);
            }
            catch (Exception error)
            {
                Debug.WriteLine("YouTubeMCE: can't save a list: " + error);
                Tell(failure, "YouTube");
            }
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
                case "favorites": ShowLibrary(GalleryModel.FavoritesList); break;
                case "channels": ShowLibrary(GalleryModel.ChannelsList); break;
                case "playlists": ShowLibrary(GalleryModel.PlaylistsList); break;
                case "history": ShowLibrary(GalleryModel.HistoryList); break;
                default: ShowGallery("Home", GalleryModel.CreateHome(this)); break;
            }
            settings.Updates.CheckDaily();
        }

        public void ShowSearch()
        {
            ShowGallery("Search", GalleryModel.CreateSearch(this));
        }

        public void ShowChannel(Channel channel)
        {
            ShowGallery("Channel", GalleryModel.CreateChannel(this, channel));
        }

        private void ShowLibrary(int list)
        {
            ShowGallery("Home", GalleryModel.CreateLibrary(this, list));
        }

        private void ShowGallery(string page, GalleryModel gallery)
        {
            pages.Push(gallery);
            GoTo(page, "Gallery", gallery);
        }

        public void ShowSettings()
        {
            settings.Reset();
            pages.Push(null);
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
            if (pages.Count == 0) return;
            GalleryModel left = pages.Pop();
            if (left != null) left.OnLeft();
            // That one stays as it was, also with the details the user went to a channel from.
            GalleryModel current = pages.Count > 0 ? pages.Peek() : null;
            if (current != null) current.OnReturned();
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
