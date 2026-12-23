using System;
using System.Collections.Generic;
using System.Diagnostics;
using Microsoft.MediaCenter.UI;

namespace YouTubeMCE
{
    public enum FeedKind { Videos, Channels, Playlists }

    /// <summary>
    /// One entry of the horizontal selector, with the videos it shows, or the channels or
    /// playlists. Also the list of videos in a details panel. Loads its first page
    /// when it is chosen and more pages as the user scrolls.
    /// </summary>
    public class VideoFeed : ModelItem
    {
        private readonly GalleryModel gallery;
        private readonly LocalFeed local;
        private readonly FeedKind kind;
        private readonly string emptyMessage;
        private readonly int pageSize;
        private readonly ArrayListDataSet items;
        private readonly HashSet<string> ids = new HashSet<string>();
        private readonly Command retry;
        private bool isPlaylist;

        private string path;
        private DateTime localVersion;
        private int nextStartIndex = 1;
        private int request;
        private bool loading;
        private bool failed;
        private string message = "";
        private int focusIndex;

        /// <param name="path">Feed path, or null when there is nothing to load yet.</param>
        public VideoFeed(GalleryModel gallery, string title, string path, int pageSize)
            : this(gallery, title, FeedKind.Videos, path, pageSize) { }

        /// <param name="kind">What the feed has. Its path has to match.</param>
        public VideoFeed(GalleryModel gallery, string title, FeedKind kind, string path, int pageSize) : base(gallery, title)
        {
            this.kind = kind;
            emptyMessage = kind == FeedKind.Channels ? "No channels found."
                : kind == FeedKind.Playlists ? "No playlists found." : "No videos found.";
            this.gallery = gallery;
            this.path = path;
            this.pageSize = pageSize;
            items = new ArrayListDataSet(this);
            if (path == null) message = "Enter something to search for.";
            retry = new Command(this, "try again", delegate { EnsureLoaded(); });
        }

        /// <summary>A list saved on this PC.</summary>
        public VideoFeed(GalleryModel gallery, string title, FeedKind kind, LocalFeed local, string emptyMessage, int pageSize)
            : this(gallery, title, kind, "", pageSize)
        {
            this.local = local;
            this.emptyMessage = emptyMessage;
            local.Added += OnLocalAdded;
            local.Removed += OnLocalRemoved;
        }

        /// <summary>The videos of a playlist, numbered.</summary>
        public static VideoFeed CreatePlaylist(GalleryModel gallery, string id)
        {
            var feed = new VideoFeed(gallery, "videos", GDataClient.PlaylistPath(id), 20);
            feed.isPlaylist = true;
            return feed;
        }

        public string Title { get { return Description; } }
        public ArrayListDataSet Items { get { return items; } }
        public Command Retry { get { return retry; } }

        /// <summary>Empty or error text shown in place of the videos.</summary>
        public string Message
        {
            get { return message; }
            private set { if (message != value) { message = value; FirePropertyChanged("Message"); } }
        }

        public bool Failed
        {
            get { return failed; }
            private set { if (failed != value) { failed = value; FirePropertyChanged("Failed"); } }
        }

        /// <summary>
        /// This feed, for the view it is shown in, and null for the others. Each has its own
        /// repeater in the markup, so that only one of them is built. Channels and playlists have
        /// one view each.
        /// </summary>
        public VideoFeed AsThumbnails { get { return kind == FeedKind.Videos && !gallery.DetailedView ? this : null; } }
        public VideoFeed AsDetailed { get { return kind == FeedKind.Videos && gallery.DetailedView ? this : null; } }
        public VideoFeed AsChannels { get { return kind == FeedKind.Channels ? this : null; } }
        public VideoFeed AsPlaylists { get { return kind == FeedKind.Playlists ? this : null; } }

        /// <summary>Called by the gallery.</summary>
        public void OnViewChanged()
        {
            FirePropertyChanged("AsThumbnails");
            FirePropertyChanged("AsDetailed");
        }

        /// <summary>
        /// Whether the videos take the focus as soon as they arrive. What has it until then
        /// makes no sound when it gets it, or opening a page would sound twice.
        /// </summary>
        public bool AwaitsFocus
        {
            get { return IsLoading && (isPlaylist || (gallery.FocusVideos && gallery.Current == this)); }
        }

        /// <summary>
        /// Which way the user moved to this feed, while it slides into place, or else 0. Only read
        /// when its view or its videos appear, so it doesn't notify.
        /// </summary>
        public int SlidesIn { get { return gallery.Current == this ? gallery.SlideDirection : 0; } }

        /// <summary>Whether there is nothing to show yet. Not while it loads more.</summary>
        public bool IsLoading { get { return loading && !HasItems; } }

        private void SetLoading(bool value)
        {
            loading = value;
            gallery.UpdateBusy();
            FirePropertyChanged("AwaitsFocus");
        }

        public bool HasItems { get { return items.Count > 0; } }

        /// <summary>The focused video. Set by the gallery markup.</summary>
        public int FocusIndex
        {
            get { return focusIndex; }
            set
            {
                if (value < 0 || value >= items.Count) return;
                if (focusIndex != value)
                {
                    focusIndex = value;
                    FirePropertyChanged("FocusIndex");
                    FireFocusChanged();
                }
                // Two screens ahead, so scrolling rarely has to wait.
                if (value >= items.Count - 16) LoadMore();
            }
        }

        public FeedItem Focused
        {
            get { return focusIndex < items.Count ? (FeedItem)items[focusIndex] : null; }
        }

        public string Position { get { return HasItems ? (focusIndex + 1).ToString() : ""; } }

        /// <summary>Videos loaded so far, with a "+" when there are more.</summary>
        public string Total { get { return HasItems ? items.Count + (nextStartIndex > 0 ? "+" : "") : ""; } }

        private void FireFocusChanged()
        {
            FirePropertyChanged("Focused");
            FirePropertyChanged("Position");
            FirePropertyChanged("Total");
        }

        /// <summary>Points the feed at something else and forgets what it had loaded.</summary>
        public void Reset(string newPath)
        {
            path = newPath;
            localVersion = DateTime.MinValue;
            request++;
            SetLoading(false);
            nextStartIndex = 1;
            items.Clear();
            ids.Clear();
            focusIndex = 0;
            Failed = false;
            Message = "";
            FirePropertyChanged("HasItems");
            FirePropertyChanged("FocusIndex");
            FireFocusChanged();
        }

        /// <summary>Forgets what it had loaded.</summary>
        public void Reset()
        {
            Reset(path);
        }

        /// <summary>
        /// Called when the feed is chosen. Forgets a list that has changed since it was loaded.
        /// While it is on screen its order stays the same, so that the focus doesn't jump.
        /// </summary>
        public void ResetIfOutdated()
        {
            if (local != null && localVersion != local.Version) Reset();
        }

        public void EnsureLoaded()
        {
            // Nothing to wait for.
            if (path == null) gallery.OnFeedReady(this);
            if (items.Count > 0 || path == null) return;
            nextStartIndex = 1;
            LoadMore();
        }

        private void LoadMore()
        {
            if (loading || nextStartIndex <= 0) return;
            if (local != null)
            {
                LoadMoreLocal();
                return;
            }
            SetLoading(true);
            Failed = false;
            Message = "";

            int current = ++request;
            int start = nextStartIndex;
            string feedPath = path;
            GDataClient client = gallery.App.CreateClient();
            Worker.Run(
                delegate { return GetPage(client, feedPath, start); },
                delegate(FeedPage<FeedEntry> page) { if (current == request) OnLoaded(page, start); },
                delegate(Exception error) { if (current == request) OnFailed(error); });
        }

        private FeedPage<FeedEntry> GetPage(GDataClient client, string feedPath, int start)
        {
            switch (kind)
            {
                case FeedKind.Channels: return Widen(client.GetChannels(feedPath, start, pageSize));
                case FeedKind.Playlists: return Widen(client.GetPlaylists(feedPath, start, pageSize));
                default: return Widen(client.GetVideos(feedPath, start, pageSize));
            }
        }

        private FeedPage<FeedEntry> GetLocalPage(int start)
        {
            switch (kind)
            {
                case FeedKind.Channels: return Widen(local.GetChannels(start, pageSize));
                case FeedKind.Playlists: return Widen(local.GetPlaylists(start, pageSize));
                default: return Widen(local.GetVideos(start, pageSize));
            }
        }

        private static FeedPage<FeedEntry> Widen<T>(FeedPage<T> page) where T : FeedEntry
        {
            var result = new FeedPage<FeedEntry>();
            result.TotalResults = page.TotalResults;
            result.NextStartIndex = page.NextStartIndex;
            foreach (T entry in page.Items) result.Items.Add(entry);
            return result;
        }

        private FeedItem CreateItem(FeedEntry entry)
        {
            var channel = entry as Channel;
            if (channel != null) return new ChannelItem(gallery, channel);
            var playlist = entry as Playlist;
            if (playlist != null) return new PlaylistItem(gallery, playlist);
            return new VideoItem(gallery, (Video)entry, isPlaylist ? items.Count + 1 : 0);
        }

        private void LoadMoreLocal()
        {
            Failed = false;
            try
            {
                int start = nextStartIndex;
                if (items.Count == 0) localVersion = local.Version;
                OnLoaded(GetLocalPage(start), start);
            }
            catch (Exception error)
            {
                Debug.WriteLine("YouTubeMCE: can't read a list: " + error);
                Message = items.Count == 0 ? "This list couldn't be read." : "";
                Failed = items.Count == 0;
                gallery.OnFeedReady(this);
            }
        }

        private bool IsLoadedAndCurrent
        {
            get { return localVersion != DateTime.MinValue && gallery.Current == this; }
        }

        private void OnLocalAdded(FeedEntry entry)
        {
            // Any other feed is loaded again when it is chosen.
            if (!IsLoadedAndCurrent || ids.Contains(entry.Id)) return;
            bool first = items.Count == 0;
            if (!first) focusIndex++;
            if (nextStartIndex > 0) nextStartIndex++;
            ids.Add(entry.Id);
            items.Insert(0, CreateItem(entry));
            OnLocalChanged(first);
        }

        private void OnLocalRemoved(string id)
        {
            if (!IsLoadedAndCurrent || !ids.Remove(id)) return;
            int index = 0;
            while (((FeedItem)items[index]).Id != id) index++;
            items.RemoveAt(index);
            if (nextStartIndex > 1) nextStartIndex--;
            if (index < focusIndex || focusIndex == items.Count) focusIndex = Math.Max(0, focusIndex - 1);
            OnLocalChanged(items.Count == 0);
        }

        private void OnLocalChanged(bool firstOrLast)
        {
            Message = items.Count == 0 ? emptyMessage : "";
            if (firstOrLast) FirePropertyChanged("HasItems");
            FirePropertyChanged("FocusIndex");
            FireFocusChanged();
        }

        private void OnLoaded(FeedPage<FeedEntry> page, int start)
        {
            SetLoading(false);
            bool first = items.Count == 0;
            foreach (FeedEntry entry in page.Items)
            {
                // Search pages overlap now and then. A playlist can have a video twice.
                if (ids.Add(entry.Id) || isPlaylist) items.Add(CreateItem(entry));
            }
            // An empty page, or one that doesn't move forward, is the end whatever the link says.
            nextStartIndex = page.Items.Count > 0 && page.NextStartIndex > start ? page.NextStartIndex : 0;
            Message = items.Count == 0 ? emptyMessage : "";
            if (first)
            {
                FirePropertyChanged("HasItems");
                FireFocusChanged();
                gallery.OnFeedReady(this);
            }
            else FirePropertyChanged("Total");
        }

        private void OnFailed(Exception error)
        {
            SetLoading(false);
            // With videos on screen, scrolling again retries, so there's no need to interrupt.
            if (items.Count > 0) return;
            Message = GDataClient.Describe(error);
            Failed = true;
            gallery.OnFeedReady(this);
        }
    }
}
