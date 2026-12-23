#if DEBUG
using Microsoft.MediaCenter.UI;

namespace YouTubeMCE
{
    /// <summary>Models for src\Preview in McmlPad. Only in debug builds.</summary>
    public class PreviewModel : ModelItem
    {
        private readonly GalleryModel home;
        private readonly GalleryModel withDetails;

        public PreviewModel()
        {
            var app = new App();
            home = GalleryModel.CreateHome(app);
            var video = new Video();
            video.Id = "dQw4w9WgXcQ";
            video.Title = "Loading";
            withDetails = GalleryModel.CreateHome(app);
            withDetails.ShowDetails(new VideoItem(withDetails, video));
        }

        public GalleryModel Home { get { return home; } }
        public GalleryModel WithDetails { get { return withDetails; } }
    }
}
#endif
