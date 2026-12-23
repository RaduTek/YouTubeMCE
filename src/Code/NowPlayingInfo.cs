using System;
using System.Diagnostics;
using System.Reflection;
using Microsoft.MediaCenter;

namespace YouTubeMCE
{
    /// <summary>
    /// Tells Media Center what is playing. Given only an address, it shows the name of the file
    /// as the title and has no synopsis.
    /// </summary>
    public static class NowPlayingInfo
    {
        // Media Center 6.3 redirects this to its own version, see ehexthost.exe.config.
        private const string Shell = "ehshell, Version=6.1.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35";

        /// <summary>What to pass to PlayMedia, as a MediaCollection.</summary>
        /// <param name="withDetails">Whether to include what the synopsis in the info panel shows.</param>
        public static MediaCollection Describe(string url, Video video, bool withDetails)
        {
            var collection = new MediaCollection();
            collection.AddItem(url);
            MediaCollectionItem item = collection[0];
            // The title over the video.
            item.FriendlyData["Title"] = video.Title;
            item.FriendlyData["SecondaryTitle"] = video.Author;
            if (withDetails) item.Tag = CreateDetails(url, video);
            return collection;
        }

        /// <summary>
        /// The kind of item Internet TV plays, which is the only one that brings its own synopsis.
        /// The class isn't public, hence the reflection. Media Center takes it from the Tag.
        /// Returns null if it isn't there: then only the title over the video is right.
        /// </summary>
        private static object CreateDetails(string url, Video video)
        {
            try
            {
                Type type = Assembly.Load(Shell).GetType("Microsoft.MediaCenter.Playback.BroadbandMediaItem", true);
                // The first argument is the position to start from.
                object details = Activator.CreateInstance(type, new object[] { TimeSpan.Zero, video.Title, video.Author, url });
                Set(details, "Description", video.Description);
                Set(details, "ShortDescription", video.Description);
                Set(details, "Duration", TimeSpan.FromSeconds(video.DurationSeconds));
                Set(details, "ImageUrl", video.ThumbnailUrl);
                if (video.Published != null)
                {
                    Set(details, "Year", video.Published.Value.Year);
                    Set(details, "OriginalAirDate", video.Published.Value);
                }
                return details;
            }
            catch (Exception error)
            {
                Debug.WriteLine("YouTubeMCE: no details for now playing: " + error);
                return null;
            }
        }

        private static void Set(object target, string property, object value)
        {
            target.GetType().GetProperty(property).SetValue(target, value, null);
        }
    }
}
