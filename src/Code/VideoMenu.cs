using Microsoft.MediaCenter.UI;

namespace YouTubeMCE
{
    /// <summary>The context menu of a video in a gallery or in the list of related videos.</summary>
    public class VideoMenu : ModelItem
    {
        // The size of the menu in VideoMenu.mcml, without and with the part for the page, what to
        // leave between it and the video, and the margins that Media Center's own menus keep.
        private const int Width = 287;
        private const int ShortHeight = 129, TallHeight = 197;
        private const int Gap = 20;
        private const int MarginLeft = 40, MarginTop = 34, MarginRight = 68, MarginBottom = 58;

        // The sizes of VideoTile, VideoCard and VideoRowFace in Controls.mcml.
        private const int TileWidth = 256, TileHeight = 144;
        private const int CardWidth = 440, CardHeight = 90;
        private const int RowWidth = 716, RowHeight = 82;

        // Puts the text of the menu in line with the title of the row.
        private const int RowIndent = 130, RowGap = 6;

        private readonly VideoItem item;
        private readonly ArrayListDataSet commands;
        private readonly ArrayListDataSet pageCommands;
        private readonly Command close;
        private readonly bool showsTile;
        private readonly bool showsCard;
        private readonly bool showsRow;
        private readonly Inset position;
        private readonly Inset itemPosition;

        /// <param name="item">The video.</param>
        /// <param name="gallery">The page it is on.</param>
        /// <param name="target">Where the video is on the page, or null when that isn't known.</param>
        /// <param name="isRow">Whether it is in the list of related videos, rather than in the gallery.</param>
        public VideoMenu(VideoItem item, GalleryModel gallery, MenuTarget target, bool isRow) : base(gallery, item.Title)
        {
            this.item = item;
            commands = new ArrayListDataSet(this);
            pageCommands = new ArrayListDataSet(this);
            close = new Command(this, "close", delegate { gallery.CloseMenu(); });
            item.RefreshFavorite();
            // Closed first, so that the focus is back on the page when the command changes it.
            commands.Add(new Command(this, item.Preparing ? "Cancel" : "Play",
                delegate { gallery.CloseMenu(); item.Play.Invoke(); }));
            // "Remove from favorites" is too long for a menu of the usual width.
            commands.Add(new Command(this, item.IsFavorite ? "Remove favorite" : "Add to favorites",
                delegate { gallery.CloseMenu(); item.Favorite.Invoke(); }));
            bool detailed = gallery.DetailedView;
            // The view of the gallery says nothing about the list of related videos. The view
            // changes first, so that the videos of the new one take the focus from the menu.
            if (!isRow)
                pageCommands.Add(new Command(this, detailed ? "View thumbnails" : "View detailed",
                    delegate { gallery.App.Settings.ChangeView(!detailed); gallery.CloseMenu(); }));
            if (target == null)
            {
                position = new Inset(MarginLeft, MarginTop, 0, 0);
                itemPosition = new Inset(0, 0, 0, 0);
                return;
            }
            showsTile = !isRow && !detailed;
            showsCard = !isRow && detailed;
            showsRow = isRow;
            if (showsTile) CenterTile(target);
            position = isRow ? PlaceAtRow(target) : Place(target);
            // From the middle, because a thumbnail with the focus is enlarged.
            int itemWidth = isRow ? RowWidth : detailed ? CardWidth : TileWidth;
            int itemHeight = isRow ? RowHeight : detailed ? CardHeight : TileHeight;
            itemPosition = new Inset((target.Left + target.Right - itemWidth) / 2,
                (target.Top + target.Bottom - itemHeight) / 2, 0, 0);
        }

        public VideoItem Item { get { return item; } }
        /// <summary>What can be done with the video.</summary>
        public ArrayListDataSet Commands { get { return commands; } }

        /// <summary>
        /// What applies to the whole page instead, in a darker part of its own at the bottom, as in
        /// Media Center's own menus. Can be empty.
        /// </summary>
        public ArrayListDataSet PageCommands { get { return pageCommands; } }
        public bool HasPageCommands { get { return pageCommands.Count > 0; } }
        public Command Close { get { return close; } }

        private int Height { get { return HasPageCommands ? TallHeight : ShortHeight; } }
        public Size Size { get { return new Size(Width, Height); } }

        /// <summary>The distance from the left and top of the page.</summary>
        public Inset Position { get { return position; } }

        /// <summary>Whether the video is shown next to the menu, in front of the page.</summary>
        public bool ShowsItem { get { return showsTile || showsCard || showsRow; } }
        public bool ShowsTile { get { return showsTile; } }
        public bool ShowsCard { get { return showsCard; } }
        public bool ShowsRow { get { return showsRow; } }

        /// <summary>The distance of the video from the left and top of the page.</summary>
        public Inset ItemPosition { get { return itemPosition; } }

        /// <summary>
        /// A thumbnail with the focus is enlarged from its middle. Media Center gives the size it
        /// has then, but the position it has without that.
        /// </summary>
        private static void CenterTile(MenuTarget target)
        {
            int x = (target.Right - target.Left - TileWidth) / 2;
            int y = (target.Bottom - target.Top - TileHeight) / 2;
            target.Left -= x;
            target.Right -= x;
            target.Top -= y;
            target.Bottom -= y;
        }

        /// <summary>Next to the video, on the side where there is room, or else over its right end.</summary>
        private Inset Place(MenuTarget target)
        {
            int last = target.PageWidth - MarginRight - Width;
            int left = target.Right + Gap;
            if (left > last)
            {
                left = target.Left - Gap - Width;
                if (left < MarginLeft) left = MarginLeft;
                if (left + Width > target.Left) left = last;
            }
            int top = (target.Top + target.Bottom - Height) / 2;
            if (top + Height + MarginBottom > target.PageHeight) top = target.PageHeight - MarginBottom - Height;
            return new Inset(left, top < MarginTop ? MarginTop : top, 0, 0);
        }

        /// <summary>Below the title of a row, or above it when there is no room.</summary>
        private Inset PlaceAtRow(MenuTarget target)
        {
            int top = target.Bottom + RowGap;
            if (top + Height + MarginBottom > target.PageHeight) top = target.Top - RowGap - Height;
            return new Inset(target.Left + RowIndent, top, 0, 0);
        }
    }

    /// <summary>Where on the page a menu belongs.</summary>
    public class MenuTarget
    {
        public int Left, Top, Right, Bottom;
        public int PageWidth, PageHeight;
    }
}
