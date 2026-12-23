using System;
using Microsoft.MediaCenter.UI;

namespace YouTubeMCE
{
    /// <summary>A video as shown in a gallery and in the details panel.</summary>
    public class VideoItem : FeedItem
    {
        private const string PlayText = "Play";
        private const string AddFavoriteText = "Add to favorites";
        private const string RemoveFavoriteText = "Remove from favorites";
        private const string PreparingText = "Preparing video... (select to cancel)";

        private readonly Command play;
        private readonly Command favorite;
        private readonly Command goToChannel;
        private readonly string number;
        private Video video;
        private bool preparing;
        private string playError = "";
        private bool isFavorite;

        public VideoItem(GalleryModel gallery, Video video) : this(gallery, video, 0) { }

        /// <param name="number">The position in a playlist, counted from 1, or 0.</param>
        public VideoItem(GalleryModel gallery, Video video, int number) : base(gallery, video.Title)
        {
            this.video = video;
            this.number = number > 0 ? number.ToString() : "";
            play = new Command(this, PlayText, delegate { App.Player.Toggle(this); });
            favorite = new Command(this, AddFavoriteText, delegate { App.ToggleFavorite(this); });
            goToChannel = new Command(this, "Go to channel", delegate { Gallery.GoToChannel(this.video.AuthorId, Author); });
        }

        /// <summary>The full details replace the feed's data when they arrive.</summary>
        public Video Video { get { return video; } }
        public override FeedEntry Entry { get { return video; } }
        protected override void OnOpen() { Gallery.ShowDetails(this); }

        /// <summary>The position in a playlist, or empty.</summary>
        public string Number { get { return number; } }

        // ---- Channel ----------------------------------------------------------

        public Command GoToChannel { get { return goToChannel; } }
        public bool HasChannel { get { return video.AuthorId.Length > 0; } }

        // ---- Playback ---------------------------------------------------------

        /// <summary>Plays the video, or cancels while the server is still preparing it.</summary>
        public override Command Play { get { return play; } }

        /// <summary>Whether the server is preparing the video, so that it can play.</summary>
        public bool Preparing { get { return preparing; } }

        /// <summary>Why the video didn't play, or empty.</summary>
        public string PlayError { get { return playError; } }

        /// <summary>What the gallery shows under the video: progress or an error.</summary>
        public override string PlayStatus
        {
            get { return preparing ? "Preparing video... (press Play again to cancel)" : playError; }
        }

        /// <summary>Called by the player.</summary>
        public void SetPlayState(bool nowPreparing, string error)
        {
            preparing = nowPreparing;
            playError = error;
            play.Description = preparing ? PreparingText : PlayText;
            FirePropertyChanged("Preparing");
            FirePropertyChanged("PlayError");
            FirePropertyChanged("PlayStatus");
            FirePropertyChanged("InfoOrPlayStatus");
            Gallery.UpdateBusy();
        }

        /// <summary>The line under the title in a list: progress or an error, or else the facts.</summary>
        public string InfoOrPlayStatus { get { return PlayStatus.Length > 0 ? PlayStatus : Info; } }

        // ---- Favorites --------------------------------------------------------

        /// <summary>Adds the video to the favorites, or removes it.</summary>
        public Command Favorite { get { return favorite; } }

        /// <summary>As of the last RefreshFavorite.</summary>
        public bool IsFavorite { get { return isFavorite; } }

        /// <summary>
        /// Looks up whether the video is a favorite. Only needed where that shows, so not for
        /// every video in a gallery.
        /// </summary>
        public void RefreshFavorite()
        {
            isFavorite = App.IsIn(App.Favorites, Id);
            favorite.Description = isFavorite ? RemoveFavoriteText : AddFavoriteText;
            FirePropertyChanged("IsFavorite");
        }

        // ---- Facts ------------------------------------------------------------

        public string Author { get { return video.Author; } }
        public bool HasTallAuthor { get { return Format.HasTallLetters(video.Author); } }
        public string Duration { get { return Format.Duration(video.DurationSeconds); } }
        public bool HasDuration { get { return video.DurationSeconds > 0; } }

        /// <summary>"Author | 3:47 | 317M views | 16 years ago".</summary>
        public override string Info
        {
            get { return Format.Join(video.Author, Duration, Views, Age); }
        }

        /// <summary>"317M views  |  16 years ago", for the detailed view, which has the rest elsewhere.</summary>
        public string ViewsAndDate { get { return Format.Join(Views, Age); } }

        private string Age { get { return Format.Ago(video.Published, DateTime.UtcNow); } }

        /// <summary>"317M views", or empty when that isn't known.</summary>
        private string Views
        {
            get { return video.ViewCount > 0 ? Format.Short(video.ViewCount) + (video.ViewCount == 1 ? " view" : " views") : ""; }
        }

        /// <summary>"October 24, 2009 | 3:33", for the details panel.</summary>
        public string DateAndDuration
        {
            get { return Format.Join(video.Published == null ? "" : video.Published.Value.ToLongDateString(), Duration); }
        }

        /// <summary>"1,849,010,432 views | 19M likes".</summary>
        public string Audience
        {
            get
            {
                return Format.Join(video.ViewCount > 0 ? Format.Count(video.ViewCount, "view", "views") : "",
                    video.Likes > 0 ? Format.Short(video.Likes) + (video.Likes == 1 ? " like" : " likes") : "");
            }
        }

        protected override double Rating { get { return video.RaterCount > 0 ? video.Rating : 0; } }

        /// <summary>Replaces the feed data with the fuller single-video data.</summary>
        public void Update(Video full)
        {
            if (full.Title.Length == 0) return;
            if (full.ThumbnailUrl.Length == 0) full.ThumbnailUrl = video.ThumbnailUrl;
            if (full.Description.Length == 0) full.Description = video.Description;
            if (full.DurationSeconds == 0) full.DurationSeconds = video.DurationSeconds;
            if (full.ViewCount == 0) full.ViewCount = video.ViewCount;
            if (full.Published == null) full.Published = video.Published;
            if (full.AuthorId.Length == 0) full.AuthorId = video.AuthorId;
            video = full;
            FireChanged(
                "Title", "HasTallTitle", "Author", "HasTallAuthor", "HasChannel", "Duration", "HasDuration", "Synopsis", "Summary", "Info", "InfoOrPlayStatus", "ViewsAndDate",
                "DateAndDuration", "Audience", "HasRating", "Star1", "Star2", "Star3", "Star4", "Star5");
        }
    }
}
