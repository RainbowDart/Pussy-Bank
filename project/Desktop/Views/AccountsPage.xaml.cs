using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Navigation;
using Desktop.Models;
using Desktop.Services;

namespace Desktop.Views
{
    public partial class AccountsPage : Page
    {
        private readonly SemaphoreSlim _loadLock = new SemaphoreSlim(1, 1);
        private bool _createInProgress;

        public AccountsPage()
        {
            CanDelete = SessionService.CanDelete;
            CanViewAll = SessionService.CanViewAll;
            InitializeComponent();

            CurrencyCombo.ItemsSource = new[] { "RUB", "USD", "EUR" };
            CurrencyCombo.SelectedIndex = 0;
            AccountTypeCombo.ItemsSource = new[] { "Дебетовый", "Кредитный", "Брокерский" };
            AccountTypeCombo.SelectedIndex = 0;

            Loaded += Page_Loaded;
        }

        public bool CanDelete { get; private set; }

        public bool CanViewAll { get; private set; }

        private async void Page_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadAccountsAsync(false);
        }

        private async Task<bool> LoadAccountsAsync(bool refreshed)
        {
            await _loadLock.WaitAsync();
            try
            {
                List<Account> accounts = await ApiService.GetListAsync<Account>("Accounts");

                AccountsList.ItemsSource = accounts;
                bool hasAccounts = accounts.Count > 0;
                AccountsList.Visibility = hasAccounts ? Visibility.Visible : Visibility.Collapsed;
                EmptyState.Visibility = hasAccounts ? Visibility.Collapsed : Visibility.Visible;

                AccountCountText.Text = accounts.Count.ToString(CultureInfo.CurrentCulture);
                TotalBalanceText.Text = FormatBalances(accounts);

                if (refreshed)
                    ShowStatus("Данные обновлены.", "SuccessBrush");

                return true;
            }
            catch (ApiException ex)
            {
                ShowStatus("Не удалось загрузить счета: " + ex.Message, "DangerBrush");
                return false;
            }
            catch (Exception ex)
            {
                ShowStatus("Не удалось загрузить счета: " + ex.Message, "DangerBrush");
                return false;
            }
            finally
            {
                _loadLock.Release();
            }
        }

        private static string FormatBalances(IEnumerable<Account> accounts)
        {
            SortedDictionary<string, decimal> totals = new SortedDictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
            foreach (Account account in accounts)
            {
                string currency = string.IsNullOrWhiteSpace(account.Currency) ? "RUB" : account.Currency.ToUpperInvariant();
                decimal current;
                totals.TryGetValue(currency, out current);
                totals[currency] = current + account.Balance;
            }

            if (totals.Count == 0)
                return "0,00 RUB";

            List<string> parts = new List<string>();
            foreach (KeyValuePair<string, decimal> pair in totals)
                parts.Add(pair.Value.ToString("N2", CultureInfo.CurrentCulture) + " " + pair.Key);

            return string.Join(" · ", parts.ToArray());
        }

        private async void Refresh_Click(object sender, RoutedEventArgs e)
        {
            await LoadAccountsAsync(true);
        }

        private async void CreateAccount_Click(object sender, RoutedEventArgs e)
        {
            if (_createInProgress)
                return;

            decimal balance;
            if (!InputParser.TryDecimal(BalanceTextBox.Text, out balance) || balance < 0)
            {
                ShowStatus("Введите корректный начальный баланс: ноль или больше.", "DangerBrush");
                BalanceTextBox.Focus();
                return;
            }

            string currency = CurrencyCombo.SelectedItem as string ?? "RUB";
            string type = "Debit";
            if (AccountTypeCombo.SelectedIndex == 1)
                type = "Credit";
            else if (AccountTypeCombo.SelectedIndex == 2)
                type = "Broker";

            _createInProgress = true;
            CreateAccountButton.IsEnabled = false;
            CreateAccountButton.Content = "Открытие...";

            try
            {
                await ApiService.PostAsync<CreateAccountRequest>(
                    "Accounts",
                    new CreateAccountRequest { Balance = balance, Currency = currency, Type = type });

                BalanceTextBox.Text = "0";
                bool loaded = await LoadAccountsAsync(false);
                if (loaded)
                    ShowStatus("Счёт открыт.", "SuccessBrush");
            }
            catch (ApiException ex)
            {
                ShowStatus("Не удалось открыть счёт: " + ex.Message, "DangerBrush");
            }
            catch (Exception ex)
            {
                ShowStatus("Не удалось открыть счёт: " + ex.Message, "DangerBrush");
            }
            finally
            {
                _createInProgress = false;
                CreateAccountButton.IsEnabled = true;
                CreateAccountButton.Content = "Открыть счёт";
            }
        }

        private async void DeleteAccount_Click(object sender, RoutedEventArgs e)
        {
            Button button = sender as Button;
            Account account = button != null ? button.DataContext as Account : null;
            if (button == null || account == null)
                return;

            string originalContent = button.Content as string;
            button.IsEnabled = false;
            button.Content = "Удаление...";

            try
            {
                await ApiService.DeleteAsync("Accounts/" + account.Id);
                bool loaded = await LoadAccountsAsync(false);
                if (loaded)
                    ShowStatus("Счёт " + account.AccountNumber + " удалён.", "SuccessBrush");
            }
            catch (ApiException ex)
            {
                ShowStatus("Не удалось удалить счёт: " + ex.Message, "DangerBrush");
                button.Content = originalContent;
                button.IsEnabled = true;
            }
            catch (Exception ex)
            {
                ShowStatus("Не удалось удалить счёт: " + ex.Message, "DangerBrush");
                button.Content = originalContent;
                button.IsEnabled = true;
            }
        }

        private void ShowStatus(string message, string brushKey)
        {
            StatusText.Text = message;
            StatusText.Foreground = (Brush)FindResource(brushKey);
            StatusText.Visibility = Visibility.Visible;
        }
    }
}
