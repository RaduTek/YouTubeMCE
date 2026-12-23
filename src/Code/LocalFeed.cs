using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Xml;
using System.Xml.Linq;

namespace YouTubeMCE
{
    /// <summary>
    /// A list saved on this PC: the favorites, the history, or the channels and playlists the user
    /// has added to the library. The files are the ones of YouTube for Windows, so both programs show the same lists. What that program has stored in
    /// them is kept as it is. Only use this from the application thread.
    /// </summary>
    public class LocalFeed
    {
        // YouTube for Windows shows an entry in the mode it was added in: videos or music.
        private const string VideosMode = "videos";
        private const string MusicMode = "music";

        private static readonly XNamespace Atom = "http://www.w3.org/2005/Atom";
        private static readonly XNamespace Media = "http://search.yahoo.com/mrss/";
        private static readonly XNamespace Gd = "http://schemas.google.com/g/2005";
        private static readonly XNamespace Yt = "http://gdata.youtube.com/schemas/2007";
        private static readonly XNamespace Local = "urn:youtube-win:local";

        private readonly string file;
        private readonly string title;
        private readonly int maxEntries;
        private XElement feed;
        private DateTime version;

        /// <param name="folder">Where the file is; see <see cref="DefaultFolder"/>.</param>
        /// <param name="name">The name of the file, without its extension.</param>
        /// <param name="title">The title in the file.</param>
        /// <param name="maxEntries">The oldest entries are dropped beyond this number. 0: no limit.</param>
        public LocalFeed(string folder, string name, string title, int maxEntries)
        {
            file = Path.Combine(folder, name + ".xml");
            this.title = title;
            this.maxEntries = maxEntries;
        }

        // The limit is the same as in YouTube for Windows.
        public static LocalFeed CreateHistory(string folder) { return new LocalFeed(folder, "history", "History", 500); }
        public static LocalFeed CreateFavorites(string folder) { return new LocalFeed(folder, "favorites", "Favorites", 0); }

        public static LocalFeed CreateSubscriptions(string folder) { return new LocalFeed(folder, "subscriptions", "Subscriptions", 0); }
        public static LocalFeed CreatePlaylists(string folder) { return new LocalFeed(folder, "playlists", "Playlists", 0); }

        /// <summary>The data folder of YouTube for Windows.</summary>
        public static string DefaultFolder
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "YouTube"); }
        }

        /// <summary>Raised after this program has added an entry.</summary>
        public event Action<FeedEntry> Added;

        /// <summary>Raised with the id of an entry that this program has removed.</summary>
        public event Action<string> Removed;

        /// <summary>Changes whenever either program saves the list.</summary>
        public DateTime Version
        {
            // A missing file has a time as well: some day in 1601.
            get { return File.GetLastWriteTimeUtc(file); }
        }

        /// <summary>Whether the entry is in the list, in either mode.</summary>
        public bool Contains(string id)
        {
            Load();
            return Find(id).Count > 0;
        }

        /// <summary>Some of the videos, newest first. Leaves out what was added in the music mode.</summary>
        /// <param name="start">The first one to return, counted from 1.</param>
        /// <param name="count">How many to return at most.</param>
        public FeedPage<Video> GetVideos(int start, int count)
        {
            return GetPage(start, count, delegate(XElement entry)
            {
                return GDataParser.ReadLocalVideo(entry, (string)entry.Element(Local + "added"));
            });
        }

        public FeedPage<Channel> GetChannels(int start, int count) { return GetPage<Channel>(start, count, GDataParser.ReadChannel); }
        public FeedPage<Playlist> GetPlaylists(int start, int count) { return GetPage<Playlist>(start, count, GDataParser.ReadPlaylist); }

        private FeedPage<T> GetPage<T>(int start, int count, Func<XElement, T> read)
        {
            Load();
            var page = new FeedPage<T>();
            foreach (XElement entry in feed.Elements(Atom + "entry"))
            {
                if ((string)entry.Element(Local + "mode") == MusicMode) continue;
                page.TotalResults++;
                if (page.TotalResults < start) continue;
                if (page.Items.Count == count)
                {
                    if (page.NextStartIndex == 0) page.NextStartIndex = start + count;
                    continue;
                }
                page.Items.Add(read(entry));
            }
            return page;
        }

        /// <summary>Puts an entry at the top of the list, in place of any earlier one with its id.</summary>
        public void Add(FeedEntry item)
        {
            Load();
            foreach (XElement old in Find(item.Id)) old.Remove();

            var video = item as Video;
            XElement entry = video != null ? CreateVideoEntry(video) : CreateLibraryEntry(item);
            entry.Add(new XElement(Local + "added", XmlConvert.ToString(DateTime.Now, XmlDateTimeSerializationMode.RoundtripKind)),
                      new XElement(Local + "mode", VideosMode));
            XElement first = feed.Element(Atom + "entry");
            if (first != null) first.AddBeforeSelf(entry);
            else feed.Add(entry);

            if (maxEntries > 0)
            {
                var entries = new List<XElement>(feed.Elements(Atom + "entry"));
                for (int i = maxEntries; i < entries.Count; i++) entries[i].Remove();
            }
            Save();
            if (Added != null) Added(item);
        }

        public void Remove(string id)
        {
            Load();
            List<XElement> entries = Find(id);
            if (entries.Count == 0) return;
            foreach (XElement entry in entries) entry.Remove();
            Save();
            if (Removed != null) Removed(id);
        }

        private List<XElement> Find(string id)
        {
            var found = new List<XElement>();
            foreach (XElement entry in feed.Elements(Atom + "entry"))
                if (GDataParser.ReadId(entry) == id) found.Add(entry);
            return found;
        }

        // ---- Entries ----------------------------------------------------------

        private static XElement CreateVideoEntry(Video video)
        {
            // YouTube for Windows reads the server's entries with the same code as its own files.
            XElement entry = video.Source != null ? new XElement(video.Source) : CreateBasicEntry(video);
            // Only the address of the comments. Nothing reads it.
            entry.Elements(Gd + "comments").Remove();
            entry.Elements(Atom + "updated").Remove();
            if (video.Published == null)
            {
                // The server filled in the current time, which would look like a real date later.
                entry.Elements(Atom + "published").Remove();
                entry.Elements(Media + "group").Elements(Yt + "uploaded").Remove();
            }
            // From an entry of one of these lists.
            entry.Elements(Local + "added").Remove();
            entry.Elements(Local + "mode").Remove();
            entry.Elements(Local + "localPath").Remove();
            return entry;
        }

        /// <summary>
        /// A channel or playlist, with the same few elements as YouTube for Windows saves. Pictures
        /// and counts change, so both programs ask the server for them.
        /// </summary>
        private static XElement CreateLibraryEntry(FeedEntry item)
        {
            var playlist = item as Playlist;
            XElement author = item.Source == null ? null : item.Source.Element(Atom + "author");
            if (author == null && playlist == null)
                author = new XElement(Atom + "author",
                    new XElement(Atom + "displayName", item.Title),
                    new XElement(Yt + "userId", item.Id));
            // The id is an attribute, since that is where YouTube for Windows looks first.
            var entry = new XElement(Atom + "entry",
                new XElement(Atom + "id", item.Id),
                new XElement(Atom + "title", item.Title),
                author,
                new XElement(Media + "group", new XElement(Yt + "videoid", new XAttribute("id", item.Id))));
            if (playlist != null) entry.Add(new XElement(Yt + "playlistId", item.Id));
            return entry;
        }

        /// <summary>For a video that didn't come from a feed.</summary>
        private static XElement CreateBasicEntry(Video video)
        {
            var entry = new XElement(Atom + "entry",
                new XElement(Atom + "id", "tag:youtube.com,2008:video:" + video.Id),
                new XElement(Atom + "title", video.Title),
                new XElement(Atom + "author", new XElement(Atom + "name", video.Author)),
                new XElement(Media + "group",
                    new XElement(Media + "title", video.Title),
                    new XElement(Media + "description", video.Description),
                    new XElement(Yt + "duration", new XAttribute("seconds", video.DurationSeconds)),
                    new XElement(Yt + "videoid", new XAttribute("id", video.Id), video.Id)));
            if (video.Published != null)
                entry.Add(new XElement(Atom + "published", XmlConvert.ToString(video.Published.Value, XmlDateTimeSerializationMode.Utc)));
            return entry;
        }

        // ---- File -------------------------------------------------------------

        /// <summary>
        /// Reads the file again if it has changed, since YouTube for Windows can be running too.
        /// Throws when it can't be read, so that a damaged file is never overwritten.
        /// </summary>
        private void Load()
        {
            // YouTube for Windows deletes the file a moment before it puts the new one in place.
            for (int i = 0; i < 5 && !File.Exists(file) && File.Exists(file + ".tmp"); i++) Thread.Sleep(50);

            DateTime current = Version;
            if (feed != null && current == version) return;
            feed = null;
            if (File.Exists(file))
            {
                using (var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (XmlReader reader = XmlReader.Create(stream))
                {
                    XElement root = XDocument.Load(reader).Root;
                    if (root.Name != Atom + "feed") throw new InvalidDataException(file + " isn't a feed.");
                    feed = root;
                }
            }
            else
            {
                feed = new XElement(Atom + "feed",
                    new XAttribute("xmlns", Atom.NamespaceName),
                    new XAttribute(XNamespace.Xmlns + "media", Media.NamespaceName),
                    new XAttribute(XNamespace.Xmlns + "yt", Yt.NamespaceName),
                    new XAttribute(XNamespace.Xmlns + "local", Local.NamespaceName),
                    new XElement(Atom + "title", title));
            }
            version = current;
        }

        private void Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                // Written next to the old one first, so that a failure can't damage that.
                string temporary = file + ".mce.tmp";
                var settings = new XmlWriterSettings();
                settings.Indent = true;
                settings.Encoding = new UTF8Encoding(false);
                settings.NewLineHandling = NewLineHandling.Entitize;
                using (XmlWriter writer = XmlWriter.Create(temporary, settings)) new XDocument(feed).Save(writer);
                if (File.Exists(file)) File.Replace(temporary, file, null);
                else File.Move(temporary, file);
                version = Version;
            }
            catch (Exception)
            {
                // What is in memory isn't what is in the file any more.
                feed = null;
                throw;
            }
        }
    }
}
