using System;
using System.Globalization;
using System.IO;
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
        Equal("ago years", "2 years ago", Format.Ago(served.AddDays(-730), served));
        Equal("ago year", "1 year ago", Format.Ago(served.AddDays(-365), served));
        Equal("ago month", "1 month ago", Format.Ago(served.AddDays(-30), served));
        Equal("ago weeks", "2 weeks ago", Format.Ago(served.AddDays(-14), served));
        Equal("ago unknown", "", Format.Ago(null, served));
        Equal("join", "a  |  b", Format.Join("a", "", null, "b"));

        Equal("server scheme", "http://media:5000", GDataClient.NormalizeServer(" media:5000/ "));
        Equal("server https", "https://media", GDataClient.NormalizeServer("https://media"));

        if (args.Length > 1 && args[1] == "live") Live();

        Console.WriteLine(failures == 0 ? "All tests passed." : failures + " test(s) FAILED.");
        return failures == 0 ? 0 : 1;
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
