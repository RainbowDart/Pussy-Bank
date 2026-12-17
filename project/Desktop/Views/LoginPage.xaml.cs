using System;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Desktop.Models;
using Desktop.Services;

namespace Desktop.Views
{
    public partial class LoginPage : Page
    {
        public LoginPage(string prefilledEmail = null, string notice = null, bool noticeIsError = false)
        {
            InitializeComponent();

            if (!string.IsNullOrWhiteSpace(prefilledEmail))
                EmailTextBox.Text = prefilledEmail;

            if (!string.IsNullOrWhiteSpace(notice))
                ShowNotice(notice, noticeIsError);

            Loaded += LoginPage_Loaded;
        }

        private void LoginPage_Loaded(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(EmailTextBox.Text))
                EmailTextBox.Focus();
            else
                PasswordBox.Focus();
        }

        private async void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            string email = EmailTextBox.Text.Trim();
            string password = PasswordBox.Password;

            if (string.IsNullOrWhiteSpace(email))
            {
                ShowNotice("Введите email.", true);
                EmailTextBox.Focus();
                return;
            }

            if (!Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
            {
                ShowNotice("Укажите корректный email, например name@example.com.", true);
                EmailTextBox.Focus();
                return;
            }

            if (string.IsNullOrEmpty(password))
            {
                ShowNotice("Введите пароль.", true);
                PasswordBox.Focus();
                return;
            }

            SetBusy(true);
            HideNotice();

            try
            {
                AuthResponse response = await ApiService.PostAsync<LoginDto, AuthResponse>(
                    "Auth/login",
                    new LoginDto { Email = email, Password = password });

                if (response == null || string.IsNullOrWhiteSpace(response.Token))
                {
                    ShowNotice("Сервер не вернул токен авторизации. Повторите попытку.", true);
                    return;
                }

                SessionService.SignIn(response, email);
            }
            catch (ApiException ex)
            {
                ShowNotice(ex.StatusCode == 401 ? "Неверный email или пароль." : ex.Message, true);
            }
            catch (Exception ex)
            {
                ShowNotice("Не удалось выполнить вход. " + ex.Message, true);
            }
            finally
            {
                SetBusy(false);
            }
        }

        private void RegisterLink_Click(object sender, RoutedEventArgs e)
        {
            if (NavigationService != null)
                NavigationService.Navigate(new RegisterPage());
        }

        private void SetBusy(bool busy)
        {
            LoginButton.IsEnabled = !busy;
            EmailTextBox.IsEnabled = !busy;
            PasswordBox.IsEnabled = !busy;
            RegisterLink.IsEnabled = !busy;
            LoginButton.Content = busy ? "Выполняется вход..." : "Войти";
        }

        private void HideNotice()
        {
            NoticeText.Visibility = Visibility.Collapsed;
            NoticeText.Text = string.Empty;
        }

        private void ShowNotice(string message, bool isError)
        {
            NoticeText.Text = message;
            NoticeText.Foreground = (Brush)FindResource(isError ? "DangerBrush" : "SuccessBrush");
            NoticeText.Visibility = Visibility.Visible;
        }
    }
}
