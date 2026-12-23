using System;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace YouTubeMCE
{
    /// <summary>Turns GData v2 Atom XML into the plain model classes.</summary>
    public static class GDataParser
    {
        private static readonly XNamespace Atom = "http://www.w3.org/2005/Atom";
        private static readonly XNamespace Media = "http://search.yahoo.com/mrss/";
        private static readonly XNamespace OpenSearch = "http://a9.com/-/spec/opensearchrss/1.0/";
        private static readonly XNamespace Gd = "http://schemas.google.com/g/2005";
        private static readonly XNamespace Yt = "http://gdata.youtube.com/schemas/2007";

        /// <param name="xml">The feed document.</param>
        /// <param name="served">When the server sent it; see <see cref="ParseDate"/>.</param>
        public static FeedPage<Video> ParseVideoFeed(string xml, DateTime served)
        {
            return ParseFeed(xml, delegate(XElement entry) { return ReadVideo(entry, served); });
        }

        public static FeedPage<Channel> ParseChannelFeed(string xml) { return ParseFeed<Channel>(xml, ReadChannel); }
        public static FeedPage<Playlist> ParsePlaylistFeed(string xml) { return ParseFeed<Playlist>(xml, ReadPlaylist); }

        private static FeedPage<T> ParseFeed<T>(string xml, Func<XElement, T> read) where T : FeedEntry
        {
            XElement feed = XDocument.Parse(xml).Root;
            var page = new FeedPage<T>();
            ReadPaging(feed, page);
            foreach (XElement entry in feed.Elements(Atom + "entry"))
            {
                T item = read(entry);
                if (item.Id.Length > 0) page.Items.Add(item);
            }
            return page;
        }

        public static Video ParseVideoEntry(string xml, DateTime served)
        {
            return ReadVideo(XDocument.Parse(xml).Root, served);
        }

        /// <summary>Reads the profile of a channel.</summary>
        public static Channel ParseChannelEntry(string xml)
        {
            return ReadChannel(XDocument.Parse(xml).Root);
        }

        /// <summary>Reads what the feed of a playlist's videos says about the playlist itself.</summary>
        public static Playlist ParsePlaylistInfo(string xml)
        {
            return ReadPlaylist(XDocument.Parse(xml).Root);
        }

        /// <summary>Reads an entry of a <see cref="LocalFeed"/>.</summary>
        /// <param name="added">When the entry was saved, which was soon after the server sent it.</param>
        public static Video ReadLocalVideo(XElement entry, string added)
        {
            DateTime date;
            if (!DateTime.TryParse(added, CultureInfo.InvariantCulture,
                    DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out date)) date = DateTime.UtcNow;
            return ReadVideo(entry, date);
        }

        public static string ReadId(XElement entry)
        {
            XElement group = entry.Element(Media + "group");
            XElement id = group == null ? null : group.Element(Yt + "videoid");
            string text = Text(id);
            return text.Length > 0 ? text : Attr(id, "id");
        }

        public static FeedPage<Comment> ParseCommentFeed(string xml, DateTime served)
        {
            XElement feed = XDocument.Parse(xml).Root;
            var page = new FeedPage<Comment>();
            ReadPaging(feed, page);
            foreach (XElement entry in feed.Elements(Atom + "entry"))
            {
                var comment = new Comment();
                comment.Author = AuthorName(entry);
                comment.Text = Text(entry.Element(Atom + "content"));
                comment.Published = ParseDate(Text(entry.Element(Atom + "published")), served);
                comment.Likes = Number(Attr(entry.Element(Yt + "rating"), "numLikes"));
                if (comment.Text.Length > 0) page.Items.Add(comment);
            }
            return page;
        }

        private static void ReadPaging<T>(XElement feed, FeedPage<T> page)
        {
            page.TotalResults = Number(Text(feed.Element(OpenSearch + "totalResults")));
            foreach (XElement link in feed.Elements(Atom + "link"))
            {
                if (Attr(link, "rel") != "next") continue;
                // Only the position is used. The host in the link is whatever the server
                // believes its own address is, which can be wrong behind a proxy.
                Match m = Regex.Match(Attr(link, "href"), @"[?&]start-index=(\d+)");
                if (m.Success) page.NextStartIndex = (int)Number(m.Groups[1].Value);
            }
        }

        private static Video ReadVideo(XElement entry, DateTime served)
        {
            XElement group = entry.Element(Media + "group") ?? new XElement("none");
            XElement rating = entry.Element(Gd + "rating");
            XElement likes = entry.Element(Yt + "rating");

            var video = new Video();
            video.Source = entry;
            video.Id = ReadId(entry);
            video.Title = Text(entry.Element(Atom + "title"));
            video.Description = Text(group.Element(Media + "description"));
            video.Author = AuthorName(entry);
            video.AuthorId = AuthorId(entry);
            video.Published = ParseDate(Text(entry.Element(Atom + "published")), served);
            video.DurationSeconds = (int)Number(Attr(group.Element(Yt + "duration"), "seconds"));
            video.ViewCount = Number(Attr(entry.Element(Yt + "statistics"), "viewCount"));
            video.RaterCount = Number(Attr(rating, "numRaters"));
            double average;
            if (double.TryParse(Attr(rating, "average"), NumberStyles.Float, CultureInfo.InvariantCulture, out average))
                video.Rating = average;
            video.Likes = Number(Attr(likes, "numLikes"));
            video.Dislikes = Number(Attr(likes, "numDislikes"));
            video.ThumbnailUrl = PickThumbnail(group);
            return video;
        }

        /// <summary>Reads a profile, a search result or a saved channel.</summary>
        public static Channel ReadChannel(XElement entry)
        {
            var channel = new Channel();
            channel.Source = entry;
            channel.Id = AuthorId(entry);
            // The name that YouTube for Windows knows a saved channel by.
            string savedId = ReadId(entry);
            if (savedId.Length > 0) channel.Id = savedId;
            // The title of a profile is "<name> Channel".
            channel.Title = AuthorName(entry);
            if (channel.Title.Length == 0) channel.Title = Text(entry.Element(Atom + "title"));
            channel.Description = Text(entry.Element(Atom + "content"));
            // They come in any size: this is the largest one shown.
            string url = Regex.Replace(Attr(entry.Element(Media + "thumbnail"), "url"), @"=s\d+-", "=s176-");
            // The server sends http addresses, for old PCs. The ones of older pictures only work with https.
            channel.ThumbnailUrl = Regex.Replace(url, "^http://([^/]+/ytc/)", "https://$1");
            channel.Subscribers = Number(Attr(entry.Element(Yt + "statistics"), "subscriberCount"));
            // In search results without subscribers, this is either count, depending on what the
            // server has in its cache.
            if (channel.Subscribers > 0)
                foreach (XElement link in entry.Elements(Gd + "feedLink"))
                    if (Attr(link, "rel").EndsWith("#user.uploads", StringComparison.Ordinal))
                        channel.VideoCount = Number(Attr(link, "countHint"));
            return channel;
        }

        /// <summary>Reads a search result, a playlist of a channel or a saved playlist.</summary>
        public static Playlist ReadPlaylist(XElement entry)
        {
            var playlist = new Playlist();
            playlist.Source = entry;
            playlist.Id = Text(entry.Element(Yt + "playlistId"));
            if (playlist.Id.Length == 0) playlist.Id = ReadId(entry);
            playlist.Title = Text(entry.Element(Atom + "title"));
            playlist.Description = Text(entry.Element(Yt + "description"));
            playlist.Author = AuthorName(entry);
            playlist.AuthorId = AuthorId(entry);
            playlist.VideoCount = Number(Text(entry.Element(Yt + "countHint")));
            string url = PickThumbnail(entry.Element(Media + "group") ?? new XElement("none"));
            // The one of its first video, in any of several sizes.
            Match m = Regex.Match(url, @"^(https?://[^/]+/vi/[^/]+/)");
            playlist.ThumbnailUrl = m.Success ? m.Groups[1].Value + "mqdefault.jpg" : url;
            return playlist;
        }

        private static string PickThumbnail(XElement group)
        {
            string url = "";
            foreach (XElement thumb in group.Elements(Media + "thumbnail"))
            {
                string name = Attr(thumb, Yt + "name");
                if (url.Length == 0 || name == "poster") url = Attr(thumb, "url");
            }
            // default/hqdefault are 4:3 with black bars; mqdefault is the same frame in 16:9.
            return Regex.Replace(url, @"/(hq)?default\.jpg$", "/mqdefault.jpg");
        }

        /// <summary>
        /// BackTube fills in the current time when it doesn't know a date, because old clients
        /// reject entries without one. Such dates are reported as unknown (null).
        /// </summary>
        private static DateTime? ParseDate(string text, DateTime served)
        {
            DateTime date;
            if (!DateTime.TryParse(text, CultureInfo.InvariantCulture,
                    DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out date)) return null;
            // What YouTube for Windows saves when there was no date.
            if (date.Year < 1990) return null;
            if (Math.Abs((served.ToUniversalTime() - date).TotalSeconds) < 90) return null;
            return date;
        }

        private static string AuthorName(XElement entry)
        {
            XElement author = entry.Element(Atom + "author");
            if (author == null) return "";
            string name = Text(author.Element(Atom + "displayName"));
            return name.Length > 0 ? name : Text(author.Element(Atom + "name"));
        }

        /// <summary>What a channel is saved under, the same as in YouTube for Windows.</summary>
        private static string AuthorId(XElement entry)
        {
            XElement author = entry.Element(Atom + "author");
            if (author == null) return "";
            string id = Text(author.Element(Yt + "userId"));
            return id.Length > 0 ? id : Text(author.Element(Atom + "name"));
        }

        private static string Text(XElement element)
        {
            return element == null ? "" : element.Value.Trim();
        }

        private static string Attr(XElement element, XName name)
        {
            XAttribute attribute = element == null ? null : element.Attribute(name);
            return attribute == null ? "" : attribute.Value;
        }

        private static long Number(string text)
        {
            long value;
            return long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value) ? value : 0;
        }
    }
}
