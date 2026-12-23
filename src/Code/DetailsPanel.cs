using System;
using Microsoft.MediaCenter.UI;

namespace YouTubeMCE
{
    /// <summary>A panel on top of a gallery: the details of a video, a playlist or a channel.</summary>
    public abstract class DetailsPanel : ModelItem
    {
        private readonly GalleryModel gallery;
        private readonly DetailsPanel previous;
        private readonly Command back;

        /// <param name="previous">The panel this one was opened from, or null.</param>
        protected DetailsPanel(GalleryModel gallery, string title, DetailsPanel previous) : base(gallery, title)
        {
            this.gallery = gallery;
            this.previous = previous;
            back = new Command(this, "back", delegate { this.gallery.LeaveDetails(); });
        }

        protected GalleryModel Gallery { get { return gallery; } }
        public DetailsPanel Previous { get { return previous; } }
        /// <summary>Returns to the panel this one was opened from, or else to the gallery.</summary>
        public Command Back { get { return back; } }

        /// <summary>For the Play key.</summary>
        public virtual Command Play { get { return null; } }

        /// <summary>Whether what it shows is still loading. Gallery.UpdateBusy has to be called when it changes.</summary>
        public virtual bool IsLoading { get { return false; } }

        /// <summary>Called when the panel appears, also when the user comes back to it.</summary>
        public abstract void OnShown();
    }

    /// <summary>The videos of a playlist.</summary>
    public class PlaylistDetails : DetailsPanel
    {
        private readonly PlaylistItem item;
        private readonly VideoFeed videos;
        private readonly Command goToChannel;
        private readonly Command play;

        public PlaylistDetails(GalleryModel gallery, PlaylistItem item, DetailsPanel previous) : base(gallery, item.Title, previous)
        {
            this.item = item;
            videos = VideoFeed.CreatePlaylist(gallery, item.Id);
            goToChannel = new Command(this, "Go to channel", delegate { Gallery.GoToChannel(item.Playlist.AuthorId, item.Author); });
            play = new Command(this, "play", delegate { if (videos.Focused != null) videos.Focused.Play.Invoke(); });
            videos.EnsureLoaded();
        }

        public PlaylistItem Item { get { return item; } }
        public VideoFeed Videos { get { return videos; } }
        public Command GoToChannel { get { return goToChannel; } }
        /// <summary>Plays the focused video.</summary>
        public override Command Play { get { return play; } }
        public override bool IsLoading { get { return videos.IsLoading; } }

        public override void OnShown()
        {
            item.EnsureComplete();
            item.RefreshSaved();
        }
    }

    /// <summary>What a channel says about itself.</summary>
    public class ChannelDetails : DetailsPanel
    {
        private readonly ChannelItem item;

        public ChannelDetails(GalleryModel gallery, ChannelItem item, DetailsPanel previous) : base(gallery, item.Title, previous)
        {
            this.item = item;
        }

        public ChannelItem Item { get { return item; } }
        public override void OnShown() { item.EnsureComplete(); }
    }
}
