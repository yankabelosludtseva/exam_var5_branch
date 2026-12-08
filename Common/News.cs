namespace Common
{
    public class News
    {
        public string Title { get; set; }
        public DateTime Date { get; set; }
        public string Description { get; set; }
        public string SrcImg { get; set; }
        public string UrlNews { get; set; }

        public News(string title, DateTime date, string description, string srcImg, string urlNews)
        {
            Title = title;
            Date = date;
            Description = description;
            SrcImg = srcImg;
            UrlNews = urlNews;
        }
    }
}