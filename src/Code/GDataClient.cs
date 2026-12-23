using System;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;

namespace YouTubeMCE
{
    /// <summary>
    /// Talks to a BackTube server. Every method blocks, so call them on a worker thread.
    /// </summary>
    public class GDataClient
    {
        private const int FeedTimeoutMs = 60 * 1000;
        // BackTube downloads the whole video before it answers /get_video.
        private const int PrepareTimeoutMs = 15 * 60 * 1000;

        private readonly string server;

        static GDataClient()
        {
            // TLS 1.2 has no name in .NET 3.5, and Windows 7 refuses it without its updates.
            // Only https servers need it, so carry on without.
            try { ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072; }
            catch (NotSupportedException) { }
            ServicePointManager.DefaultConnectionLimit = Math.Max(8, ServicePointManager.DefaultConnectionLimit);
        }

        public GDataClient(string server)
        {
            this.server = NormalizeServer(server);
        }

        /// <summary>Adds a missing http:// and drops trailing slashes.</summary>
        public static string NormalizeServer(string address)
        {
            address = (address ?? "").Trim().TrimEnd('/');
            if (address.Length > 0 && address.IndexOf("://", StringComparison.Ordinal) < 0) address = "http://" + address;
            return address;
        }

        /// <param name="path">Feed path with any filters, such as "standardfeeds/most_popular".</param>
        public FeedPage<Video> GetVideos(string path, int startIndex, int maxResults)
        {
            DateTime served;
            string xml = Get(PageUrl(path, startIndex, maxResults), out served);
            return GDataParser.ParseVideoFeed(xml, served);
        }

        public Video GetVideo(string id)
        {
            DateTime served;
            string xml = Get(server + "/feeds/api/videos/" + Uri.EscapeDataString(id), out served);
            return GDataParser.ParseVideoEntry(xml, served);
        }

        /// <param name="path">Feed path, such as "channels?q=music".</param>
        public FeedPage<Channel> GetChannels(string path, int startIndex, int maxResults)
        {
            return GDataParser.ParseChannelFeed(Get(PageUrl(path, startIndex, maxResults)));
        }

        /// <param name="path">Feed path, such as "playlists/snippets?q=music".</param>
        public FeedPage<Playlist> GetPlaylists(string path, int startIndex, int maxResults)
        {
            return GDataParser.ParsePlaylistFeed(Get(PageUrl(path, startIndex, maxResults)));
        }

        /// <summary>The profile of a channel.</summary>
        public Channel GetChannel(string id)
        {
            return GDataParser.ParseChannelEntry(Get(server + "/feeds/api/" + ChannelPath(id)));
        }

        /// <summary>What is known about a playlist, without its videos.</summary>
        public Playlist GetPlaylist(string id)
        {
            return GDataParser.ParsePlaylistInfo(Get(PageUrl(PlaylistPath(id), 1, 1)));
        }

        /// <summary>The path of a channel's profile. Its "/uploads" and "/playlists" are feeds.</summary>
        public static string ChannelPath(string id) { return "users/" + Uri.EscapeDataString(id); }

        /// <summary>The path of the feed with a playlist's videos.</summary>
        public static string PlaylistPath(string id) { return "playlists/" + Uri.EscapeDataString(id); }

        public FeedPage<Comment> GetComments(string id, int startIndex, int maxResults)
        {
            DateTime served;
            string xml = Get(PageUrl("videos/" + Uri.EscapeDataString(id) + "/comments", startIndex, maxResults), out served);
            return GDataParser.ParseCommentFeed(xml, served);
        }

        /// <summary>
        /// Creates the request that makes BackTube download a video. Abort() cancels the wait.
        /// </summary>
        public HttpWebRequest CreatePrepareRequest(string id, string quality)
        {
            HttpWebRequest request = CreateRequest(server + "/get_video?v=" + Uri.EscapeDataString(id) +
                                                   "&q=" + quality + "&fallback=1");
            request.Timeout = PrepareTimeoutMs;
            // The answer is a redirect to the finished .mp4: that address is what we want.
            request.AllowAutoRedirect = false;
            return request;
        }

        /// <summary>Waits for the download and returns the address of the finished .mp4 file.</summary>
        public static string WaitForVideo(HttpWebRequest request)
        {
            using (var response = (HttpWebResponse)request.GetResponse())
            {
                string location = response.Headers[HttpResponseHeader.Location];
                if (string.IsNullOrEmpty(location)) throw new InvalidDataException("The server did not return a video.");
                return new Uri(request.RequestUri, location).AbsoluteUri;
            }
        }

        private string PageUrl(string path, int startIndex, int maxResults)
        {
            return server + "/feeds/api/" + path + (path.IndexOf('?') < 0 ? "?" : "&") +
                   "start-index=" + startIndex.ToString(CultureInfo.InvariantCulture) +
                   "&max-results=" + maxResults.ToString(CultureInfo.InvariantCulture);
        }

        private static HttpWebRequest CreateRequest(string url)
        {
            var request = (HttpWebRequest)WebRequest.Create(url);
            request.UserAgent = "YouTubeMCE/1.0";
            return request;
        }

        private static string Get(string url)
        {
            DateTime served;
            return Get(url, out served);
        }

        private static string Get(string url, out DateTime served)
        {
            HttpWebRequest request = CreateRequest(url);
            request.Timeout = FeedTimeoutMs;
            request.ReadWriteTimeout = FeedTimeoutMs;
            request.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
            using (var response = (HttpWebResponse)request.GetResponse())
            using (var reader = new StreamReader(response.GetResponseStream(), Encoding.UTF8))
            {
                DateTime date;
                served = DateTime.TryParse(response.Headers[HttpResponseHeader.Date], CultureInfo.InvariantCulture,
                    DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out date) ? date : DateTime.UtcNow;
                return reader.ReadToEnd();
            }
        }

        /// <summary>A short explanation of a failed request, for display on a TV.</summary>
        public static string Describe(Exception error)
        {
            var web = error as WebException;
            if (web != null)
            {
                var response = web.Response as HttpWebResponse;
                if (response != null)
                    return "The server answered with an error (" + (int)response.StatusCode + ").";
                if (web.Status == WebExceptionStatus.Timeout) return "The server took too long to answer.";
                return "Can't reach the BackTube server. Check its address in settings.";
            }
            if (error is UriFormatException || error is NotSupportedException || error is InvalidCastException)
                return "The server address isn't valid. Check it in settings.";
            return "The server sent something unexpected.";
        }
    }
}
