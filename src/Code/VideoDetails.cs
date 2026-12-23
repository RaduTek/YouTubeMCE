using System;
using Microsoft.MediaCenter.UI;

namespace YouTubeMCE
{
    /// <summary>The details panel: "synopsis" and "comments" tabs.</summary>
    public class VideoDetails : ModelItem
    {
        private readonly App app;
        private readonly VideoItem item;
        private readonly GalleryModel gallery;
        private readonly Choice tabs;
        private readonly Command close;
        private readonly ArrayListDataSet comments;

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
            close = new Command(this, "close", delegate { this.gallery.CloseDetails(); });
            LoadFullVideo();
        }

        public VideoItem Item { get { return item; } }
        public Choice Tabs { get { return tabs; } }
        public Command Close { get { return close; } }
        public ArrayListDataSet Comments { get { return comments; } }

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
