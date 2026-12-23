namespace YouTubeMCE
{
    /// <summary>The standard feeds offered on the home page.</summary>
    public class HomeFeed
    {
        public readonly string Title;
        public readonly string Path;

        private HomeFeed(string title, string name)
        {
            Title = title;
            Path = "standardfeeds/" + name;
        }

        public static readonly HomeFeed[] All =
        {
            new HomeFeed("featured", "recently_featured"),
            new HomeFeed("most popular", "most_popular"),
            // BackTube has no videos for the other categories (Sports, News, Tech and so on).
            new HomeFeed("music", "most_popular_Music"),
            new HomeFeed("gaming", "most_popular_Games"),
            new HomeFeed("comedy", "most_popular_Comedy"),
            new HomeFeed("entertainment", "most_popular_Entertainment"),
            new HomeFeed("film & animation", "most_popular_Film"),
            new HomeFeed("people & blogs", "most_popular_People"),
            new HomeFeed("pets & animals", "most_popular_Animals"),
            new HomeFeed("travel & events", "most_popular_Travel"),
        };
    }
}
