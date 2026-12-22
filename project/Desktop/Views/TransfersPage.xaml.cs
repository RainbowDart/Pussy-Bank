using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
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
    public partial class TransfersPage : Page
    {
        private readonly SemaphoreSlim _loadLock = new SemaphoreSlim(1, 1);
        private bool _transferInProgress;

        public TransfersPage()
        {
            InitializeComponent();
            Loaded += Page_Loaded;
        }

        private async void Page_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadAsync(false);
        }

        private async Task<bool> LoadAsync(bool refreshed)
        {
            await _loadLock.WaitAsync();
            try
            {
                List<Account> accounts = await ApiService.GetListAsync<Account>("Accounts");

                List<Account> sourceAccounts;
                if (SessionService.CanViewAll)
                    sourceAccounts = accounts.Where(a => a.UserId == SessionService.UserId).ToList();
                else
                    sourceAccounts = accounts;

                List<Account> destinationAccounts = accounts;

                Account previousSource = SourceCombo.SelectedItem as Account;
                Account previousDestination = DestinationCombo.SelectedItem as Account;

                SourceCombo.ItemsSource = sourceAccounts;
                DestinationCombo.ItemsSource = destinationAccounts;

                Account selectedSource = previousSource != null
                    ? sourceAccounts.FirstOrDefault(a => a.Id == previousSource.Id)
                    : null;
                if (selectedSource == null)
                    selectedSource = sourceAccounts.FirstOrDefault();
                SourceCombo.SelectedItem = selectedSource;

                Account selectedDestination = previousDestination != null
                    ? destinationAccounts.FirstOrDefault(a => a.Id == previousDestination.Id)
                    : null;
                if (selectedDestination == null)
                {
                    selectedDestination = destinationAccounts.FirstOrDefault(
                        a => selectedSource == null || a.Id != selectedSource.Id);
                    if (selectedDestination == null)
                        selectedDestination = destinationAccounts.FirstOrDefault();
                }
                DestinationCombo.SelectedItem = selectedDestination;

                SourceCountText.Text = sourceAccounts.Count.ToString(CultureInfo.CurrentCulture);
                DestinationCountText.Text = destinationAccounts.Count.ToString(CultureInfo.CurrentCulture);
                UpdateAvailableText();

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

        private void SourceCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (AvailableText != null)
                UpdateAvailableText();
        }

        private void UpdateAvailableText()
        {
            Account source = SourceCombo.SelectedItem as Account;
            if (source == null)
            {
                AvailableText.Text = "Нет доступных счетов для перевода.";
                return;
            }

            AvailableText.Text = "Доступно на счёте: " +
                                 source.Balance.ToString("N2", CultureInfo.CurrentCulture) +
                                 " " + source.Currency;
        }

        private async void Refresh_Click(object sender, RoutedEventArgs e)
        {
            await LoadAsync(true);
        }

        private async void TransferButton_Click(object sender, RoutedEventArgs e)
        {
            if (_transferInProgress)
                return;

            Account source = SourceCombo.SelectedItem as Account;
            Account destination = DestinationCombo.SelectedItem as Account;

            if (source == null || destination == null)
            {
                ShowResult("Выберите счёт отправителя и счёт получателя.", false);
                return;
            }

            if (source.Id == destination.Id)
            {
                ShowResult("Нельзя перевести средства на тот же счёт.", false);
                return;
            }

            if (!string.Equals(source.Currency, destination.Currency, StringComparison.OrdinalIgnoreCase))
            {
                ShowResult("Счета отправителя и получателя должны быть в одной валюте.", false);
                return;
            }

            decimal amount;
            if (!InputParser.TryDecimal(AmountTextBox.Text, out amount) || amount <= 0)
            {
                ShowResult("Введите сумму перевода больше нуля.", false);
                AmountTextBox.Focus();
                return;
            }

            if (amount > source.Balance)
            {
                ShowResult("Недостаточно средств на счёте отправителя.", false);
                return;
            }

            _transferInProgress = true;
            TransferButton.IsEnabled = false;
            TransferButton.Content = "Выполнение...";
            ResultBanner.Visibility = Visibility.Collapsed;

            try
            {
                TransferResult result = await ApiService.PostAsync<TransferRequest, TransferResult>(
                    "Transfers",
                    new TransferRequest
                    {
                        FromAccountId = source.Id,
                        ToAccountId = destination.Id,
                        Amount = amount
                    });

                string message = result != null && !string.IsNullOrWhiteSpace(result.Message)
                    ? result.Message
                    : "Перевод выполнен успешно.";

                if (result != null)
                {
                    message += Environment.NewLine +
                               "Остаток на счёте отправителя: " +
                               result.FromBalance.ToString("N2", CultureInfo.CurrentCulture) +
                               " " + source.Currency + ".";
                }

                AmountTextBox.Text = string.Empty;
                await LoadAsync(false);
                ShowResult(message, true);
            }
            catch (ApiException ex)
            {
                ShowResult(ex.Message, false);
            }
            catch (Exception ex)
            {
                ShowResult("Не удалось выполнить перевод: " + ex.Message, false);
            }
            finally
            {
                _transferInProgress = false;
                TransferButton.IsEnabled = true;
                TransferButton.Content = "Выполнить перевод";
            }
        }

        private void ShowResult(string message, bool success)
        {
            ResultBanner.Visibility = Visibility.Visible;
            ResultText.Text = message;

            if (success)
            {
                ResultBanner.Background = (Brush)FindResource("SuccessSoftBrush");
                ResultBanner.BorderBrush = (Brush)FindResource("SuccessBrush");
                ResultText.Foreground = (Brush)FindResource("SuccessBrush");
            }
            else
            {
                ResultBanner.Background = (Brush)FindResource("DangerSoftBrush");
                ResultBanner.BorderBrush = (Brush)FindResource("DangerBorderBrush");
                ResultText.Foreground = (Brush)FindResource("DangerBrush");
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
