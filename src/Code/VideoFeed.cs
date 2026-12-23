using System;
using System.Collections;
using System.Collections.Generic;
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
        private readonly int pageSize;
        private readonly ArrayListDataSet items;
        private readonly HashSet<string> ids = new HashSet<string>();
        private readonly Command retry;

        private string path;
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

        /// <summary>The columns around the focused video, for the dimmed gallery behind the details.</summary>
        public IList Surrounding
        {
            get
            {
                var around = new ArrayList();
                int start = Math.Max(0, focusIndex / 2 - 2) * 2;
                for (int i = start; i < items.Count && i < start + 12; i++) around.Add(items[i]);
                return around;
            }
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

        public void EnsureLoaded()
        {
            if (items.Count > 0 || path == null) return;
            nextStartIndex = 1;
            LoadMore();
        }

        private void LoadMore()
        {
            if (loading || nextStartIndex <= 0) return;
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
            Message = items.Count == 0 ? "No videos found." : "";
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
