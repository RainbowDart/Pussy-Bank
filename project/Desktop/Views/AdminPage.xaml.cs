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
    public partial class AdminPage : Page
    {
        private readonly SemaphoreSlim _loadLock = new SemaphoreSlim(1, 1);
        private readonly Dictionary<int, string> _knownRoles = new Dictionary<int, string>();
        private List<User> _users = new List<User>();
        private bool _suppressRoleEvents;

        public AdminPage()
        {
            Roles = new[] { "User", "Employee", "Admin" };
            InitializeComponent();

            if (!SessionService.IsAdmin)
            {
                AdminContent.Visibility = Visibility.Collapsed;
                AccessDeniedPanel.Visibility = Visibility.Visible;
            }

            Loaded += Page_Loaded;
        }

        public string[] Roles { get; private set; }

        private async void Page_Loaded(object sender, RoutedEventArgs e)
        {
            if (!SessionService.IsAdmin)
                return;

            await LoadAsync(false);
        }

        private async Task<bool> LoadAsync(bool refreshed)
        {
            await _loadLock.WaitAsync();
            try
            {
                List<User> users = await ApiService.GetListAsync<User>("Users");
                _users = users;

                _knownRoles.Clear();
                foreach (User user in users)
                    _knownRoles[user.Id] = user.Role;

                _suppressRoleEvents = true;
                UsersGrid.ItemsSource = users;
                _suppressRoleEvents = false;

                bool hasUsers = users.Count > 0;
                UsersGrid.Visibility = hasUsers ? Visibility.Visible : Visibility.Collapsed;
                EmptyState.Visibility = hasUsers ? Visibility.Collapsed : Visibility.Visible;

                UpdateSummary();

                if (refreshed)
                    ShowStatus("Данные обновлены.", "SuccessBrush");

                return true;
            }
            catch (ApiException ex)
            {
                ShowStatus("Не удалось загрузить пользователей: " + ex.Message, "DangerBrush");
                return false;
            }
            catch (Exception ex)
            {
                ShowStatus("Не удалось загрузить пользователей: " + ex.Message, "DangerBrush");
                return false;
            }
            finally
            {
                _suppressRoleEvents = false;
                _loadLock.Release();
            }
        }

        private void UpdateSummary()
        {
            int admins = 0;
            foreach (User user in _users)
            {
                if (string.Equals(user.Role, "Admin", StringComparison.OrdinalIgnoreCase))
                    admins++;
            }

            UserCountText.Text = _users.Count.ToString(CultureInfo.CurrentCulture);
            AdminCountText.Text = admins.ToString(CultureInfo.CurrentCulture);
        }

        private async void Refresh_Click(object sender, RoutedEventArgs e)
        {
            await LoadAsync(true);
        }

        private async void RoleCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_suppressRoleEvents)
                return;

            ComboBox combo = sender as ComboBox;
            User user = combo != null ? combo.DataContext as User : null;
            string newRole = combo != null ? combo.SelectedItem as string : null;

            if (combo == null || user == null || string.IsNullOrWhiteSpace(newRole))
                return;

            string oldRole;
            if (!_knownRoles.TryGetValue(user.Id, out oldRole) ||
                string.Equals(oldRole, newRole, StringComparison.Ordinal))
            {
                return;
            }

            combo.IsEnabled = false;

            try
            {
                await ApiService.PatchAsync<RoleUpdateRequest>(
                    "Users/" + user.Id + "/role",
                    new RoleUpdateRequest { Role = newRole });

                _knownRoles[user.Id] = newRole;
                user.Role = newRole;
                UpdateSummary();

                if (user.Id == SessionService.UserId)
                {
                    ShowStatus("Роль текущей учётной записи изменена на " + newRole +
                               ". Она применится после повторного входа.", "SuccessBrush");
                }
                else
                {
                    string name = string.IsNullOrWhiteSpace(user.FullName) ? user.Email : user.FullName;
                    ShowStatus("Роль пользователя " + name + " изменена на " + newRole + ".", "SuccessBrush");
                }
            }
            catch (ApiException ex)
            {
                _suppressRoleEvents = true;
                user.Role = oldRole;
                combo.SelectedItem = oldRole;
                _suppressRoleEvents = false;

                ShowStatus("Не удалось изменить роль: " + ex.Message, "DangerBrush");
            }
            catch (Exception ex)
            {
                _suppressRoleEvents = true;
                user.Role = oldRole;
                combo.SelectedItem = oldRole;
                _suppressRoleEvents = false;

                ShowStatus("Не удалось изменить роль: " + ex.Message, "DangerBrush");
            }
            finally
            {
                combo.IsEnabled = true;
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
