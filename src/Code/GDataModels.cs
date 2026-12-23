using System;
using System.Collections.Generic;
using System.Xml.Linq;

namespace YouTubeMCE
{
    /// <summary>One video from a GData feed. Plain data, no Media Center types.</summary>
    public class Video
    {
        public string Id = "";
        public string Title = "";
        public string Description = "";
        public string Author = "";
        /// <summary>Null when the server doesn't know the date.</summary>
        public DateTime? Published;
        public int DurationSeconds;
        public long ViewCount;
        public double Rating;
        public long RaterCount;
        public long Likes;
        public long Dislikes;
        public string ThumbnailUrl = "";
        /// <summary>The feed entry it was read from, to save the video in a <see cref="LocalFeed"/>.</summary>
        public XElement Source;
    }

    public class Comment
    {
        public string Author = "";
        public string Text = "";
        public DateTime? Published;
        public long Likes;
    }

    /// <summary>One page of a feed.</summary>
    public class FeedPage<T>
    {
        public readonly List<T> Items = new List<T>();
        public long TotalResults;
        /// <summary>start-index of the next page, or 0 when this is the last one.</summary>
        public int NextStartIndex;
    }
}
