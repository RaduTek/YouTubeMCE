using Microsoft.MediaCenter.UI;

namespace YouTubeMCE
{
    /// <summary>The context menu of a video in a gallery or in the list of related videos.</summary>
    public class VideoMenu : ModelItem
    {
        // The size of the menu in VideoMenu.mcml, and what to leave between it and the video.
        private const int Width = 307;
        private const int Height = 122;
        private const int Gap = 14;
        private const int ScreenMargin = 24;

        private readonly ArrayListDataSet commands;
        private readonly Command close;
        private readonly Inset position;

        /// <param name="item">The video.</param>
        /// <param name="gallery">The page it is on.</param>
        /// <param name="target">Where the video is on the page, or null when that isn't known.</param>
        public VideoMenu(VideoItem item, GalleryModel gallery, MenuTarget target) : base(gallery, item.Title)
        {
            commands = new ArrayListDataSet(this);
            close = new Command(this, "close", delegate { gallery.CloseMenu(); });
            item.RefreshFavorite();
            // Closed first, so that the focus is back on the page when the command changes it.
            commands.Add(new Command(this, item.Preparing ? "Cancel" : "Play",
                delegate { gallery.CloseMenu(); item.Play.Invoke(); }));
            commands.Add(new Command(this, item.Favorite.Description,
                delegate { gallery.CloseMenu(); item.Favorite.Invoke(); }));
            position = target == null ? new Inset(ScreenMargin, ScreenMargin, 0, 0) : Place(target);
        }

        public ArrayListDataSet Commands { get { return commands; } }
        public Command Close { get { return close; } }

        /// <summary>The distance from the left and top of the page.</summary>
        public Inset Position { get { return position; } }

        /// <summary>Next to the video, on the side where there is room, or else over its right end.</summary>
        private static Inset Place(MenuTarget target)
        {
            int left = target.Right + Gap;
            if (left + Width + ScreenMargin > target.PageWidth) left = target.Left - Gap - Width;
            if (left < ScreenMargin) left = target.PageWidth - ScreenMargin - Width;
            int top = (target.Top + target.Bottom - Height) / 2;
            if (top + Height + ScreenMargin > target.PageHeight) top = target.PageHeight - ScreenMargin - Height;
            return new Inset(left, top < ScreenMargin ? ScreenMargin : top, 0, 0);
        }
    }

    /// <summary>Where on the page a menu belongs.</summary>
    public class MenuTarget
    {
        public int Left, Top, Right, Bottom;
        public int PageWidth, PageHeight;
    }
}
