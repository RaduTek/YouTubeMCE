using System;
using Microsoft.MediaCenter.UI;

namespace YouTubeMCE
{
    /// <summary>What a gallery shows: a video, a channel or a playlist.</summary>
    public abstract class FeedItem : ModelItem
    {
        private readonly GalleryModel gallery;
        private readonly Command open;
        private Image thumbnail;
        private string thumbnailUrl = "";
        private bool inFront;

        protected FeedItem(GalleryModel gallery, string title) : base(gallery, title)
        {
            this.gallery = gallery;
            open = new Command(this, title, delegate { OnOpen(); });
        }

        protected GalleryModel Gallery { get { return gallery; } }
        protected App App { get { return gallery.App; } }

        /// <summary>What is known so far.</summary>
        public abstract FeedEntry Entry { get; }
        public string Id { get { return Entry.Id; } }
        public string Title { get { return Entry.Title; } }

        public Command Open { get { return open; } }
        protected abstract void OnOpen();

        /// <summary>For the Play key. Null for what can't be played.</summary>
        public virtual Command Play { get { return null; } }

        /// <summary>
        /// Whether the item is shown in front of the page, next to its menu, and so not in its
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

        /// <summary>The line under the title, below the gallery.</summary>
        public abstract string Info { get; }

        /// <summary>What the gallery shows under that: progress or an error.</summary>
        public virtual string PlayStatus { get { return ""; } }

        public virtual string Synopsis { get { return Entry.Description; } }

        /// <summary>The description on one line, for under the gallery.</summary>
        public string Summary { get { return Entry.Description.Replace("\r", " ").Replace("\n", " "); } }

        /// <summary>Whether the text has taller lines than usual, so that the panels can make up for it.</summary>
        public bool HasTallTitle { get { return Format.HasTallLetters(Title); } }

        /// <summary>Created on first use, so only thumbnails that get shown are downloaded.</summary>
        public virtual Image Thumbnail
        {
            get
            {
                if (thumbnailUrl != Entry.ThumbnailUrl)
                {
                    thumbnailUrl = Entry.ThumbnailUrl;
                    thumbnail = new Image(thumbnailUrl);
                }
                return thumbnail;
            }
        }

        // ---- Rating, as five of Media Center's own star images ------------------

        /// <summary>From 0 to 5, or 0 when there is none.</summary>
        protected virtual double Rating { get { return 0; } }

        public bool HasRating { get { return Rating > 0; } }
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
            double halves = Math.Round(Rating * 2, MidpointRounding.AwayFromZero);
            return halves >= position * 2 ? FullStar : halves >= position * 2 - 1 ? HalfStar : EmptyStar;
        }

        protected void FireChanged(params string[] properties)
        {
            foreach (string property in properties) FirePropertyChanged(property);
        }
    }
}
