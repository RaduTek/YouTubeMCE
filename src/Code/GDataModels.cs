using System;
using System.Collections.Generic;
using System.Xml.Linq;

namespace YouTubeMCE
{
    /// <summary>One entry of a GData feed. Plain data, no Media Center types.</summary>
    public abstract class FeedEntry
    {
        public string Id = "";
        public string Title = "";
        public string Description = "";
        public string ThumbnailUrl = "";
        /// <summary>The feed entry it was read from, to save it in a <see cref="LocalFeed"/>.</summary>
        public XElement Source;
    }

    public class Video : FeedEntry
    {
        public string Author = "";
        /// <summary>The id of the author's channel, or its name. Can be empty.</summary>
        public string AuthorId = "";
        /// <summary>Null when the server doesn't know the date.</summary>
        public DateTime? Published;
        public int DurationSeconds;
        public long ViewCount;
        public double Rating;
        public long RaterCount;
        public long Likes;
        public long Dislikes;
    }

    public class Channel : FeedEntry
    {
        /// <summary>0 when that isn't known. Search results and saved channels never have it.</summary>
        public long Subscribers;
        /// <summary>0 when that isn't known.</summary>
        public long VideoCount;
    }

    public class Playlist : FeedEntry
    {
        public string Author = "";
        /// <summary>The id of the author's channel, or its name. Can be empty.</summary>
        public string AuthorId = "";
        /// <summary>0 when that isn't known, as in saved playlists.</summary>
        public long VideoCount;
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
