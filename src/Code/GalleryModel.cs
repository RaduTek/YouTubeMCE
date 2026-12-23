using System;
using Microsoft.MediaCenter.UI;

namespace YouTubeMCE
{
    /// <summary>A page with a horizontal selector and a grid of videos: home, search or library.</summary>
    public class GalleryModel : ModelItem
    {
        // Moving quickly along the selector shouldn't request every feed on the way.
        private const int ChooseDelayMs = 350;

        private static readonly string[] SortNames = { "relevance", "upload date", "view count", "rating" };
        private static readonly string[] SortValues = { "relevance", "published", "viewCount", "rating" };

        private readonly App app;
        private readonly Command goSearch;
        private readonly Command goSettings;
        private readonly Command close;
        private readonly ArrayListDataSet options;
        private readonly Choice feeds;
        private readonly TextField searchText;
        private readonly Timer chooseTimer;
        private string searchedText = "";
        private VideoDetails details;
        private VideoMenu menu;
        private bool insetFocused;
        private bool navigationFocused;

        private GalleryModel(App app, string title) : base(app, title)
        {
            this.app = app;
            FocusVideos = true;
            goSearch = new Command(this, "search", delegate { this.app.ShowSearch(); });
            goSettings = new Command(this, "settings", delegate { this.app.ShowSettings(); });
            close = new Command(this, "close", delegate { CloseDetails(); });
            options = new ArrayListDataSet(this);
            feeds = new Choice(this, "feeds");
            searchText = new TextField(this, app, "");
            chooseTimer = new Timer(this);
            chooseTimer.Interval = ChooseDelayMs;
            chooseTimer.AutoRepeat = false;
            chooseTimer.Tick += delegate { Current.EnsureLoaded(); };
            app.Settings.ViewChanged += delegate
            {
                foreach (VideoFeed feed in options) feed.OnViewChanged();
            };
        }

        public static GalleryModel CreateHome(App app)
        {
            var model = new GalleryModel(app, "YouTube");
            foreach (HomeFeed feed in HomeFeed.All)
                model.options.Add(new VideoFeed(model, feed.Title, feed.Path, 50));
            model.Begin(0);
            // A new server means new videos.
            app.Settings.ServerChanged += delegate
            {
                foreach (VideoFeed feed in model.options) feed.Reset();
                model.Current.EnsureLoaded();
            };
            return model;
        }

        /// <summary>The user's own lists.</summary>
        public static GalleryModel CreateLibrary(App app, bool showHistory)
        {
            var model = new GalleryModel(app, "library");
            model.options.Add(new VideoFeed(model, "favorites", app.Favorites, "There are no favorites yet.", 50));
            model.options.Add(new VideoFeed(model, "history", app.History, "No videos have been watched yet.", 50));
            model.Begin(showHistory ? 1 : 0);
            return model;
        }

        public static GalleryModel CreateSearch(App app)
        {
            var model = new GalleryModel(app, "search");
            foreach (string name in SortNames) model.options.Add(new VideoFeed(model, name, null, 20));
            model.searchText.Submitted += delegate { model.Search(); };
            model.Begin(0);
            return model;
        }

        private void Begin(int index)
        {
            feeds.Options = options;
            feeds.ChosenIndex = index;
            feeds.ChosenChanged += delegate
            {
                Current.ResetIfOutdated();
                FirePropertyChanged("Current");
                chooseTimer.Stop();
                if (!Current.HasItems) chooseTimer.Start();
            };
            Current.EnsureLoaded();
        }

        /// <summary>Called when an entry of the selector gets the focus.</summary>
        public void Choose(int index)
        {
            if (index == feeds.ChosenIndex) return;
            FocusVideos = false;
            feeds.ChosenIndex = index;
        }

        private VideoFeed FeedAt(int index)
        {
            return (VideoFeed)options[index];
        }

        public App App { get { return app; } }
        public string Title { get { return Description; } }
        public Command GoSearch { get { return goSearch; } }
        public Command GoSettings { get { return goSettings; } }
        public UpdateModel Updates { get { return app.Settings.Updates; } }
        public Choice Feeds { get { return feeds; } }
        /// <summary>Whether details are shown next to each video, rather than only thumbnails.</summary>
        public bool DetailedView { get { return app.Settings.DetailedView; } }
        public VideoFeed Current { get { return (VideoFeed)feeds.Chosen; } }

        /// <summary>
        /// Whether videos should take the focus when they appear. Off while the user is
        /// moving along the selector. Only read on arrival, so it doesn't notify.
        /// </summary>
        public bool FocusVideos { get; set; }

        // ---- Details ----------------------------------------------------------

        /// <summary>The details shown on top of this gallery, or null.</summary>
        public VideoDetails Details
        {
            get { return details; }
            private set
            {
                if (details == value) return;
                details = value;
                // May have changed while another video's details were open.
                if (details != null) details.Item.RefreshFavorite();
                FirePropertyChanged("TakesInput");
                FirePropertyChanged("HasDetails");
                FirePropertyChanged("PageAlpha");
                FirePropertyChanged("PageScale");
                FireFocusChanged();
                FirePropertyChanged("Details");
            }
        }

        /// <summary>Whether the gallery itself can have the focus: not while details or a menu cover it.</summary>
        public bool TakesInput { get { return details == null && menu == null; } }
        public bool HasDetails { get { return details != null; } }

        /// <summary>Closes the details, however many videos were opened from each other.</summary>
        public Command Close { get { return close; } }

        /// <summary>Opens a video of the gallery, or one related to the video that is open.</summary>
        public void ShowDetails(VideoItem item)
        {
            // A double click opens it only once.
            if (details != null && details.Item == item) return;
            // The same video can go on: the panel shows that it is being prepared.
            app.Player.CancelOthers(item);
            Details = new VideoDetails(app, item, this, details);
        }

        /// <summary>Goes back to the video the open one was opened from, or else to the gallery.</summary>
        public void LeaveDetails()
        {
            if (details != null) ReplaceDetails(details.Previous);
        }

        public void CloseDetails()
        {
            if (details != null) ReplaceDetails(null);
        }

        private void ReplaceDetails(VideoDetails value)
        {
            // Don't start playing a video the user has walked away from.
            app.Player.Cancel();
            Details = value;
        }

        // ---- Context menu -----------------------------------------------------

        /// <summary>The open context menu of a video, or null.</summary>
        public VideoMenu Menu
        {
            get { return menu; }
            private set
            {
                if (menu == value) return;
                if (menu != null) menu.Item.InFront = false;
                menu = value;
                if (menu != null) menu.Item.InFront = menu.ShowsItem;
                // The videos take the focus again when it closes.
                if (menu != null) FocusVideos = true;
                FirePropertyChanged("TakesInput");
                FirePropertyChanged("HasNoMenu");
                FirePropertyChanged("PageAlpha");
                FirePropertyChanged("PageScale");
                FireFocusChanged();
                FirePropertyChanged("Menu");
            }
        }

        public bool HasNoMenu { get { return menu == null; } }

        /// <param name="item">The video.</param>
        /// <param name="target">Where it is on the page, or null when that isn't known.</param>
        public void ShowMenu(VideoItem item, MenuTarget target)
        {
            if (menu == null) Menu = new VideoMenu(item, this, target, HasDetails);
        }

        public void CloseMenu()
        {
            Menu = null;
        }

        // ---- Now playing ------------------------------------------------------

        /// <summary>Whether something is playing in the corner. Set by the markup.</summary>
        public bool InsetActive { get; set; }

        /// <summary>Whether the video in the corner has the focus. Set by the InsetWatcher.</summary>
        public bool InsetFocused
        {
            get { return insetFocused; }
            set
            {
                if (insetFocused == value) return;
                insetFocused = value;
                if (value) navigationFocused = false;
                FirePropertyChanged("InsetFocused");
                FireFocusChanged();
            }
        }

        // ---- What is in use ---------------------------------------------------

        /// <summary>
        /// Whether the commands or the selector were the last to have the focus, rather than the
        /// videos. Set by the markup when one of them gets it, so it doesn't flicker in between.
        /// </summary>
        public bool NavigationFocused
        {
            get { return navigationFocused; }
            set
            {
                if (navigationFocused == value) return;
                navigationFocused = value;
                FireFocusChanged();
            }
        }

        /// <summary>Whether the videos step back because something else on the page has the focus.</summary>
        public bool VideosStepBack { get { return navigationFocused || insetFocused; } }

        /// <summary>Whether they fade out towards the top, where the commands and the selector are.</summary>
        public bool VideosFadeUp { get { return navigationFocused && !insetFocused; } }

        /// <summary>Whether the whole page steps back, because the details or a menu cover it.</summary>
        private bool PageStepsBack { get { return !TakesInput; } }

        /// <summary>
        /// How visible the page is then, and how large. A menu over the details makes everything
        /// step back as one, so the page does it a second time.
        /// </summary>
        public float PageAlpha { get { return (HasDetails ? 0.5f : 1f) * (menu != null ? 0.5f : 1f); } }
        public Vector3 PageScale
        {
            get
            {
                float scale = (HasDetails ? 0.96f : 1f) * (menu != null ? 0.96f : 1f);
                return new Vector3(scale, scale, 1f);
            }
        }

        /// <summary>Whether the videos are see-through, for whatever reason.</summary>
        public bool StepsBack { get { return PageStepsBack || VideosStepBack; } }

        public bool InsetDimmed { get { return PageStepsBack || VideosFadeUp; } }

        private void FireFocusChanged()
        {
            FirePropertyChanged("NavigationFocused");
            FirePropertyChanged("VideosStepBack");
            FirePropertyChanged("VideosFadeUp");
            FirePropertyChanged("StepsBack");
            FirePropertyChanged("InsetDimmed");
        }

        /// <summary>
        /// The combined play/pause key plays the focused video, but only when nothing is
        /// playing yet. Otherwise it is needed to pause that.
        /// </summary>
        public void PlayPause(VideoItem item)
        {
            if (!InsetActive) item.Play.Invoke();
        }

        // ---- Search -----------------------------------------------------------

        public TextField SearchText { get { return searchText; } }

        private void Search()
        {
            string text = (searchText.Value ?? "").Trim();
            // The edit box also submits when it loses or gets the focus.
            if (text.Length == 0 || text == searchedText) return;
            searchedText = text;
            FocusVideos = true;
            // Its video is about to leave the gallery.
            app.Player.Cancel();
            for (int i = 0; i < SortValues.Length; i++)
                FeedAt(i).Reset("videos?q=" + Uri.EscapeDataString(text) + "&orderby=" + SortValues[i]);
            Current.EnsureLoaded();
        }
    }
}
