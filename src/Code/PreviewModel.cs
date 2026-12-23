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
        private readonly Timer insetTimer;
        private readonly Timer menuTimer;
        private static int menuCount;

        public PreviewModel()
        {
            var app = new App();
            home = GalleryModel.CreateHome(app);
            library = GalleryModel.CreateLibrary(app, true);
            var video = new Video();
            video.Id = "dQw4w9WgXcQ";
            video.Title = "Loading";
            withDetails = GalleryModel.CreateHome(app);
            withDetails.ShowDetails(new VideoItem(withDetails, video));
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
            withRowMenu.Details.Tabs.ChosenIndex = 2;
            menuTimer = new Timer(this);
            menuTimer.Interval = 2000;
            menuTimer.Tick += delegate
            {
                ToggleMenu(withMenu, withMenu.Current, 1);
                ToggleMenu(withRowMenu, withRowMenu.Details.Related, 5);
            };
            menuTimer.Start();
        }

        /// <summary>Opens the menu of one of the first videos, or closes it.</summary>
        private static void ToggleMenu(GalleryModel gallery, VideoFeed feed, int count)
        {
            if (gallery.Menu != null) gallery.CloseMenu();
            else if (feed.HasItems) MenuKeys.OpenForPreview((VideoItem)feed.Items[menuCount++ / 2 % count]);
        }

        public GalleryModel Home { get { return home; } }
        public GalleryModel Library { get { return library; } }
        public GalleryModel WithDetails { get { return withDetails; } }
        public GalleryModel WithInset { get { return withInset; } }
        public GalleryModel WithMenu { get { return withMenu; } }
        public GalleryModel WithRowMenu { get { return withRowMenu; } }
    }
}
#endif
