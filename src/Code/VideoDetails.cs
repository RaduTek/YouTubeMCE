using System;
using System.Net;
using Microsoft.MediaCenter.UI;

namespace YouTubeMCE
{
    /// <summary>The details panel: "synopsis" and "comments" tabs, and the Play command.</summary>
    public class VideoDetails : ModelItem
    {
        private const string PlayText = "Play";
        private const string PreparingText = "Preparing video... (select to cancel)";

        private readonly App app;
        private readonly VideoItem item;
        private readonly GalleryModel gallery;
        private readonly Choice tabs;
        private readonly Command play;
        private readonly ArrayListDataSet comments;

        private HttpWebRequest preparing;
        private string status = "";
        private string commentsMessage = "";
        private int nextComment = 1;
        private bool loadingComments;

        public VideoDetails(App app, VideoItem item, GalleryModel gallery) : base(app, item.Title)
        {
            this.app = app;
            this.item = item;
            this.gallery = gallery;
            comments = new ArrayListDataSet(this);
            tabs = new Choice(this, "tabs", new[] { "synopsis", "comments" });
            tabs.Wrap = true;
            tabs.ChosenChanged += delegate { if (tabs.ChosenIndex == 1 && comments.Count == 0) LoadComments(); };
            play = new Command(this, PlayText, delegate { TogglePlay(); });
            LoadFullVideo();
        }

        public VideoItem Item { get { return item; } }
        public GalleryModel Gallery { get { return gallery; } }
        public Choice Tabs { get { return tabs; } }
        public Command Play { get { return play; } }
        public ArrayListDataSet Comments { get { return comments; } }

        /// <summary>Playback errors, shown under the Play command.</summary>
        public string Status
        {
            get { return status; }
            private set { if (status != value) { status = value; FirePropertyChanged("Status"); } }
        }

        public string CommentsMessage
        {
            get { return commentsMessage; }
            private set { if (commentsMessage != value) { commentsMessage = value; FirePropertyChanged("CommentsMessage"); } }
        }

        public bool HasComments { get { return comments.Count > 0; } }

        private void LoadFullVideo()
        {
            GDataClient client = app.CreateClient();
            string id = item.Id;
            Worker.Run(
                delegate { return client.GetVideo(id); },
                delegate(Video full) { item.Update(full); },
                // The gallery's data is already on screen, so a failure here isn't worth reporting.
                delegate(Exception error) { });
        }

        // ---- Playback ---------------------------------------------------------

        private void TogglePlay()
        {
            if (preparing != null)
            {
                CancelPlay();
                return;
            }

            HttpWebRequest request;
            try
            {
                request = app.CreateClient().CreatePrepareRequest(item.Id, app.Settings.Quality);
            }
            catch (Exception error)
            {
                Status = GDataClient.Describe(error);
                return;
            }

            preparing = request;
            play.Description = PreparingText;
            Status = "";
            Worker.Run(
                delegate { return GDataClient.WaitForVideo(request); },
                delegate(string url)
                {
                    if (preparing != request) return;
                    StopPreparing();
                    if (!app.Play(url)) Status = "Media Center couldn't play this video.";
                },
                delegate(Exception error)
                {
                    if (preparing != request) return;
                    StopPreparing();
                    Status = GDataClient.Describe(error);
                });
        }

        public void CancelPlay()
        {
            if (preparing == null) return;
            HttpWebRequest request = preparing;
            StopPreparing();
            request.Abort();
        }

        private void StopPreparing()
        {
            preparing = null;
            play.Description = PlayText;
        }

        // ---- Comments ---------------------------------------------------------

        /// <summary>The markup reports which comment has focus, to load more near the end.</summary>
        public int CommentFocus
        {
            get { return 0; }
            set { if (value >= comments.Count - 5) LoadComments(); }
        }

        private void LoadComments()
        {
            if (loadingComments || nextComment <= 0) return;
            loadingComments = true;
            if (comments.Count == 0) CommentsMessage = "Loading...";
            GDataClient client = app.CreateClient();
            string id = item.Id;
            int start = nextComment;
            Worker.Run(
                delegate { return client.GetComments(id, start, 20); },
                delegate(FeedPage<Comment> page)
                {
                    loadingComments = false;
                    bool first = comments.Count == 0;
                    foreach (Comment comment in page.Items) comments.Add(new CommentItem(this, comment));
                    nextComment = page.Items.Count > 0 && page.NextStartIndex > start ? page.NextStartIndex : 0;
                    CommentsMessage = comments.Count == 0 ? "There are no comments." : "";
                    if (first) FirePropertyChanged("HasComments");
                },
                delegate(Exception error)
                {
                    loadingComments = false;
                    if (comments.Count == 0) CommentsMessage = GDataClient.Describe(error);
                });
        }
    }

    public class CommentItem : ModelItem
    {
        private readonly Comment comment;

        public CommentItem(IModelItemOwner owner, Comment comment) : base(owner, comment.Author)
        {
            this.comment = comment;
        }

        public string Text { get { return comment.Text; } }

        /// <summary>"author | 7 years ago | 112K likes".</summary>
        public string Header
        {
            get
            {
                return Format.Join(comment.Author, Format.Ago(comment.Published, DateTime.UtcNow),
                    comment.Likes > 0 ? Format.Short(comment.Likes) + (comment.Likes == 1 ? " like" : " likes") : "");
            }
        }
    }
}
