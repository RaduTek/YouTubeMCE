using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using YouTubeMCE;

/// <summary>
/// Console tests for everything that doesn't need Media Center. Run with test.ps1.
/// "Tests.exe live" also calls the server from the plugin's settings.
/// </summary>
internal static class Tests
{
    private static int failures;

    private static int Main(string[] args)
    {
        System.Threading.Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
        string samples = args[0];
        // When the samples were downloaded.
        var served = new DateTime(2026, 12, 23, 11, 30, 40, DateTimeKind.Utc);

        FeedPage<Video> search = GDataParser.ParseVideoFeed(Read(samples, "search.xml"), served);
        Equal("search count", 3, search.Items.Count);
        Equal("search next", 4, search.NextStartIndex);
        Equal("search views", 317000000L, search.Items[1].ViewCount);
        Equal("search id", "bFLow5StvvU", search.Items[1].Id);
        Equal("search author", "50 Cent", search.Items[1].Author);
        Equal("search duration", 227, search.Items[1].DurationSeconds);
        Equal("search rating", 4.88, search.Items[1].Rating);
        Equal("known date kept", 2009, search.Items[1].Published.Value.Year);
        Equal("made-up date dropped", null, search.Items[2].Published);
        Equal("16:9 thumbnail", "http://i.ytimg.com/vi/bFLow5StvvU/mqdefault.jpg", search.Items[1].ThumbnailUrl);

        FeedPage<Video> popular = GDataParser.ParseVideoFeed(Read(samples, "popular.xml"), served);
        Equal("popular first", "PSY - GANGNAM STYLE", popular.Items[0].Title);
        Equal("popular views over int", 5500000000L, popular.Items[0].ViewCount);

        Video video = GDataParser.ParseVideoEntry(Read(samples, "video.xml"), served);
        Equal("video id", "dQw4w9WgXcQ", video.Id);
        Equal("video likes", 19596992L, video.Likes);
        True("video description", video.Description.Length > 100);

        FeedPage<Comment> comments = GDataParser.ParseCommentFeed(Read(samples, "comments.xml"), served);
        Equal("comment count", 3, comments.Items.Count);
        Equal("comment author", "viewer1", comments.Items[0].Author);
        Equal("comment text", "Comment number 1 & more", comments.Items[0].Text);
        Equal("comment next", 4, comments.NextStartIndex);

        FeedPage<Video> empty = GDataParser.ParseVideoFeed("<feed xmlns=\"http://www.w3.org/2005/Atom\"/>", served);
        Equal("empty feed", 0, empty.Items.Count);
        Equal("empty feed next", 0, empty.NextStartIndex);

        Equal("duration", "3:47", Format.Duration(227));
        Equal("long duration", "1:00:05", Format.Duration(3605));
        Equal("no duration", "", Format.Duration(0));
        Equal("short K", "999K", Format.Short(999999));
        Equal("short M", "1.2M", Format.Short(1234567));
        Equal("short B", "5.5B", Format.Short(5500000000));
        Equal("tall Korean", true, Format.HasTallLetters("PSY - GANGNAM STYLE(\uAC15\uB0A8\uC2A4\uD0C0\uC77C) M/V"));
        Equal("tall emoji", true, Format.HasTallLetters("Best moments \uD83D\uDE02"));
        Equal("tall symbol", true, Format.HasTallLetters("\u2605 Star"));
        Equal("not tall", false, Format.HasTallLetters("Beyonc\u00E9 \u2013 \u201CHalo\u201D \u041C\u043E\u0441\u043A\u0432\u0430"));
        Equal("ago years", "2 years ago", Format.Ago(served.AddDays(-730), served));
        Equal("ago year", "1 year ago", Format.Ago(served.AddDays(-365), served));
        Equal("ago month", "1 month ago", Format.Ago(served.AddDays(-30), served));
        Equal("ago weeks", "2 weeks ago", Format.Ago(served.AddDays(-14), served));
        Equal("ago unknown", "", Format.Ago(null, served));
        Equal("join", "a  |  b", Format.Join("a", "", null, "b"));

        Equal("server scheme", "http://media:5000", GDataClient.NormalizeServer(" media:5000/ "));
        Equal("server https", "https://media", GDataClient.NormalizeServer("https://media"));

        Equal("video channel", "UCuAXFkgsw1L7xaCfnd5JJOw", video.AuthorId);
        FeedPage<Channel> channels = GDataParser.ParseChannelFeed(Read(samples, "channels.xml"));
        Equal("channel count", 3, channels.Items.Count);
        Equal("channel next", 4, channels.NextStartIndex);
        Equal("channel id", "UCrDkAvwZum-UTjHmzDI2iIw", channels.Items[0].Id);
        Equal("channel title", "officialpsy", channels.Items[0].Title);
        Equal("channel description", "PSY Official YouTube Channel", channels.Items[0].Description);
        True("channel picture size", channels.Items[0].ThumbnailUrl.Contains("=s176-c"));
        Equal("old channel picture", "https://yt3.googleusercontent.com/ytc/abc=s176-c", GDataParser.ParseChannelEntry(
            "<entry xmlns=\"http://www.w3.org/2005/Atom\"><thumbnail xmlns=\"http://search.yahoo.com/mrss/\" " +
            "url=\"http://yt3.googleusercontent.com/ytc/abc=s900-c\"/></entry>").ThumbnailUrl);
        Equal("search has no subscribers", 0L, channels.Items[0].Subscribers);
        Equal("search count could be either", 0L, channels.Items[0].VideoCount);
        Channel channel = GDataParser.ParseChannelEntry(Read(samples, "channel.xml"));
        Equal("profile id", channels.Items[0].Id, channel.Id);
        Equal("profile title", "officialpsy", channel.Title);
        Equal("profile subscribers", 20600000L, channel.Subscribers);
        Equal("profile videos", 228L, channel.VideoCount);

        FeedPage<Playlist> playlists = GDataParser.ParsePlaylistFeed(Read(samples, "playlists.xml"));
        Equal("playlist count", 3, playlists.Items.Count);
        Equal("playlist id", "PLxA687tYuMWipwxswPER_eFxn7Rx9zLs6", playlists.Items[1].Id);
        Equal("playlist videos", 43L, playlists.Items[1].VideoCount);
        Equal("playlist author", "Revive Music", playlists.Items[1].Author);
        Equal("playlist channel", "UCYXIviXPAaaaU_AOotpXTAw", playlists.Items[1].AuthorId);
        Equal("playlist thumbnail", "http://i.ytimg.com/vi/8dJyRm2jJ-U/mqdefault.jpg", playlists.Items[1].ThumbnailUrl);
        Playlist playlist = GDataParser.ParsePlaylistInfo(Read(samples, "playlist.xml"));
        Equal("playlist info id", "PLu8-5UhSJGkLn5VkwSPVJ1iDyup6vitHR", playlist.Id);
        Equal("playlist info videos", 24L, playlist.VideoCount);
        Equal("playlist info thumbnail", "http://i.ytimg.com/vi/8dJyRm2jJ-U/mqdefault.jpg", playlist.ThumbnailUrl);
        Equal("playlist feed", 2, GDataParser.ParseVideoFeed(Read(samples, "playlist.xml"), served).Items.Count);

        LocalFeedTests(video, search);
        LibraryTests(samples, channel, playlists.Items[1]);
        UpdateTests();

        if (args.Length > 1 && args[1] == "live") Live();

        Console.WriteLine(failures == 0 ? "All tests passed." : failures + " test(s) FAILED.");
        return failures == 0 ? 0 : 1;
    }

    /// <summary>Favorites and history, in files like the ones of YouTube for Windows.</summary>
    private static void LocalFeedTests(Video video, FeedPage<Video> search)
    {
        string folder = Path.Combine(Path.GetTempPath(), "YouTubeMCE-tests-" + Guid.NewGuid());
        string file = Path.Combine(folder, "favorites.xml");
        try
        {
            LocalFeed favorites = LocalFeed.CreateFavorites(folder);
            Equal("no file", 0, favorites.GetVideos(1, 50).Items.Count);
            True("no file made by reading", !Directory.Exists(folder));

            favorites.Add(video);
            True("favorite added", favorites.Contains(video.Id));
            string xml = File.ReadAllText(file);
            True("tagged as a video", xml.Contains("<local:mode>videos</local:mode>"));
            True("date added", xml.Contains("<local:added>" + DateTime.Now.Year));
            Video saved = LocalFeed.CreateFavorites(folder).GetVideos(1, 50).Items[0];
            Equal("saved title", video.Title, saved.Title);
            Equal("saved author", video.Author, saved.Author);
            Equal("saved description", video.Description, saved.Description);
            Equal("saved date", video.Published, saved.Published);
            Equal("saved duration", video.DurationSeconds, saved.DurationSeconds);
            Equal("saved thumbnail", video.ThumbnailUrl, saved.ThumbnailUrl);

            favorites.Add(search.Items[2]);
            Equal("newest first", search.Items[2].Id, favorites.GetVideos(1, 50).Items[0].Id);
            Equal("unknown date stays unknown", null, favorites.GetVideos(1, 50).Items[0].Published);
            True("made-up date not saved", !favorites.GetVideos(1, 1).Items[0].Source.ToString().Contains("published>"));
            favorites.Add(saved);
            Equal("added again", 2, favorites.GetVideos(1, 50).Items.Count);
            Equal("added again is first", video.Id, favorites.GetVideos(1, 50).Items[0].Id);

            // YouTube for Windows adds a song and an entry without a tag, and changes nothing else.
            const string Entry = "<entry><title>{0}</title><media:group xmlns:media=\"http://search.yahoo.com/mrss/\">" +
                "<yt:videoid xmlns:yt=\"http://gdata.youtube.com/schemas/2007\"{1}</media:group>{2}</entry>";
            xml = File.ReadAllText(file);
            int first = xml.IndexOf("<entry", StringComparison.Ordinal);
            File.WriteAllText(file, xml.Insert(first,
                string.Format(Entry, "Song", ">song0000001</yt:videoid>", "<local:mode>music</local:mode>") +
                string.Format(Entry, "Old", " id=\"old00000001\"/>", "")));
            File.SetLastWriteTimeUtc(file, DateTime.UtcNow.AddSeconds(5));
            FeedPage<Video> page = favorites.GetVideos(1, 2);
            Equal("other program's entry", "old00000001", page.Items[0].Id);
            Equal("songs left out", 3L, page.TotalResults);
            Equal("local next page", 3, page.NextStartIndex);
            page = favorites.GetVideos(3, 2);
            Equal("local last page", 1, page.Items.Count);
            Equal("local last page next", 0, page.NextStartIndex);
            True("song is a favorite", favorites.Contains("song0000001"));
            favorites.Remove(video.Id);
            True("removed", !favorites.Contains(video.Id));
            True("song kept", File.ReadAllText(file).Contains("<local:mode>music</local:mode>"));

            File.WriteAllText(file, "<feed");
            File.SetLastWriteTimeUtc(file, DateTime.UtcNow.AddSeconds(10));
            Throws("damaged file", delegate { favorites.Add(video); });
            Equal("damaged file kept", "<feed", File.ReadAllText(file));

            LocalFeed history = LocalFeed.CreateHistory(folder);
            for (int i = 0; i < 502; i++)
            {
                var watched = new Video();
                watched.Id = "video" + i;
                watched.Title = "Video & " + i;
                history.Add(watched);
            }
            page = history.GetVideos(1, 1000);
            Equal("history limit", 500, page.Items.Count);
            Equal("history newest", "Video & 501", page.Items[0].Title);
        }
        finally
        {
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }
    }

    /// <summary>Saved channels and playlists, next to the ones YouTube for Windows has written.</summary>
    private static void LibraryTests(string samples, Channel channel, Playlist playlist)
    {
        string folder = Path.Combine(Path.GetTempPath(), "YouTubeMCE-tests-" + Guid.NewGuid());
        Directory.CreateDirectory(folder);
        try
        {
            string file = Path.Combine(folder, "subscriptions.xml");
            File.Copy(Path.Combine(samples, "subscriptions.xml"), file);
            LocalFeed subscriptions = LocalFeed.CreateSubscriptions(folder);
            FeedPage<Channel> saved = subscriptions.GetChannels(1, 50);
            Equal("saved channels", 1, saved.Items.Count);
            Equal("saved channel id", "UC1ydE9gDHTdvbNVIgEKIKzw", saved.Items[0].Id);
            Equal("saved channel title", "VWestlife", saved.Items[0].Title);
            subscriptions.Add(channel);
            True("subscribed", subscriptions.Contains(channel.Id));
            string xml = File.ReadAllText(file);
            True("channel id as in the other program", xml.Contains("<yt:videoid id=\"" + channel.Id + "\" />"));
            True("counts not saved", !xml.Contains("statistics"));
            saved = LocalFeed.CreateSubscriptions(folder).GetChannels(1, 50);
            Equal("new channel first", channel.Id, saved.Items[0].Id);
            Equal("new channel title", channel.Title, saved.Items[0].Title);
            Equal("other channel kept", "VWestlife", saved.Items[1].Title);
            // From a video, without anything but its name and id.
            var basic = new Channel();
            basic.Id = "UCbasic";
            basic.Title = "Basic & more";
            subscriptions.Add(basic);
            Equal("basic channel", "Basic & more", LocalFeed.CreateSubscriptions(folder).GetChannels(1, 1).Items[0].Title);
            subscriptions.Remove(channel.Id);
            True("unsubscribed", !subscriptions.Contains(channel.Id));

            File.Copy(Path.Combine(samples, "saved-playlists.xml"), Path.Combine(folder, "playlists.xml"));
            LocalFeed playlists = LocalFeed.CreatePlaylists(folder);
            playlists.Add(playlist);
            FeedPage<Playlist> page = LocalFeed.CreatePlaylists(folder).GetPlaylists(1, 50);
            Equal("saved playlists", 2, page.Items.Count);
            Equal("new playlist first", playlist.Id, page.Items[0].Id);
            Equal("new playlist author", playlist.Author, page.Items[0].Author);
            Equal("other playlist", "PLexample0000000000000000000000001", page.Items[1].Id);
            True("other playlist found", playlists.Contains(page.Items[1].Id));
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    /// <summary>Publishes signed updates on a local web server, then tampers with them.</summary>
    private static void UpdateTests()
    {
        string folder = Path.Combine(Path.GetTempPath(), "YouTubeMCE-tests-" + Guid.NewGuid());
        byte[] installer = Encoding.ASCII.GetBytes("installer");
        string manifest = "<update><version>1.0.10.2</version><file>Setup.exe</file><size>9</size><sha256>" + HashOf(installer) +
                          "</sha256><notes>Fast &amp; new</notes></update>";
        using (var rsa = new RSACryptoServiceProvider(2048, new CspParameters(24)))
        using (var server = new FileServer())
        {
            rsa.PersistKeyInCsp = false;
            string key = rsa.ToXmlString(false);
            Action<string> publish = delegate(string text)
            {
                byte[] bytes = Encoding.UTF8.GetBytes(text);
                server.Files["/latest.xml"] = bytes;
                server.Files["/latest-signature.txt"] = Encoding.ASCII.GetBytes(Convert.ToBase64String(rsa.SignData(bytes, "SHA256")));
            };

            publish(manifest);
            server.Files["/Setup.exe"] = installer;
            UpdateInfo info = Updates.GetLatest(server.Url, key);
            Equal("update version", new Version(1, 0, 10, 2), info.Version);
            True("update order", info.Version > new Version(1, 0, 9, 30000));
            Equal("update notes", "Fast & new", info.Notes);
            string path = Updates.Download(server.Url, info, folder);
            Equal("update download", "installer", File.ReadAllText(path));

            server.Files["/Setup.exe"] = Encoding.ASCII.GetBytes("Installer");
            Throws("changed installer", delegate { Updates.Download(server.Url, info, folder); });
            True("changed installer deleted", !File.Exists(path));
            server.Files["/Setup.exe"] = Encoding.ASCII.GetBytes("installer and more");
            Throws("longer installer", delegate { Updates.Download(server.Url, info, folder); });

            server.Files["/latest.xml"] = Encoding.UTF8.GetBytes(manifest.Replace("1.0.10.2", "1.0.10.3"));
            Throws("changed manifest", delegate { Updates.GetLatest(server.Url, key); });
            publish(manifest);
            using (var other = new RSACryptoServiceProvider(2048, new CspParameters(24)))
            {
                other.PersistKeyInCsp = false;
                Throws("other key", delegate { Updates.GetLatest(server.Url, other.ToXmlString(false)); });
            }
            publish(manifest.Replace("Setup.exe", "..\\Setup.exe"));
            Throws("file outside the folder", delegate { Updates.GetLatest(server.Url, key); });
            server.Files.Clear();
            Throws("nothing published", delegate { Updates.GetLatest(server.Url, key); });
        }
        Directory.Delete(folder, true);
    }

    private static string HashOf(byte[] data)
    {
        return BitConverter.ToString(new SHA256Managed().ComputeHash(data)).Replace("-", "");
    }

    private static void Throws(string name, Action action)
    {
        bool thrown = false;
        try { action(); }
        catch (Exception) { thrown = true; }
        True(name + " refused", thrown);
    }

    /// <summary>A minimal web server. HttpListener would need administrator rights on some PCs.</summary>
    private sealed class FileServer : IDisposable
    {
        public readonly Dictionary<string, byte[]> Files = new Dictionary<string, byte[]>();
        private readonly TcpListener listener = new TcpListener(IPAddress.Loopback, 0);

        public FileServer()
        {
            listener.Start();
            var thread = new Thread(Serve);
            thread.IsBackground = true;
            thread.Start();
        }

        public string Url { get { return "http://127.0.0.1:" + ((IPEndPoint)listener.LocalEndpoint).Port + "/"; } }

        public void Dispose() { listener.Stop(); }

        private void Serve()
        {
            try
            {
                while (true)
                    using (TcpClient client = listener.AcceptTcpClient())
                    using (NetworkStream stream = client.GetStream())
                    {
                        var reader = new StreamReader(stream);
                        string path = (reader.ReadLine() ?? "").Split(' ')[1];
                        while (!string.IsNullOrEmpty(reader.ReadLine())) { }
                        byte[] body;
                        bool found = Files.TryGetValue(path, out body);
                        if (!found) body = new byte[0];
                        byte[] head = Encoding.ASCII.GetBytes("HTTP/1.1 " + (found ? "200 OK" : "404 Not Found") +
                            "\r\nConnection: close\r\nContent-Length: " + body.Length + "\r\n\r\n");
                        stream.Write(head, 0, head.Length);
                        stream.Write(body, 0, body.Length);
                    }
            }
            catch (SocketException) { }   // Dispose
        }
    }

    private static void Live()
    {
        var client = new GDataClient(AppSettings.ReadServer());
        FeedPage<Video> search = client.GetVideos("videos?q=windows%207&orderby=relevance", 1, 20);
        Console.WriteLine("live search: " + search.Items.Count + " videos, next " + search.NextStartIndex);
        True("live search", search.Items.Count > 0);
        FeedPage<Video> second = client.GetVideos("videos?q=windows%207&orderby=relevance", search.NextStartIndex, 20);
        True("live second page", second.Items.Count > 0 && second.Items[0].Id != search.Items[0].Id);
        foreach (HomeFeed feed in HomeFeed.All)
        {
            FeedPage<Video> page = client.GetVideos(feed.Path, 1, 50);
            Console.WriteLine("live " + feed.Title + ": " + page.Items.Count + " of " + page.TotalResults);
            True("live " + feed.Title, page.Items.Count > 0);
        }
        True("live comments", client.GetComments("dQw4w9WgXcQ", 1, 20).Items.Count > 0);
        True("live related", client.GetVideos("videos/dQw4w9WgXcQ/related", 1, 20).Items.Count > 0);
        FeedPage<Channel> channels = client.GetChannels("channels?q=psy", 1, 20);
        True("live channels", channels.Items.Count > 0);
        Channel channel = client.GetChannel("UCrDkAvwZum-UTjHmzDI2iIw");
        True("live subscribers", channel.Subscribers > 0 && channel.VideoCount > 0);
        True("live playlist search", client.GetPlaylists("playlists/snippets?q=psy", 1, 20).Items.Count > 0);
        string path = GDataClient.ChannelPath(channel.Id);
        FeedPage<Playlist> playlists = client.GetPlaylists(path + "/playlists", 1, 20);
        True("live channel playlists", playlists.Items.Count > 0);
        True("live playlist", client.GetPlaylist(playlists.Items[0].Id).VideoCount > 0);
        True("live playlist videos", client.GetVideos(GDataClient.PlaylistPath(playlists.Items[0].Id), 1, 20).Items.Count > 0);
        string recent = client.GetVideos(path + "/uploads?orderby=published", 1, 20).Items[0].Id;
        foreach (string order in new[] { "viewCount", "oldest" })
            if (client.GetVideos(path + "/uploads?orderby=" + order, 1, 20).Items[0].Id == recent)
                Console.WriteLine("NOTE: the server ignores orderby=" + order + " for uploads. Update BackTube.");
        Console.WriteLine("live video: " + GDataClient.WaitForVideo(client.CreatePrepareRequest("dQw4w9WgXcQ", "hd720")));
    }

    private static string Read(string folder, string file)
    {
        return File.ReadAllText(Path.Combine(folder, file));
    }

    private static void True(string name, bool condition)
    {
        Equal(name, true, condition);
    }

    private static void Equal(string name, object expected, object actual)
    {
        if (Equals(expected, actual)) return;
        failures++;
        Console.WriteLine("FAILED " + name + ": expected <" + expected + ">, got <" + actual + ">");
    }
}
