#if DEBUG
using Microsoft.MediaCenter.UI;

namespace YouTubeMCE
{
    /// <summary>Models for src\Preview in McmlPad. Only in debug builds.</summary>
    public class PreviewModel : ModelItem
    {
        private readonly GalleryModel home;
        private readonly GalleryModel library;
        private readonly GalleryModel withDetails;
        private readonly GalleryModel withInset;
        private readonly GalleryModel withMenu;
        private readonly GalleryModel withRowMenu;
        private readonly GalleryModel detailed;
        private readonly GalleryModel detailedWithMenu;
        private readonly GalleryModel channel;
        private readonly GalleryModel channelPlaylists;
        private readonly GalleryModel withChannelDetails;
        private readonly GalleryModel withPlaylist;
        private readonly GalleryModel foundChannels;
        private readonly Timer insetTimer;
        private readonly Timer menuTimer;
        private static int menuCount;

        public PreviewModel()
        {
            var app = new App();
            app.Settings.ShowView(false);
            home = GalleryModel.CreateHome(app);
            library = GalleryModel.CreateLibrary(app, GalleryModel.HistoryList);
            var video = new Video();
            video.Id = "dQw4w9WgXcQ";
            video.Title = "Loading";
            withDetails = GalleryModel.CreateHome(app);
            withDetails.ShowDetails(new VideoItem(withDetails, video));
            var channelData = new Channel();
            channelData.Id = "UCuAXFkgsw1L7xaCfnd5JJOw";
            channelData.Title = "Rick Astley";
            channel = GalleryModel.CreateChannel(app, channelData);
            channelPlaylists = GalleryModel.CreateChannel(app, channelData);
            channelPlaylists.Feeds.ChosenIndex = 0;
            withChannelDetails = GalleryModel.CreateChannel(app, channelData);
            withChannelDetails.ShowChannelDetails.Invoke();
            var playlist = new Playlist();
            playlist.Id = "PLu8-5UhSJGkLn5VkwSPVJ1iDyup6vitHR";
            playlist.Title = "Loading";
            withPlaylist = GalleryModel.CreateHome(app);
            withPlaylist.ShowPlaylist(new PlaylistItem(withPlaylist, playlist));
            // The search page itself can't be shown, but what it finds can.
            foundChannels = GalleryModel.CreateSearch(app);
            foundChannels.SearchText.Value = "music";
            foundChannels.SearchText.Submit();
            foundChannels.Feeds.ChosenIndex = 4;
            // A moment later, so that the change is visible.
            withInset = GalleryModel.CreateHome(app);
            insetTimer = new Timer(this);
            insetTimer.Interval = 4000;
            insetTimer.AutoRepeat = false;
            insetTimer.Tick += delegate { withInset.InsetFocused = true; };
            insetTimer.Start();
            // McmlPad doesn't pass on what opens a menu, so this one opens and closes by itself.
            withMenu = GalleryModel.CreateHome(app);
            withRowMenu = GalleryModel.CreateHome(app);
            withRowMenu.ShowDetails(new VideoItem(withRowMenu, video));
            withRowMenu.VideoDetails.Tabs.ChosenIndex = 2;
            // The view is the same on all pages, so this takes an app of its own.
            var detailedApp = new App();
            detailedApp.Settings.ShowView(true);
            detailed = GalleryModel.CreateHome(detailedApp);
            detailedWithMenu = GalleryModel.CreateHome(detailedApp);
            foreach (GalleryModel model in new[] { withMenu, detailed, detailedWithMenu }) model.Feeds.ChosenIndex = 1;
            menuTimer = new Timer(this);
            menuTimer.Interval = 2000;
            menuTimer.Tick += delegate
            {
                ToggleMenu(withMenu, withMenu.Current, 1);
                ToggleMenu(detailedWithMenu, detailedWithMenu.Current, 6);
                ToggleMenu(foundChannels, foundChannels.Current, 6);
                ToggleMenu(channelPlaylists, channelPlaylists.Current, 6);
                ToggleMenu(withRowMenu, withRowMenu.VideoDetails.Related, 5);
            };
            menuTimer.Start();
        }

        /// <summary>Opens the menu of one of the first videos, or closes it.</summary>
        private static void ToggleMenu(GalleryModel gallery, VideoFeed feed, int count)
        {
            if (gallery.Menu != null) gallery.CloseMenu();
            else if (feed.HasItems) MenuKeys.OpenForPreview((FeedItem)feed.Items[menuCount++ / 2 % count]);
        }

        public GalleryModel Home { get { return home; } }
        public GalleryModel Library { get { return library; } }
        public GalleryModel WithDetails { get { return withDetails; } }
        public GalleryModel Channel { get { return channel; } }
        public GalleryModel ChannelPlaylists { get { return channelPlaylists; } }
        public GalleryModel WithChannelDetails { get { return withChannelDetails; } }
        public GalleryModel WithPlaylist { get { return withPlaylist; } }
        public GalleryModel FoundChannels { get { return foundChannels; } }
        public GalleryModel WithInset { get { return withInset; } }
        public GalleryModel WithMenu { get { return withMenu; } }
        public GalleryModel WithRowMenu { get { return withRowMenu; } }
        public GalleryModel Detailed { get { return detailed; } }
        public GalleryModel DetailedWithMenu { get { return detailedWithMenu; } }
    }
}
#endif
