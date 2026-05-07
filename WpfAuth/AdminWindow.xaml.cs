using System.Windows;
using System.Windows.Controls;

namespace WpfAuth
{
    // Модель строки для DataGrid
    public class UserRow
    {
        public int    Id             { get; set; }
        public string Login          { get; set; } = "";
        public string Role           { get; set; } = "";
        public bool   IsBlocked      { get; set; }
        public string BlockedText    => IsBlocked ? "Да" : "Нет";
        public int    FailedAttempts { get; set; }
    }

    public partial class AdminWindow : Window
    {
        private readonly string     _adminLogin;
        private readonly AuthWindow _authWindow;
        private int?                _editingId;

        public AdminWindow(string adminLogin, AuthWindow authWindow)
        {
            _adminLogin = adminLogin;
            _authWindow = authWindow;
            InitializeComponent();

            cmbEditRole.Items.Add("Пользователь");
            cmbEditRole.Items.Add("Администратор");
            cmbEditRole.SelectedIndex = 0;

            lblTitle.Text = $"Рабочий стол администратора — {adminLogin}";
            LoadUsers();
        }

        // ── Данные ─────────────────────────────────────────────────────────────

        private void LoadUsers()
        {
            dgvUsers.ItemsSource = DatabaseHelper.GetAllUsers()
                .Select(u => new UserRow
                {
                    Id             = u.Id,
                    Login          = u.Login,
                    Role           = u.Role,
                    IsBlocked      = u.IsBlocked,
                    FailedAttempts = u.FailedAttempts
                }).ToList();
            lblStatus.Text = string.Empty;
        }

        // ── Обработчики ────────────────────────────────────────────────────────

        private void dgvUsers_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (dgvUsers.SelectedItem is not UserRow row) return;
            _editingId               = row.Id;
            txtEditLogin.Text        = row.Login;
            txtEditPassword.Password = string.Empty;
            cmbEditRole.SelectedItem = row.Role;
            chkBlocked.IsChecked     = row.IsBlocked;
        }

        private void btnNew_Click(object sender, RoutedEventArgs e)
        {
            _editingId                = null;
            txtEditLogin.Text         = string.Empty;
            txtEditPassword.Password  = string.Empty;
            cmbEditRole.SelectedIndex = 0;
            chkBlocked.IsChecked      = false;
            dgvUsers.SelectedItem     = null;
            lblStatus.Text            = string.Empty;
            txtEditLogin.Focus();
        }

        private void btnSave_Click(object sender, RoutedEventArgs e)
        {
            string login    = txtEditLogin.Text.Trim();
            string password = txtEditPassword.Password;
            string role     = cmbEditRole.SelectedItem?.ToString() ?? "Пользователь";
            bool   blocked  = chkBlocked.IsChecked == true;

            if (string.IsNullOrEmpty(login))
            {
                MessageBox.Show("Введите логин.", "Предупреждение",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (_editingId == null) // ── добавление ──
            {
                if (string.IsNullOrEmpty(password))
                {
                    MessageBox.Show("Введите пароль для нового пользователя.", "Предупреждение",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                if (DatabaseHelper.LoginExists(login))
                {
                    MessageBox.Show($"Пользователь с логином «{login}» уже существует.", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }
                DatabaseHelper.AddUser(login, password, role);
                lblStatus.Text = $"Пользователь «{login}» добавлен.";
            }
            else // ── редактирование ──
            {
                var existing = DatabaseHelper.GetUser(login);
                if (existing != null && existing.Id != _editingId)
                {
                    MessageBox.Show($"Пользователь с логином «{login}» уже существует.", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }
                DatabaseHelper.UpdateUser(
                    _editingId.Value, login,
                    string.IsNullOrEmpty(password) ? null : password,
                    role, blocked);
                lblStatus.Text = $"Данные пользователя «{login}» обновлены.";
            }

            LoadUsers();
            btnNew_Click(sender, e);
        }

        private void btnLogout_Click(object sender, RoutedEventArgs e) => this.Close();

        // При закрытии окна (кнопка X или Logout) — возвращаем форму авторизации
        protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            base.OnClosing(e);
            _authWindow.ResetForm();
            _authWindow.Show();
        }
    }
}
