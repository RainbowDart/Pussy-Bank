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
using Desktop.Converters;
using Desktop.Models;
using Desktop.Services;

namespace Desktop.Views
{
    public partial class CashbacksPage : Page
    {
        private readonly SemaphoreSlim _loadLock = new SemaphoreSlim(1, 1);
        private bool _actionInProgress;

        public CashbacksPage()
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
                Task<List<CashbackCategory>> categoriesTask = ApiService.GetListAsync<CashbackCategory>("Cashbacks/categories");
                Task<List<Cashback>> cashbacksTask = ApiService.GetListAsync<Cashback>("Cashbacks");
                await Task.WhenAll(categoriesTask, cashbacksTask);

                List<CashbackCategory> categories = categoriesTask.Result ?? new List<CashbackCategory>();
                List<Cashback> cashbacks = cashbacksTask.Result ?? new List<Cashback>();

                Dictionary<int, CashbackCategory> byId = new Dictionary<int, CashbackCategory>();
                foreach (CashbackCategory category in categories)
                {
                    if (!byId.ContainsKey(category.Id))
                        byId.Add(category.Id, category);
                }

                foreach (Cashback cashback in cashbacks)
                {
                    if (cashback.Category != null)
                        continue;

                    CashbackCategory category;
                    if (byId.TryGetValue(cashback.CategoryId, out category))
                    {
                        cashback.Category = category;
                    }
                    else
                    {
                        cashback.Category = new CashbackCategory
                        {
                            Id = cashback.CategoryId,
                            Name = "Категория #" + cashback.CategoryId,
                            Percent = 0m
                        };
                    }
                }

                CashbacksList.ItemsSource = cashbacks;
                bool hasCashbacks = cashbacks.Count > 0;
                CashbacksList.Visibility = hasCashbacks ? Visibility.Visible : Visibility.Collapsed;
                EmptyState.Visibility = hasCashbacks ? Visibility.Collapsed : Visibility.Visible;

                decimal total = 0m;
                foreach (Cashback cashback in cashbacks)
                    total += cashback.Balance;

                CashbackCountText.Text = cashbacks.Count.ToString(CultureInfo.CurrentCulture);
                TotalCashbackText.Text = DisplayFormat.Money(total);

                IEnumerable<Cashback> ownCashbacks = SessionService.CanViewAll
                    ? cashbacks.Where(c => c.UserId == SessionService.UserId)
                    : cashbacks;
                HashSet<int> activeCategoryIds = new HashSet<int>(ownCashbacks.Select(c => c.CategoryId));

                List<CashbackCategory> available = categories
                    .Where(c => !activeCategoryIds.Contains(c.Id))
                    .ToList();

                CashbackCategory previous = CategoryCombo.SelectedItem as CashbackCategory;
                int? previousId = previous != null ? (int?)previous.Id : null;

                CategoryCombo.ItemsSource = available;
                CashbackCategory selected = previousId.HasValue
                    ? available.FirstOrDefault(c => c.Id == previousId.Value)
                    : null;
                CategoryCombo.SelectedItem = selected ?? available.FirstOrDefault();

                bool canAdd = available.Count > 0;
                CategoryCombo.IsEnabled = canAdd;
                AddCashbackButton.IsEnabled = canAdd && !_actionInProgress;

                if (canAdd)
                {
                    CategoryHintText.Text = "Доступные категории загружены с сервера.";
                    CategoryHintText.Visibility = Visibility.Collapsed;
                }
                else
                {
                    CategoryHintText.Text = categories.Count == 0
                        ? "Сервер не вернул доступные категории."
                        : "Все доступные категории уже подключены.";
                    CategoryHintText.Visibility = Visibility.Visible;
                }

                if (refreshed)
                    ShowStatus("Данные обновлены.", "SuccessBrush");

                return true;
            }
            catch (ApiException ex)
            {
                ShowStatus("Не удалось загрузить кэшбек: " + ex.Message, "DangerBrush");
                return false;
            }
            catch (Exception ex)
            {
                ShowStatus("Не удалось загрузить кэшбек: " + ex.Message, "DangerBrush");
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

        private async void AddCashback_Click(object sender, RoutedEventArgs e)
        {
            if (_actionInProgress)
                return;

            CashbackCategory category = CategoryCombo.SelectedItem as CashbackCategory;
            if (category == null)
            {
                ShowStatus("Выберите категорию из списка.", "DangerBrush");
                return;
            }

            _actionInProgress = true;
            AddCashbackButton.IsEnabled = false;
            AddCashbackButton.Content = "Сохранение...";

            try
            {
                await ApiService.PostAsync<CashbackRequest>(
                    "Cashbacks",
                    new CashbackRequest { CategoryId = category.Id, Balance = 0m });

                bool loaded = await LoadAsync(false);
                if (loaded)
                    ShowStatus("Категория «" + category.Name + "» подключена.", "SuccessBrush");
            }
            catch (ApiException ex)
            {
                ShowStatus("Не удалось сохранить категорию: " + ex.Message, "DangerBrush");
            }
            catch (Exception ex)
            {
                ShowStatus("Не удалось сохранить категорию: " + ex.Message, "DangerBrush");
            }
            finally
            {
                _actionInProgress = false;
                AddCashbackButton.IsEnabled = CategoryCombo.Items.Count > 0;
                AddCashbackButton.Content = "Подключить категорию";
            }
        }

        private async void DeleteCashback_Click(object sender, RoutedEventArgs e)
        {
            if (_actionInProgress)
                return;

            Button button = sender as Button;
            Cashback cashback = button != null ? button.DataContext as Cashback : null;
            if (button == null || cashback == null)
                return;

            _actionInProgress = true;
            string originalContent = button.Content as string;
            button.IsEnabled = false;
            button.Content = "Удаление...";

            try
            {
                await ApiService.DeleteAsync("Cashbacks/" + cashback.Id);
                string name = cashback.Category != null ? cashback.Category.Name : "Категория #" + cashback.CategoryId;
                bool loaded = await LoadAsync(false);
                if (loaded)
                    ShowStatus("Категория «" + name + "» удалена.", "SuccessBrush");
            }
            catch (ApiException ex)
            {
                ShowStatus("Не удалось удалить категорию: " + ex.Message, "DangerBrush");
                button.Content = originalContent;
                button.IsEnabled = true;
            }
            catch (Exception ex)
            {
                ShowStatus("Не удалось удалить категорию: " + ex.Message, "DangerBrush");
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
