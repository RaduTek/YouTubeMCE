using System;
using Microsoft.MediaCenter.UI;

namespace YouTubeMCE
{
    /// <summary>
    /// A page with a horizontal selector and a grid of videos, channels or playlists: home,
    /// search, library or a channel.
    /// </summary>
    public class GalleryModel : ModelItem
    {
        // Moving quickly along the selector shouldn't request every feed on the way.
        private const int ChooseDelayMs = 350;

        // A little longer than the animations between two feeds, see FeedInRight in Styles.mcml.
        private const int SlideMs = 600;

        /// <summary>The lists of the library, in the order of the selector.</summary>
        public const int FavoritesList = 0, ChannelsList = 1, PlaylistsList = 2, HistoryList = 3;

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
        private readonly Timer slideTimer;
        private int chosenIndex;
        private int slideDirection;
        private bool isBusy;
        private string searchedText = "";
        private DetailsPanel details;
        private ChannelItem channel;
        private Command showChannelDetails;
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
            slideTimer = new Timer(this);
            slideTimer.Interval = SlideMs;
            slideTimer.AutoRepeat = false;
            slideTimer.Tick += delegate { SlideDirection = 0; };
            app.Settings.ViewChanged += OnViewChanged;
        }

        private void OnViewChanged(object sender, EventArgs args)
        {
            foreach (VideoFeed feed in options) feed.OnViewChanged();
        }

        /// <summary>Called when the user has gone back from this page.</summary>
        public void OnLeft()
        {
            CloseDetails();
            app.Settings.ViewChanged -= OnViewChanged;
        }

        /// <summary>Called when the user is back on this page.</summary>
        public void OnReturned()
        {
            if (details != null) details.OnShown();
            if (channel != null) channel.RefreshSaved();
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
        public static GalleryModel CreateLibrary(App app, int list)
        {
            var model = new GalleryModel(app, "library");
            model.options.Add(new VideoFeed(model, "favorites", FeedKind.Videos, app.Favorites, "There are no favorites yet.", 50));
            model.options.Add(new VideoFeed(model, "channels", FeedKind.Channels, app.Subscriptions, "There are no subscriptions yet.", 50));
            model.options.Add(new VideoFeed(model, "playlists", FeedKind.Playlists, app.SavedPlaylists, "There are no saved playlists yet.", 50));
            model.options.Add(new VideoFeed(model, "history", FeedKind.Videos, app.History, "No videos have been watched yet.", 50));
            model.Begin(list);
            return model;
        }

        public static GalleryModel CreateSearch(App app)
        {
            var model = new GalleryModel(app, "search");
            foreach (string name in SortNames) model.options.Add(new VideoFeed(model, name, null, 20));
            model.options.Add(new VideoFeed(model, "channels", FeedKind.Channels, null, 20));
            model.options.Add(new VideoFeed(model, "playlists", FeedKind.Playlists, null, 20));
            model.searchText.Submitted += delegate { model.Search(); };
            model.Begin(0);
            return model;
        }

        public static GalleryModel CreateChannel(App app, Channel channel)
        {
            var model = new GalleryModel(app, channel.Title);
            model.channel = new ChannelItem(model, channel);
            model.channel.RefreshSaved();
            model.channel.EnsureComplete();
            model.showChannelDetails = new Command(model, "Details", delegate { model.ShowChannelPanel(); });
            string path = GDataClient.ChannelPath(channel.Id);
            string uploads = path + "/uploads?orderby=";
            model.options.Add(new VideoFeed(model, "playlists", FeedKind.Playlists, path + "/playlists", 20));
            model.options.Add(new VideoFeed(model, "recent videos", uploads + "published", 20));
            model.options.Add(new VideoFeed(model, "popular videos", uploads + "viewCount", 20));
            model.options.Add(new VideoFeed(model, "older videos", uploads + "oldest", 20));
            // Next to the playlists, so that those are one step away.
            model.Begin(1);
            return model;
        }

        private void Begin(int index)
        {
            feeds.Options = options;
            feeds.ChosenIndex = index;
            chosenIndex = index;
            feeds.ChosenChanged += delegate
            {
                SlideDirection = feeds.ChosenIndex > chosenIndex ? 1 : -1;
                chosenIndex = feeds.ChosenIndex;
                slideTimer.Stop();
                Current.ResetIfOutdated();
                chooseTimer.Stop();
                if (Current.HasItems) slideTimer.Start();
                else chooseTimer.Start();
                UpdateBusy();
            };
            Current.EnsureLoaded();
        }

        /// <summary>
        /// Which way the user is moving along the selector: 1 for right, -1 for left. 0 when the
        /// chosen feed is in place, so that nothing slides when the page opens or closes.
        /// </summary>
        public int SlideDirection
        {
            get { return slideDirection; }
            private set
            {
                if (slideDirection == value) return;
                slideDirection = value;
                FirePropertyChanged("SlideDirection");
            }
        }

        /// <summary>
        /// Puts the chosen feed on the page. Called by the markup a moment after the choice, when
        /// the view that leaves has got the animation for the direction.
        /// </summary>
        public void ShowCurrent()
        {
            FirePropertyChanged("Current");
        }

        /// <summary>Called when the first videos of a feed are there, or won't come.</summary>
        public void OnFeedReady(VideoFeed feed)
        {
            if (slideDirection == 0 || feed != Current) return;
            slideTimer.Stop();
            slideTimer.Start();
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

        // ---- Loading ----------------------------------------------------------

        /// <summary>
        /// Whether what is in front, the details or else the gallery, is still loading, or a video
        /// is being prepared.
        /// </summary>
        public bool IsBusy { get { return isBusy; } }

        /// <summary>Called when that can have changed.</summary>
        public void UpdateBusy()
        {
            bool busy = app.Player.IsPreparing || (details != null ? details.IsLoading : Current.IsLoading);
            if (isBusy == busy) return;
            isBusy = busy;
            FirePropertyChanged("IsBusy");
        }

        // ---- Channel ----------------------------------------------------------

        /// <summary>The channel this page is about, or null on the other pages.</summary>
        public ChannelItem Channel { get { return channel; } }
        public Command ShowChannelDetails { get { return showChannelDetails; } }

        private void ShowChannelPanel()
        {
            if (details == null) Details = new ChannelDetails(this, channel, null);
        }

        /// <summary>Opens the page of a channel, unless it is this one.</summary>
        public void GoToChannel(Channel target)
        {
            if (channel != null && channel.Id == target.Id) CloseDetails();
            else app.ShowChannel(target);
        }

        /// <summary>The same for a channel of which only this is known.</summary>
        public void GoToChannel(string id, string title)
        {
            if (id.Length == 0) return;
            var target = new Channel();
            target.Id = id;
            target.Title = title;
            GoToChannel(target);
        }

        // ---- Details ----------------------------------------------------------

        /// <summary>The details shown on top of this gallery, or null.</summary>
        public DetailsPanel Details
        {
            get { return details; }
            private set
            {
                if (details == value) return;
                details = value;
                if (details != null) details.OnShown();
                UpdateBusy();
                FirePropertyChanged("TakesInput");
                FirePropertyChanged("HasDetails");
                FirePropertyChanged("PageAlpha");
                FirePropertyChanged("PageScale");
                FireFocusChanged();
                FirePropertyChanged("VideoDetails");
                FirePropertyChanged("PlaylistDetails");
                FirePropertyChanged("ChannelDetails");
            }
        }

        /// <summary>The details as one kind, or null. The markup has a panel for each.</summary>
        public VideoDetails VideoDetails { get { return details as VideoDetails; } }
        public PlaylistDetails PlaylistDetails { get { return details as PlaylistDetails; } }
        public ChannelDetails ChannelDetails { get { return details as ChannelDetails; } }

        /// <summary>Whether the gallery itself can have the focus: not while details or a menu cover it.</summary>
        public bool TakesInput { get { return details == null && menu == null; } }
        public bool HasDetails { get { return details != null; } }

        /// <summary>Closes the details, however many panels were opened from each other.</summary>
        public Command Close { get { return close; } }

        /// <summary>Opens a video of the gallery, or one in the panel that is open.</summary>
        public void ShowDetails(VideoItem item)
        {
            // A double click opens it only once.
            if (VideoDetails != null && VideoDetails.Item == item) return;
            // The same video can go on: the panel shows that it is being prepared.
            app.Player.CancelOthers(item);
            Details = new VideoDetails(app, item, this, details);
        }

        public void ShowPlaylist(PlaylistItem item)
        {
            if (details != null) return;
            app.Player.Cancel();
            Details = new PlaylistDetails(this, item, null);
        }

        /// <summary>Goes back to the panel the open one was opened from, or else to the gallery.</summary>
        public void LeaveDetails()
        {
            if (details != null) ReplaceDetails(details.Previous);
        }

        public void CloseDetails()
        {
            if (details != null) ReplaceDetails(null);
        }

        private void ReplaceDetails(DetailsPanel value)
        {
            // Don't start playing a video the user has walked away from.
            app.Player.Cancel();
            Details = value;
        }

        // ---- Context menu -----------------------------------------------------

        /// <summary>The open context menu, or null.</summary>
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

        /// <param name="item">What it is for.</param>
        /// <param name="target">Where it is on the page, or null when that isn't known.</param>
        public void ShowMenu(FeedItem item, MenuTarget target)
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
        public void PlayPause(FeedItem item)
        {
            if (!InsetActive && item.Play != null) item.Play.Invoke();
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
            string query = "?q=" + Uri.EscapeDataString(text);
            for (int i = 0; i < SortValues.Length; i++)
                FeedAt(i).Reset("videos" + query + "&orderby=" + SortValues[i]);
            FeedAt(SortValues.Length).Reset("channels" + query);
            FeedAt(SortValues.Length + 1).Reset("playlists/snippets" + query);
            Current.EnsureLoaded();
        }
    }
}
