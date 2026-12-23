#if DEBUG
using Microsoft.MediaCenter.UI;

namespace YouTubeMCE
{
    /// <summary>Models for src\Preview in McmlPad. Only in debug builds.</summary>
    public class PreviewModel : ModelItem
    {
        private readonly GalleryModel home;
        private readonly VideoDetails details;

        public PreviewModel()
        {
            var app = new App();
            home = GalleryModel.CreateHome(app);
            var video = new Video();
            video.Id = "dQw4w9WgXcQ";
            video.Title = "Loading";
            details = new VideoDetails(app, new VideoItem(home, video), home);
        }

        public GalleryModel Home { get { return home; } }
        public VideoDetails Details { get { return details; } }
    }
}
#endif
