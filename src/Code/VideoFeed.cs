using System;
using System.Collections.Generic;
using System.Diagnostics;
using Microsoft.MediaCenter.UI;

namespace YouTubeMCE
{
    /// <summary>
    /// One entry of the horizontal selector, with the videos it shows. Loads its first page
    /// when it is chosen and more pages as the user scrolls.
    /// </summary>
    public class VideoFeed : ModelItem
    {
        private readonly GalleryModel gallery;
        private readonly LocalFeed local;
        private readonly string emptyMessage = "No videos found.";
        private readonly int pageSize;
        private readonly ArrayListDataSet items;
        private readonly HashSet<string> ids = new HashSet<string>();
        private readonly Command retry;

        private string path;
        private DateTime localVersion;
        private int nextStartIndex = 1;
        private int request;
        private bool loading;
        private bool failed;
        private string message = "";
        private int focusIndex;

        /// <param name="path">Feed path, or null when there is nothing to load yet.</param>
        public VideoFeed(GalleryModel gallery, string title, string path, int pageSize) : base(gallery, title)
        {
            this.gallery = gallery;
            this.path = path;
            this.pageSize = pageSize;
            items = new ArrayListDataSet(this);
            if (path == null) message = "Enter something to search for.";
            retry = new Command(this, "try again", delegate { EnsureLoaded(); });
        }

        /// <summary>A list saved on this PC.</summary>
        public VideoFeed(GalleryModel gallery, string title, LocalFeed local, string emptyMessage, int pageSize)
            : this(gallery, title, "", pageSize)
        {
            this.local = local;
            this.emptyMessage = emptyMessage;
            local.Added += OnLocalAdded;
            local.Removed += OnLocalRemoved;
        }

        public string Title { get { return Description; } }
        public ArrayListDataSet Items { get { return items; } }
        public Command Retry { get { return retry; } }

        /// <summary>Loading, empty or error text shown in place of the videos.</summary>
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
        /// This feed, for the view that is chosen, and null for the other one. Each has its own
        /// repeater in the markup, so that only one of them is built.
        /// </summary>
        public VideoFeed AsThumbnails { get { return gallery.DetailedView ? null : this; } }
        public VideoFeed AsDetailed { get { return gallery.DetailedView ? this : null; } }

        /// <summary>Called by the gallery.</summary>
        public void OnViewChanged()
        {
            FirePropertyChanged("AsThumbnails");
            FirePropertyChanged("AsDetailed");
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

        public VideoItem Focused
        {
            get { return focusIndex < items.Count ? (VideoItem)items[focusIndex] : null; }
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
            loading = false;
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
            loading = true;
            Failed = false;
            if (items.Count == 0) Message = "Loading...";

            int current = ++request;
            int start = nextStartIndex;
            string feedPath = path;
            GDataClient client = gallery.App.CreateClient();
            Worker.Run(
                delegate { return client.GetVideos(feedPath, start, pageSize); },
                delegate(FeedPage<Video> page) { if (current == request) OnLoaded(page, start); },
                delegate(Exception error) { if (current == request) OnFailed(error); });
        }

        private void LoadMoreLocal()
        {
            Failed = false;
            try
            {
                int start = nextStartIndex;
                if (items.Count == 0) localVersion = local.Version;
                OnLoaded(local.GetVideos(start, pageSize), start);
            }
            catch (Exception error)
            {
                Debug.WriteLine("YouTubeMCE: can't read a list: " + error);
                Message = items.Count == 0 ? "This list couldn't be read." : "";
                Failed = items.Count == 0;
            }
        }

        private bool IsLoadedAndCurrent
        {
            get { return localVersion != DateTime.MinValue && gallery.Current == this; }
        }

        private void OnLocalAdded(Video video)
        {
            // Any other feed is loaded again when it is chosen.
            if (!IsLoadedAndCurrent || ids.Contains(video.Id)) return;
            bool first = items.Count == 0;
            if (!first) focusIndex++;
            if (nextStartIndex > 0) nextStartIndex++;
            ids.Add(video.Id);
            items.Insert(0, new VideoItem(gallery, video));
            OnLocalChanged(first);
        }

        private void OnLocalRemoved(string id)
        {
            if (!IsLoadedAndCurrent || !ids.Remove(id)) return;
            int index = 0;
            while (((VideoItem)items[index]).Id != id) index++;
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

        private void OnLoaded(FeedPage<Video> page, int start)
        {
            loading = false;
            bool first = items.Count == 0;
            foreach (Video video in page.Items)
            {
                // Search pages overlap now and then.
                if (ids.Add(video.Id)) items.Add(new VideoItem(gallery, video));
            }
            // An empty page, or one that doesn't move forward, is the end whatever the link says.
            nextStartIndex = page.Items.Count > 0 && page.NextStartIndex > start ? page.NextStartIndex : 0;
            Message = items.Count == 0 ? emptyMessage : "";
            if (first)
            {
                FirePropertyChanged("HasItems");
                FireFocusChanged();
            }
            else FirePropertyChanged("Total");
        }

        private void OnFailed(Exception error)
        {
            loading = false;
            // With videos on screen, scrolling again retries, so there's no need to interrupt.
            if (items.Count > 0) return;
            Message = GDataClient.Describe(error);
            Failed = true;
        }
    }
}
