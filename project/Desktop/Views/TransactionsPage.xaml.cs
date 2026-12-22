using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Navigation;
using Desktop.Converters;
using Desktop.Models;
using Desktop.Services;

namespace Desktop.Views
{
    public partial class TransactionsPage : Page
    {
        private readonly SemaphoreSlim _loadLock = new SemaphoreSlim(1, 1);

        public TransactionsPage()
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
                List<Transaction> transactions = await ApiService.GetListAsync<Transaction>("Transactions");
                transactions.Sort((left, right) => right.Date.CompareTo(left.Date));

                TransactionsGrid.ItemsSource = transactions;

                bool hasTransactions = transactions.Count > 0;
                TransactionsGrid.Visibility = hasTransactions ? Visibility.Visible : Visibility.Collapsed;
                EmptyState.Visibility = hasTransactions ? Visibility.Collapsed : Visibility.Visible;

                OperationCountText.Text = transactions.Count.ToString(CultureInfo.CurrentCulture);
                LastOperationText.Text = hasTransactions
                    ? DisplayFormat.Date(transactions[0].Date)
                    : "—";

                if (refreshed)
                    ShowStatus("Данные обновлены.", "SuccessBrush");

                return true;
            }
            catch (ApiException ex)
            {
                ShowStatus("Не удалось загрузить историю операций: " + ex.Message, "DangerBrush");
                return false;
            }
            catch (Exception ex)
            {
                ShowStatus("Не удалось загрузить историю операций: " + ex.Message, "DangerBrush");
                return false;
            }
            finally
            {
                _loadLock.Release();
            }
        }

        private async void Refresh_Click(object sender, RoutedEventArgs e)
        {
            await LoadAsync(true);
        }

        private void ShowStatus(string message, string brushKey)
        {
            StatusText.Text = message;
            StatusText.Foreground = (Brush)FindResource(brushKey);
            StatusText.Visibility = Visibility.Visible;
        }
    }
}
