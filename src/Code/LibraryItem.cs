using System;
using System.Collections.Generic;
using Microsoft.MediaCenter.UI;

namespace YouTubeMCE
{
    /// <summary>
    /// A channel or playlist, which the user can add to the library. Saved ones only have a name,
    /// and channels in search results have no subscribers, so the rest is loaded when the item is
    /// first shown.
    /// </summary>
    public abstract class LibraryItem : FeedItem
    {
        // Each takes the server a second or two, and it fails some when it gets many at once.
        private const int LoadsAtOnce = 3;
        private static readonly Stack<LibraryItem> Waiting = new Stack<LibraryItem>();
        private static int loading;

        private readonly Command save;
        private readonly string saveText;
        private readonly string removeText;
        private bool isSaved;
        private bool requested;
        private bool retried;

        protected LibraryItem(GalleryModel gallery, FeedEntry entry, string saveText, string removeText)
            : base(gallery, entry.Title)
        {
            this.saveText = saveText;
            this.removeText = removeText;
            save = new Command(this, saveText, delegate { App.ToggleSaved(this); });
        }

        // ---- Library ----------------------------------------------------------

        /// <summary>The list on this PC it is saved in.</summary>
        public abstract LocalFeed SavedIn { get; }

        /// <summary>Adds it to the library, or removes it.</summary>
        public Command Save { get { return save; } }

        /// <summary>As of the last RefreshSaved.</summary>
        public bool IsSaved { get { return isSaved; } }

        public void RefreshSaved()
        {
            isSaved = App.IsIn(SavedIn, Id);
            save.Description = isSaved ? removeText : saveText;
            FirePropertyChanged("IsSaved");
        }

        // ---- Missing details --------------------------------------------------

        protected abstract bool IsComplete { get; }

        /// <summary>Starts loading what is missing, once.</summary>
        public void EnsureComplete()
        {
            if (requested || IsComplete) return;
            requested = true;
            Waiting.Push(this);
            LoadNext();
        }

        /// <summary>Starts with what was asked for last, since that is still on screen.</summary>
        private static void LoadNext()
        {
            while (loading < LoadsAtOnce && Waiting.Count > 0)
            {
                loading++;
                LibraryItem item = Waiting.Pop();
                item.Load(item.App.CreateClient());
            }
        }

        protected abstract void Load(GDataClient client);

        /// <summary>To be called at the end of each Load.</summary>
        protected void OnLoadEnded(bool failed)
        {
            loading--;
            if (failed && !retried)
            {
                retried = true;
                Waiting.Push(this);
            }
            // After a second failure it stays without the details.
            LoadNext();
        }

        /// <summary>The picture is only asked for by what shows the item.</summary>
        public override Image Thumbnail
        {
            get
            {
                EnsureComplete();
                return base.Thumbnail;
            }
        }
    }

    public class ChannelItem : LibraryItem
    {
        private Channel channel;

        public ChannelItem(GalleryModel gallery, Channel channel) : base(gallery, channel, "Subscribe", "Unsubscribe")
        {
            this.channel = channel;
        }

        public Channel Channel { get { return channel; } }
        public override FeedEntry Entry { get { return channel; } }
        public override LocalFeed SavedIn { get { return App.Subscriptions; } }
        protected override void OnOpen() { Gallery.GoToChannel(channel); }

        /// <summary>"20M subscribers", or empty when that isn't known.</summary>
        public string Subscribers
        {
            get { return channel.Subscribers > 0 ? Format.Short(channel.Subscribers) + (channel.Subscribers == 1 ? " subscriber" : " subscribers") : ""; }
        }

        public string Videos { get { return channel.VideoCount > 0 ? Format.Count(channel.VideoCount, "video", "videos") : ""; } }
        public override string Info { get { return Format.Join(Subscribers, Videos); } }

        /// <summary>"20,600,000 subscribers", for the details panel.</summary>
        public string AllSubscribers
        {
            get { return channel.Subscribers > 0 ? Format.Count(channel.Subscribers, "subscriber", "subscribers") : ""; }
        }

        public override string Synopsis
        {
            get { return channel.Description.Length > 0 ? channel.Description : "This channel has no description."; }
        }

        protected override bool IsComplete { get { return channel.Subscribers > 0 && channel.ThumbnailUrl.Length > 0; } }

        protected override void Load(GDataClient client)
        {
            string id = Id;
            Worker.Run(
                delegate { return client.GetChannel(id); },
                delegate(Channel full)
                {
                    // Keeps the id it has here, which can be an old one in a saved list.
                    full.Id = id;
                    if (full.Title.Length == 0) full.Title = channel.Title;
                    if (full.Description.Length == 0) full.Description = channel.Description;
                    if (full.ThumbnailUrl.Length == 0) full.ThumbnailUrl = channel.ThumbnailUrl;
                    channel = full;
                    FireChanged("Title", "HasTallTitle", "Thumbnail", "Subscribers", "Videos", "Info", "AllSubscribers", "Synopsis", "Summary");
                    OnLoadEnded(false);
                },
                delegate(Exception error) { OnLoadEnded(true); });
        }
    }

    public class PlaylistItem : LibraryItem
    {
        private Playlist playlist;

        public PlaylistItem(GalleryModel gallery, Playlist playlist) : base(gallery, playlist, "Save playlist", "Remove playlist")
        {
            this.playlist = playlist;
        }

        public Playlist Playlist { get { return playlist; } }
        public override FeedEntry Entry { get { return playlist; } }
        public override LocalFeed SavedIn { get { return App.SavedPlaylists; } }
        protected override void OnOpen() { Gallery.ShowPlaylist(this); }

        public string Author { get { return playlist.Author; } }
        public string Videos { get { return playlist.VideoCount > 0 ? Format.Count(playlist.VideoCount, "video", "videos") : ""; } }
        public override string Info { get { return Format.Join(Author, Videos); } }

        protected override bool IsComplete { get { return playlist.VideoCount > 0 && playlist.ThumbnailUrl.Length > 0; } }

        protected override void Load(GDataClient client)
        {
            string id = Id;
            Worker.Run(
                delegate { return client.GetPlaylist(id); },
                delegate(Playlist full)
                {
                    full.Id = id;
                    if (full.Title.Length == 0) full.Title = playlist.Title;
                    if (full.Description.Length == 0) full.Description = playlist.Description;
                    if (full.ThumbnailUrl.Length == 0) full.ThumbnailUrl = playlist.ThumbnailUrl;
                    if (full.Author.Length == 0)
                    {
                        full.Author = playlist.Author;
                        full.AuthorId = playlist.AuthorId;
                    }
                    playlist = full;
                    FireChanged("Title", "HasTallTitle", "Thumbnail", "Author", "Videos", "Info", "Synopsis", "Summary");
                    OnLoadEnded(false);
                },
                delegate(Exception error) { OnLoadEnded(true); });
        }
    }
}
