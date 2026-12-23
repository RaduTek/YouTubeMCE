using System;
using Microsoft.MediaCenter.UI;

namespace YouTubeMCE
{
    /// <summary>A video as shown in a gallery and in the details panel.</summary>
    public class VideoItem : ModelItem
    {
        private const string PlayText = "Play";
        private const string AddFavoriteText = "Add to favorites";
        private const string RemoveFavoriteText = "Remove from favorites";
        private const string PreparingText = "Preparing video... (select to cancel)";

        private readonly GalleryModel gallery;
        private readonly Command open;
        private readonly Command play;
        private readonly Command favorite;
        private Video video;
        private Image thumbnail;
        private bool preparing;
        private string playError = "";
        private bool isFavorite;
        private bool inFront;

        public VideoItem(GalleryModel gallery, Video video) : base(gallery, video.Title)
        {
            this.gallery = gallery;
            this.video = video;
            open = new Command(this, video.Title, delegate { this.gallery.ShowDetails(this); });
            play = new Command(this, PlayText, delegate { this.gallery.App.Player.Toggle(this); });
            favorite = new Command(this, AddFavoriteText, delegate { this.gallery.App.ToggleFavorite(this); });
        }

        public string Id { get { return video.Id; } }
        /// <summary>What is known so far. The full details replace the feed's data when they arrive.</summary>
        public Video Video { get { return video; } }
        public Command Open { get { return open; } }

        /// <summary>
        /// Whether the video is shown in front of the page, next to its menu, and so not in its
        /// usual place.
        /// </summary>
        public bool InFront
        {
            get { return inFront; }
            set
            {
                if (inFront == value) return;
                inFront = value;
                FirePropertyChanged("InFront");
            }
        }

        // ---- Playback ---------------------------------------------------------

        /// <summary>Plays the video, or cancels while the server is still preparing it.</summary>
        public Command Play { get { return play; } }

        /// <summary>Whether the server is preparing the video, so that it can play.</summary>
        public bool Preparing { get { return preparing; } }

        /// <summary>Why the video didn't play, or empty.</summary>
        public string PlayError { get { return playError; } }

        /// <summary>What the gallery shows under the video: progress or an error.</summary>
        public string PlayStatus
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
            isFavorite = gallery.App.IsFavorite(Id);
            favorite.Description = isFavorite ? RemoveFavoriteText : AddFavoriteText;
            FirePropertyChanged("IsFavorite");
        }

        // ---- Facts ------------------------------------------------------------

        public string Title { get { return video.Title; } }
        public string Author { get { return video.Author; } }
        /// <summary>Whether the text has taller lines than usual, so that the details panel can make up for it.</summary>
        public bool HasTallTitle { get { return Format.HasTallLetters(video.Title); } }
        public bool HasTallAuthor { get { return Format.HasTallLetters(video.Author); } }
        public string Duration { get { return Format.Duration(video.DurationSeconds); } }
        public bool HasDuration { get { return video.DurationSeconds > 0; } }
        public string Synopsis { get { return video.Description; } }

        /// <summary>The description on one line, for under the gallery.</summary>
        public string Summary
        {
            get { return video.Description.Replace("\r", " ").Replace("\n", " "); }
        }

        /// <summary>"Author | 3:47 | 317M views | 16 years ago".</summary>
        public string Info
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

        // ---- Rating, as five of Media Center's own star images ------------------

        public bool HasRating { get { return video.RaterCount > 0 && video.Rating > 0; } }
        public Image Star1 { get { return Star(1); } }
        public Image Star2 { get { return Star(2); } }
        public Image Star3 { get { return Star(3); } }
        public Image Star4 { get { return Star(4); } }
        public Image Star5 { get { return Star(5); } }

        private static readonly Image FullStar = new Image("res://ehres!Common.Star.png");
        private static readonly Image HalfStar = new Image("res://ehres!Common.StarHalf.png");
        private static readonly Image EmptyStar = new Image("res://ehres!Common.StarEmpty.png");

        private Image Star(int position)
        {
            double halves = Math.Round(video.Rating * 2, MidpointRounding.AwayFromZero);
            return halves >= position * 2 ? FullStar : halves >= position * 2 - 1 ? HalfStar : EmptyStar;
        }

        /// <summary>Created on first use, so only thumbnails that get shown are downloaded.</summary>
        public Image Thumbnail
        {
            get
            {
                if (thumbnail == null && video.ThumbnailUrl.Length > 0) thumbnail = new Image(video.ThumbnailUrl);
                return thumbnail;
            }
        }

        /// <summary>Replaces the feed data with the fuller single-video data.</summary>
        public void Update(Video full)
        {
            if (full.Title.Length == 0) return;
            if (full.ThumbnailUrl.Length == 0) full.ThumbnailUrl = video.ThumbnailUrl;
            if (full.Description.Length == 0) full.Description = video.Description;
            if (full.DurationSeconds == 0) full.DurationSeconds = video.DurationSeconds;
            if (full.ViewCount == 0) full.ViewCount = video.ViewCount;
            if (full.Published == null) full.Published = video.Published;
            video = full;
            foreach (string property in new[]
            {
                "Title", "HasTallTitle", "Author", "HasTallAuthor", "Duration", "HasDuration", "Synopsis", "Summary", "Info", "InfoOrPlayStatus", "ViewsAndDate",
                "DateAndDuration", "Audience", "HasRating", "Star1", "Star2", "Star3", "Star4", "Star5"
            }) FirePropertyChanged(property);
        }
    }
}
