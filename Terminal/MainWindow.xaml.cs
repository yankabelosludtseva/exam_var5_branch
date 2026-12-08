using Common;
using System.Windows;

namespace Terminal
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        public List<News> News = new List<News>();
        public MainWindow()
        {
            InitializeComponent();

            LoadNews();
        }

        public void LoadNews()
        {
            ParentNews.Items.Clear();
            foreach (var New in News) ParentNews.Items.Add(New);
        }

    }
}