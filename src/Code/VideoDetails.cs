using System;
using Microsoft.MediaCenter.UI;

namespace YouTubeMCE
{
    /// <summary>The details panel: "synopsis", "comments" and "related" tabs.</summary>
    public class VideoDetails : DetailsPanel
    {
        private const int CommentsTab = 1;
        private const int RelatedTab = 2;

        private readonly App app;
        private readonly VideoItem item;
        private readonly Choice tabs;
        private readonly Command play;
        private readonly VideoFeed related;
        private readonly ArrayListDataSet comments;

        private string commentsMessage = "";
        private int nextComment = 1;
        private bool loadingComments;

        /// <param name="previous">The panel this video was opened from, or null.</param>
        public VideoDetails(App app, VideoItem item, GalleryModel gallery, DetailsPanel previous) : base(gallery, item.Title, previous)
        {
            this.app = app;
            this.item = item;
            comments = new ArrayListDataSet(this);
            tabs = new Choice(this, "tabs", new[] { "synopsis", "comments", "related" });
            tabs.Wrap = true;
            related = new VideoFeed(gallery, "related", "videos/" + Uri.EscapeDataString(item.Id) + "/related", 20);
            tabs.ChosenChanged += delegate
            {
                if (tabs.ChosenIndex == CommentsTab && comments.Count == 0) LoadComments();
                if (tabs.ChosenIndex == RelatedTab) related.EnsureLoaded();
                Gallery.UpdateBusy();
            };
            play = new Command(this, "play", delegate { PlayTarget.Play.Invoke(); });
            LoadFullVideo();
        }

        public VideoItem Item { get { return item; } }
        public Choice Tabs { get { return tabs; } }
        /// <summary>For the Play key: plays the focused related video, or else this one.</summary>
        public override Command Play { get { return play; } }
        public VideoFeed Related { get { return related; } }
        public ArrayListDataSet Comments { get { return comments; } }

        /// <summary>Only for the open tab.</summary>
        public override bool IsLoading
        {
            get
            {
                return tabs.ChosenIndex == CommentsTab ? loadingComments && comments.Count == 0
                    : tabs.ChosenIndex == RelatedTab && related.IsLoading;
            }
        }

        public string CommentsMessage
        {
            get { return commentsMessage; }
            private set { if (commentsMessage != value) { commentsMessage = value; FirePropertyChanged("CommentsMessage"); } }
        }

        public bool HasComments { get { return comments.Count > 0; } }

        private VideoItem PlayTarget
        {
            get { return (tabs.ChosenIndex == RelatedTab ? related.Focused as VideoItem : null) ?? item; }
        }

        public override void OnShown()
        {
            // May have changed while another panel was open.
            item.RefreshFavorite();
        }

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

        private void SetLoadingComments(bool value)
        {
            loadingComments = value;
            Gallery.UpdateBusy();
        }

        private void LoadComments()
        {
            if (loadingComments || nextComment <= 0) return;
            SetLoadingComments(true);
            CommentsMessage = "";
            GDataClient client = app.CreateClient();
            string id = item.Id;
            int start = nextComment;
            Worker.Run(
                delegate { return client.GetComments(id, start, 20); },
                delegate(FeedPage<Comment> page)
                {
                    SetLoadingComments(false);
                    bool first = comments.Count == 0;
                    foreach (Comment comment in page.Items) comments.Add(new CommentItem(this, comment));
                    nextComment = page.Items.Count > 0 && page.NextStartIndex > start ? page.NextStartIndex : 0;
                    CommentsMessage = comments.Count == 0 ? "There are no comments." : "";
                    if (first) FirePropertyChanged("HasComments");
                },
                delegate(Exception error)
                {
                    SetLoadingComments(false);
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
