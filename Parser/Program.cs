using Common;
using HtmlAgilityPack;
using Newtonsoft.Json;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Timers;

namespace Parser
{
    internal class Program
    {
        public static float TimeUpdate = 60;
        public static int Month = 1;
        static string Url = "https://ptpit.ru/?cat=16";
        public static List<News> News = new List<News>();

        public static string DebugFile = "debug.txt";
        static Stream StreamFile = File.Create(DebugFile);
        static TextWriterTraceListener WriterTraceListener = new TextWriterTraceListener(StreamFile);

        static System.Timers.Timer Timer;

        static async Task Main(string[] args)
        {
            Trace.Listeners.Add(WriterTraceListener);
            Trace.AutoFlush = true;

            Console.Write("Укажите частоту обновления контента:");
            string timeUpdate = Console.ReadLine();
            if (String.IsNullOrEmpty(timeUpdate) == false)
                TimeUpdate = Convert.ToInt32(timeUpdate);

            Console.Write("Укажите период контента:");
            string period = Console.ReadLine();
            if (String.IsNullOrEmpty(period) == false)
                Month = Convert.ToInt32(period);


            SyncGetContent(); //RELEASE
            Timer = new System.Timers.Timer(TimeUpdate * 1000);
            Timer.Elapsed += TimerTick;
            Timer.Start();

            StartServer(); //RELEASE

            Console.Read();
            Trace.Flush();

        }

        public static void StartServer() //RELEASE
        {
            IPEndPoint EndPoint = new IPEndPoint(
                IPAddress.Parse("127.0.0.1"), 5000);
            Socket sListner = new Socket(
                AddressFamily.InterNetwork,
                SocketType.Stream,
                ProtocolType.Tcp);
            sListner.Bind(EndPoint);
            sListner.Listen(10);
            while (true)
            {
                Socket Handler = sListner.Accept();
                byte[] buffer = new byte[10485760];
                int ByteLenght = Handler.Receive(buffer);
                string Message = Encoding.UTF8.GetString((buffer), 0, ByteLenght);
                Command command = JsonConvert.DeserializeObject<Command>(Message);

                if (command.Message == "start")
                {
                    string Response = JsonConvert.SerializeObject(News);
                    buffer = Encoding.UTF8.GetBytes(Response);
                    Handler.Send(buffer);
                }
            }
        }

        private static void TimerTick(object sender, ElapsedEventArgs e) => SyncGetContent();

        public static async void SyncGetContent()
        {
            News.Clear();

            int page = 1;
            while (true)
            {
                string pageUrl = $"{Url}&paged={page}";
                string Content = await GetContent(pageUrl);

                if (string.IsNullOrEmpty(Content)) break;

                if (!ParseContent(Content)) break;

                page++;
            }
        }

        public static async Task<string> GetContent(string pageUrl)
        {
            Trace.WriteLine(DateTime.Now.ToString("HH:mm:ss dd.MM.yyyy") + ": выполнение запроса " + pageUrl);
            try
            {
                WebRequest Request = WebRequest.Create(pageUrl);
                using (HttpWebResponse Response = (HttpWebResponse)Request.GetResponse())
                {
                    string Content = new StreamReader(Response.GetResponseStream()).ReadToEnd();
                    Trace.WriteLine(DateTime.Now.ToString("HH:mm:ss dd.MM.yyyy") + ": контент получен");
                    Trace.WriteLine(Content);

                    return Content;
                }
            }
            catch (Exception e)
            {
                Trace.WriteLine(DateTime.Now.ToString("HH:mm:ss dd.MM.yyyy") + ": ошибка получения контента " + e.Message);
                return null;
            }
        }

        public static bool ParseContent(string content)
        {
            try
            {
                Trace.WriteLine(DateTime.Now.ToString("HH:mm:ss dd.MM.yyyy") + ": парсинг полученного контента");

                var Html = new HtmlDocument();
                Html.LoadHtml(content);

                var Document = Html.DocumentNode;
                HtmlNodeCollection ContentNews = Document.SelectNodes("//div[contains(@class, 'hentry')]");

                if (ContentNews == null || ContentNews.Count == 0) return false;

                foreach (var ContentNew in ContentNews)
                {
                    string Title = ContentNew.SelectSingleNode(".//*[@class='post-title']").InnerText;
                    string Date = ContentNew.SelectSingleNode(".//*[@class='meta-date']").InnerText;
                    string Description = ContentNew.SelectSingleNode(".//*[@class='entry']").InnerText;
                    string SrcImg = ContentNew.SelectSingleNode(".//*[@class='entry']//img[not(@class='emoji')]")?.GetAttributeValue("src", "") ?? "";
                    string UrlNews = ContentNew.SelectSingleNode(".//*[@class='post-title']//a").GetAttributeValue("href", "");

                    DateTime DateNew = DateTime.Parse(Date);

                    if (DateNew.Year == DateTime.Now.Year && DateNew.Month < Month) return false;
                    if (DateNew.Month != Month) continue;

                    News.Add(new Common.News(
                        Title,
                        DateNew,
                        Description,
                        SrcImg,
                        UrlNews));
                }
                return true;
            }
            catch (Exception e)
            {
                Trace.WriteLine(DateTime.Now.ToString("HH:mm:ss dd.MM.yyyy") + ": ошибка парсинга " + e.Message);
                return false;
            }
        }
    }
}