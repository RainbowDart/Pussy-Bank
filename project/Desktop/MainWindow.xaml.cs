using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using Desktop.Services;
using Desktop.Views;

namespace Desktop
{
    public partial class MainWindow : Window
    {
        private bool _suppressNavigation;

        public MainWindow()
        {
            InitializeComponent();

            SessionService.SessionChanged += OnSessionChanged;
            Loaded += MainWindow_Loaded;
        }

        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            if (SessionService.IsAuthenticated)
                ShowShell();
            else
                ShowAuth(null, false);
        }

        private void OnSessionChanged(object sender, SessionChangedEventArgs e)
        {
            if (!Dispatcher.CheckAccess())
            {
                Dispatcher.Invoke(new Action(() => OnSessionChanged(sender, e)));
                return;
            }

            if (e.IsAuthenticated)
                ShowShell();
            else
                ShowAuth(e.Message, e.IsError);
        }

        private void ShowAuth(string message, bool isError)
        {
            ShellHost.Visibility = Visibility.Collapsed;
            AuthFrame.Visibility = Visibility.Visible;

            _suppressNavigation = true;
            NavList.ItemsSource = null;
            NavList.SelectedIndex = -1;
            _suppressNavigation = false;

            PageTitleText.Text = string.Empty;
            PageSubtitleText.Text = string.Empty;
            HeaderRoleText.Text = string.Empty;
            SidebarUserName.Text = string.Empty;
            SidebarUserEmail.Text = string.Empty;
            SidebarRoleText.Text = string.Empty;

            Title = "P-Bank — Вход";

            AuthFrame.Navigate(new LoginPage(null, message, isError));
        }

        private void ShowShell()
        {
            AuthFrame.Visibility = Visibility.Collapsed;
            ShellHost.Visibility = Visibility.Visible;

            Models.User user = SessionService.CurrentUser;
            string role = SessionService.Role ?? "User";

            SidebarUserName.Text = user != null && !string.IsNullOrWhiteSpace(user.FullName)
                ? user.FullName
                : "Пользователь";
            SidebarUserEmail.Text = user != null ? user.Email : string.Empty;
            SidebarRoleText.Text = role.ToUpperInvariant();
            HeaderRoleText.Text = role.ToUpperInvariant();

            List<NavEntry> entries = BuildNavigation();

            _suppressNavigation = true;
            NavList.ItemsSource = entries;
            NavList.SelectedIndex = -1;
            _suppressNavigation = false;

            if (entries.Count > 0)
                NavList.SelectedIndex = 0;
        }

        private List<NavEntry> BuildNavigation()

        {
            List<NavEntry> entries = new List<NavEntry>
            {
                new NavEntry("01", "Счета", "Остатки, реквизиты и открытие нового счёта", () => new AccountsPage()),
                new NavEntry("02", "Карты", "Выпуск, блокировка и обслуживание карт", () => new CardsPage()),
                new NavEntry("03", "Переводы", "Переводы между счетами в одной валюте", () => new TransfersPage()),
                new NavEntry("05", "История операций", "Движение средств по счетам", () => new TransactionsPage()),
                new NavEntry("06", "Кэшбек", "Категории и начисленный кэшбек", () => new CashbacksPage())
            };
            if (SessionService.IsAdmin)
            {
                entries.Add(new NavEntry("09", "Админ-панель", "Пользователи и управление ролями", () => new AdminPage()));
            }

            return entries;
        }


        private void NavList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_suppressNavigation)
                return;

            NavEntry entry = NavList.SelectedItem as NavEntry;
            if (entry == null)
                return;

            PageTitleText.Text = entry.Title;
            PageSubtitleText.Text = entry.Subtitle;
            Title = "P-Bank — " + entry.Title;

            ContentFrame.Navigate(entry.CreatePage());
        }

        private void Logout_Click(object sender, RoutedEventArgs e)
        {
            SessionService.SignOut("Вы вышли из системы.", false);
        }

        private void Minimize_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

        private void MaximizeRestore_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState == WindowState.Maximized
                ? WindowState.Normal
                : WindowState.Maximized;
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void MainWindow_StateChanged(object sender, EventArgs e)
        {
            if (MaximizeButton != null)
                MaximizeButton.Content = WindowState == WindowState.Maximized ? "❐" : "□";
        }

        public sealed class NavEntry
        {
            public NavEntry(string index, string title, string subtitle, Func<Page> createPage)
            {
                Index = index;
                Title = title;
                Subtitle = subtitle;
                CreatePage = createPage;
            }

            public string Index { get; private set; }

            public string Title { get; private set; }

            public string Subtitle { get; private set; }

            public Func<Page> CreatePage { get; private set; }
        }
    }
}
