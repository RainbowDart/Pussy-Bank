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
    public partial class CardsPage : Page
    {
        private readonly SemaphoreSlim _loadLock = new SemaphoreSlim(1, 1);
        private bool _actionInProgress;

        public CardsPage()
        {
            CanDelete = SessionService.CanDelete;
            CanViewAll = SessionService.CanViewAll;
            InitializeComponent();
            Loaded += Page_Loaded;
        }

        public bool CanDelete { get; private set; }

        public bool CanViewAll { get; private set; }

        private async void Page_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadAsync(false);
        }

        private async Task<bool> LoadAsync(bool refreshed)
        {
            await _loadLock.WaitAsync();
            try
            {
                Task<List<Card>> cardsTask = ApiService.GetListAsync<Card>("Cards");
                Task<List<Account>> accountsTask = ApiService.GetListAsync<Account>("Accounts");
                await Task.WhenAll(cardsTask, accountsTask);

                List<Card> cards = cardsTask.Result ?? new List<Card>();
                List<Account> accounts = accountsTask.Result ?? new List<Account>();

                CardsList.ItemsSource = cards;
                bool hasCards = cards.Count > 0;
                CardsList.Visibility = hasCards ? Visibility.Visible : Visibility.Collapsed;
                EmptyState.Visibility = hasCards ? Visibility.Collapsed : Visibility.Visible;

                CardCountText.Text = cards.Count.ToString(CultureInfo.CurrentCulture);
                ActiveCardCountText.Text = cards.Count(c => string.Equals(c.Status, "Active", StringComparison.OrdinalIgnoreCase))
                    .ToString(CultureInfo.CurrentCulture);

                List<Account> eligibleAccounts = GetEligibleAccounts(accounts);
                Account previous = AccountCombo.SelectedItem as Account;
                int? previousId = previous != null ? (int?)previous.Id : null;

                AccountCombo.ItemsSource = eligibleAccounts;

                if (eligibleAccounts.Count > 0)
                {
                    Account selected = previousId.HasValue
                        ? eligibleAccounts.FirstOrDefault(a => a.Id == previousId.Value)
                        : null;
                    AccountCombo.SelectedItem = selected ?? eligibleAccounts[0];
                }
                else
                {
                    AccountCombo.SelectedItem = null;
                }

                bool canIssue = eligibleAccounts.Count > 0;
                AccountCombo.IsEnabled = canIssue;
                AccountHintText.Visibility = canIssue ? Visibility.Collapsed : Visibility.Visible;
                IssueCardButton.IsEnabled = canIssue && !_actionInProgress;

                if (refreshed)
                    ShowStatus("Данные обновлены.", "SuccessBrush");

                return true;
            }
            catch (ApiException ex)
            {
                ShowStatus("Не удалось загрузить карты: " + ex.Message, "DangerBrush");
                return false;
            }
            catch (Exception ex)
            {
                ShowStatus("Не удалось загрузить карты: " + ex.Message, "DangerBrush");
                return false;
            }
            finally
            {
                _loadLock.Release();
            }
        }

        private static List<Account> GetEligibleAccounts(List<Account> allAccounts)
        {
            if (!SessionService.CanViewAll)
                return allAccounts;

            return allAccounts.Where(a => a.UserId == SessionService.UserId).ToList();
        }

        private async void Refresh_Click(object sender, RoutedEventArgs e)
        {
            await LoadAsync(true);
        }

        private async void IssueCard_Click(object sender, RoutedEventArgs e)
        {
            if (_actionInProgress)
                return;

            Account account = AccountCombo.SelectedItem as Account;
            if (account == null)
            {
                ShowStatus("Выберите счёт для выпуска карты.", "DangerBrush");
                return;
            }

            _actionInProgress = true;
            IssueCardButton.IsEnabled = false;
            IssueCardButton.Content = "Выпуск...";

            try
            {
                await ApiService.PostAsync<CreateCardRequest>("Cards", new CreateCardRequest { AccountId = account.Id });
                bool loaded = await LoadAsync(false);
                if (loaded)
                    ShowStatus("Карта выпущена.", "SuccessBrush");
            }
            catch (ApiException ex)
            {
                ShowStatus("Не удалось выпустить карту: " + ex.Message, "DangerBrush");
            }
            catch (Exception ex)
            {
                ShowStatus("Не удалось выпустить карту: " + ex.Message, "DangerBrush");
            }
            finally
            {
                _actionInProgress = false;
                IssueCardButton.IsEnabled = AccountCombo.Items.Count > 0;
                IssueCardButton.Content = "Выпустить карту";
            }
        }

        private async void BlockCard_Click(object sender, RoutedEventArgs e)
        {
            if (_actionInProgress)
                return;

            Button button = sender as Button;
            Card card = button != null ? button.DataContext as Card : null;
            if (button == null || card == null)
                return;

            _actionInProgress = true;
            button.IsEnabled = false;

            try
            {
                await ApiService.PatchAsync("Cards/" + card.Id + "/block");
                bool loaded = await LoadAsync(false);
                if (loaded)
                    ShowStatus("Карта заблокирована.", "SuccessBrush");
            }
            catch (ApiException ex)
            {
                ShowStatus("Не удалось заблокировать карту: " + ex.Message, "DangerBrush");
                button.IsEnabled = true;
            }
            catch (Exception ex)
            {
                ShowStatus("Не удалось заблокировать карту: " + ex.Message, "DangerBrush");
                button.IsEnabled = true;
            }
            finally
            {
                _actionInProgress = false;
            }
        }

        private async void DeleteCard_Click(object sender, RoutedEventArgs e)
        {
            if (_actionInProgress)
                return;

            Button button = sender as Button;
            Card card = button != null ? button.DataContext as Card : null;
            if (button == null || card == null)
                return;

            _actionInProgress = true;
            button.IsEnabled = false;
            string originalContent = button.Content as string;
            button.Content = "Удаление...";

            try
            {
                await ApiService.DeleteAsync("Cards/" + card.Id);
                bool loaded = await LoadAsync(false);
                if (loaded)
                    ShowStatus("Карта удалена.", "SuccessBrush");
            }
            catch (ApiException ex)
            {
                ShowStatus("Не удалось удалить карту: " + ex.Message, "DangerBrush");
                button.Content = originalContent;
                button.IsEnabled = true;
            }
            catch (Exception ex)
            {
                ShowStatus("Не удалось удалить карту: " + ex.Message, "DangerBrush");
                button.Content = originalContent;
                button.IsEnabled = true;
            }
            finally
            {
                _actionInProgress = false;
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
