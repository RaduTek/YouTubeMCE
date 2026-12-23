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
        private readonly Timer insetTimer;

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
        }

        public GalleryModel Home { get { return home; } }
        public GalleryModel Library { get { return library; } }
        public GalleryModel WithDetails { get { return withDetails; } }
        public GalleryModel WithInset { get { return withInset; } }
    }
}
#endif
