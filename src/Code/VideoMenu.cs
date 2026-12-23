using Microsoft.MediaCenter.UI;

namespace YouTubeMCE
{
    /// <summary>The context menu of an item in a gallery, or of a video in a details panel.</summary>
    public class VideoMenu : ModelItem
    {
        // The size of the menu in VideoMenu.mcml, with one command for the page and for each one
        // more, what to leave between it and the item, and the margins that Media Center's own
        // menus keep.
        private const int Width = 287;
        private const int BaseHeight = 197, CommandHeight = 51;
        private const int Gap = 20;
        private const int MarginLeft = 40, MarginTop = 34, MarginRight = 68, MarginBottom = 58;

        // The sizes of VideoTile, VideoCard, ChannelCard and VideoRowFace in Controls.mcml. PlaylistCard
        // is as large as VideoCard.
        private const int TileWidth = 256, TileHeight = 144;
        private const int CardWidth = 440, CardHeight = 90;
        private const int ChannelWidth = 300;
        private const int RowWidth = 716, RowHeight = 82;

        // Puts the text of the menu in line with the title of the row.
        private const int RowIndent = 130, RowGap = 6;

        private readonly FeedItem item;
        private readonly ArrayListDataSet commands;
        private readonly ArrayListDataSet pageCommands;
        private readonly Command close;
        private readonly bool showsTile;
        private readonly bool showsCard;
        private readonly bool showsRow;
        private readonly Inset position;
        private readonly Inset itemPosition;

        /// <param name="item">What it is for.</param>
        /// <param name="gallery">The page it is on.</param>
        /// <param name="target">Where the item is on the page, or null when that isn't known.</param>
        /// <param name="isRow">Whether it is in the list of a details panel, rather than in the gallery.</param>
        public VideoMenu(FeedItem item, GalleryModel gallery, MenuTarget target, bool isRow) : base(gallery, item.Title)
        {
            this.item = item;
            commands = new ArrayListDataSet(this);
            pageCommands = new ArrayListDataSet(this);
            close = new Command(this, "close", delegate { gallery.CloseMenu(); });
            VideoItem video = Video;
            var saved = item as LibraryItem;
            if (video != null)
            {
                video.RefreshFavorite();
                AddCommand(commands, gallery, video.Preparing ? "Cancel" : "Play", video.Play);
                // "Remove from favorites" is too long for a menu of the usual width.
                AddCommand(commands, gallery, video.IsFavorite ? "Remove favorite" : "Add to favorites", video.Favorite);
            }
            else
            {
                saved.RefreshSaved();
                AddCommand(commands, gallery, "Open", saved.Open);
                AddCommand(commands, gallery, saved.Save.Description, saved.Save);
            }
            // Channels and playlists have one view only.
            bool detailed = video == null || gallery.DetailedView;
            // The view of the gallery says nothing about the list in a panel. The view
            // changes first, so that the videos of the new one take the focus from the menu.
            if (!isRow && video != null)
                pageCommands.Add(new Command(this, detailed ? "View thumbnails" : "View detailed",
                    delegate { gallery.App.Settings.ChangeView(!detailed); gallery.CloseMenu(); }));
            AddCommand(pageCommands, gallery, "YouTube Settings", gallery.GoSettings);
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
            int itemWidth = isRow ? RowWidth : item is ChannelItem ? ChannelWidth : detailed ? CardWidth : TileWidth;
            int itemHeight = isRow ? RowHeight : detailed ? CardHeight : TileHeight;
            itemPosition = new Inset((target.Left + target.Right - itemWidth) / 2,
                (target.Top + target.Bottom - itemHeight) / 2, 0, 0);
        }

        private void AddCommand(ArrayListDataSet list, GalleryModel gallery, string text, Command command)
        {
            // Closed first, so that the focus is back on the page when the command changes it.
            list.Add(new Command(this, text, delegate { gallery.CloseMenu(); command.Invoke(); }));
        }

        public FeedItem Item { get { return item; } }

        /// <summary>The item as one kind, or null. The markup shows each in its own way.</summary>
        public VideoItem Video { get { return item as VideoItem; } }
        public ChannelItem Channel { get { return ShowsItem ? item as ChannelItem : null; } }
        public PlaylistItem Playlist { get { return ShowsItem ? item as PlaylistItem : null; } }

        /// <summary>What can be done with the item.</summary>
        public ArrayListDataSet Commands { get { return commands; } }

        /// <summary>
        /// What applies to the whole page or program instead, in a darker part of its own at the
        /// bottom, as in Media Center's own menus. Never empty.
        /// </summary>
        public ArrayListDataSet PageCommands { get { return pageCommands; } }
        public Command Close { get { return close; } }

        private int Height { get { return BaseHeight + (pageCommands.Count - 1) * CommandHeight; } }
        public Size Size { get { return new Size(Width, Height); } }

        /// <summary>The distance from the left and top of the page.</summary>
        public Inset Position { get { return position; } }

        /// <summary>Whether the item is shown next to the menu, in front of the page.</summary>
        public bool ShowsItem { get { return showsTile || showsCard || showsRow; } }
        public bool ShowsTile { get { return showsTile; } }
        public bool ShowsCard { get { return showsCard; } }
        public bool ShowsRow { get { return showsRow; } }

        /// <summary>The distance of the item from the left and top of the page.</summary>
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

        /// <summary>Next to the item, on the side where there is room, or else over its right end.</summary>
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
