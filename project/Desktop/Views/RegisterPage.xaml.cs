using System;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Desktop.Models;
using Desktop.Services;

namespace Desktop.Views
{
    public partial class RegisterPage : Page
    {
        public RegisterPage()
        {
            InitializeComponent();
            Loaded += RegisterPage_Loaded;
        }

        private void RegisterPage_Loaded(object sender, RoutedEventArgs e)
        {
            FullNameTextBox.Focus();
        }

        private async void RegisterButton_Click(object sender, RoutedEventArgs e)
        {
            string fullName = FullNameTextBox.Text.Trim();
            string email = EmailTextBox.Text.Trim();
            string password = PasswordBox.Password;

            if (string.IsNullOrWhiteSpace(fullName))
            {
                ShowNotice("Введите ФИО.", true);
                FullNameTextBox.Focus();
                return;
            }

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
                await ApiService.PostAsync<RegisterDto>(
                    "Auth/register",
                    new RegisterDto { Email = email, Password = password, FullName = fullName });

                if (NavigationService != null)
                {
                    NavigationService.Navigate(new LoginPage(
                        email,
                        "Регистрация завершена. Войдите в систему.",
                        false));
                }
            }
            catch (ApiException ex)
            {
                ShowNotice(ex.Message, true);
            }
            catch (Exception ex)
            {
                ShowNotice("Не удалось завершить регистрацию. " + ex.Message, true);
            }
            finally
            {
                SetBusy(false);
            }
        }

        private void LoginLink_Click(object sender, RoutedEventArgs e)
        {
            if (NavigationService != null)
                NavigationService.Navigate(new LoginPage());
        }

        private void SetBusy(bool busy)
        {
            RegisterButton.IsEnabled = !busy;
            FullNameTextBox.IsEnabled = !busy;
            EmailTextBox.IsEnabled = !busy;
            PasswordBox.IsEnabled = !busy;
            LoginLink.IsEnabled = !busy;
            RegisterButton.Content = busy ? "Создание учётной записи..." : "Зарегистрироваться";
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
