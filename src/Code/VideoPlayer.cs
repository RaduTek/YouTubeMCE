using System;
using System.Net;

namespace YouTubeMCE
{
    /// <summary>
    /// Has the server prepare a video, then plays it. One at a time: starting another video
    /// cancels the one before.
    /// </summary>
    public class VideoPlayer
    {
        private readonly App app;
        private VideoItem item;
        private HttpWebRequest preparing;

        public VideoPlayer(App app)
        {
            this.app = app;
        }

        /// <summary>Whether the server is preparing a video.</summary>
        public bool IsPreparing { get { return preparing != null; } }

        /// <summary>Plays the video, or cancels if it is already being prepared.</summary>
        public void Toggle(VideoItem video)
        {
            bool cancelOnly = item == video;
            Cancel();
            if (cancelOnly) return;

            HttpWebRequest request;
            try
            {
                request = app.CreateClient().CreatePrepareRequest(video.Id, app.Settings.Quality);
            }
            catch (Exception error)
            {
                video.SetPlayState(false, GDataClient.Describe(error));
                return;
            }

            item = video;
            preparing = request;
            video.SetPlayState(true, "");
            Worker.Run(
                delegate { return GDataClient.WaitForVideo(request); },
                delegate(string url)
                {
                    if (preparing != request) return;
                    Finish("");
                    if (app.Play(url, video.Video)) app.AddToHistory(video.Video);
                    else video.SetPlayState(false, "Media Center couldn't play this video.");
                },
                delegate(Exception error)
                {
                    if (preparing == request) Finish(GDataClient.Describe(error));
                });
        }

        /// <summary>Stops preparing, so that no video starts after the user has walked away from it.</summary>
        public void Cancel()
        {
            if (preparing == null) return;
            HttpWebRequest request = preparing;
            Finish("");
            request.Abort();
        }

        /// <summary>Like Cancel, unless it is this video that is being prepared.</summary>
        public void CancelOthers(VideoItem video)
        {
            if (item != video) Cancel();
        }

        private void Finish(string error)
        {
            VideoItem finished = item;
            item = null;
            preparing = null;
            finished.SetPlayState(false, error);
        }
    }
}
