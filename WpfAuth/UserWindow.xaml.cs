using System.Windows;

namespace WpfAuth
{
    public partial class UserWindow : Window
    {
        private readonly AuthWindow _authWindow;

        public UserWindow(string login, AuthWindow authWindow)
        {
            _authWindow = authWindow;
            InitializeComponent();
            lblWelcome.Text = $"Добро пожаловать, {login}!";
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
