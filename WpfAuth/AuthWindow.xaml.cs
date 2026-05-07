using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace WpfAuth
{
    public partial class AuthWindow : Window
    {
        private BitmapImage[]? _pieces;
        private readonly int[] _arrangement = [0, 1, 2, 3];
        private int _selectedCell = -1;

        private readonly Border[] _cellBorders = new Border[4];
        private readonly Image[]  _cellImages  = new Image[4];

        public AuthWindow()
        {
            InitializeComponent();
            InitializeCaptcha();
        }

        // ── Captcha ────────────────────────────────────────────────────────────

        private void InitializeCaptcha()
        {
            // Загружаем 4 изображения из папки Img
            string imgDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images");
            _pieces = new BitmapImage[4];
            for (int i = 0; i < 4; i++)
            {
                var bi = new BitmapImage();
                bi.BeginInit();
                bi.UriSource    = new Uri(Path.Combine(imgDir, $"{i + 1}.png"));
                bi.CacheOption  = BitmapCacheOption.OnLoad;  // освобождаем файл после загрузки
                bi.EndInit();
                _pieces[i] = bi;
            }

            // Создаём 4 ячейки пазла и добавляем в UniformGrid
            for (int i = 0; i < 4; i++)
            {
                int ci = i; // захватываем переменную цикла

                _cellImages[i] = new Image { Stretch = Stretch.Fill };

                _cellBorders[i] = new Border
                {
                    BorderThickness = new Thickness(3),
                    BorderBrush     = Brushes.LightGray,
                    Margin          = new Thickness(3),
                    Cursor          = Cursors.Hand,
                    Child           = _cellImages[i]
                };

                _cellBorders[i].MouseLeftButtonDown += (_, _) => CellClick(ci);
                gridPuzzle.Children.Add(_cellBorders[i]);
            }

            ShufflePuzzle();
        }

        private void ShufflePuzzle()
        {
            var rng = new Random();
            do
            {
                for (int i = 3; i > 0; i--)
                {
                    int j = rng.Next(i + 1);
                    (_arrangement[i], _arrangement[j]) = (_arrangement[j], _arrangement[i]);
                }
            } while (IsCaptchaSolved());

            _selectedCell = -1;
            UpdatePuzzleDisplay();
        }

        private void UpdatePuzzleDisplay()
        {
            if (_pieces == null) return;
            for (int i = 0; i < 4; i++)
            {
                _cellImages[i].Source   = _pieces[_arrangement[i]];
                _cellBorders[i].BorderBrush = (i == _selectedCell)
                    ? Brushes.Gold : Brushes.LightGray;
            }
        }

        private void CellClick(int idx)
        {
            if (_selectedCell == -1)
            {
                _selectedCell = idx;
                _cellBorders[idx].BorderBrush = Brushes.Gold;
            }
            else if (_selectedCell == idx)
            {
                _selectedCell = -1;
                _cellBorders[idx].BorderBrush = Brushes.LightGray;
            }
            else
            {
                (_arrangement[_selectedCell], _arrangement[idx]) =
                    (_arrangement[idx], _arrangement[_selectedCell]);
                _selectedCell = -1;
                UpdatePuzzleDisplay();
            }
        }

        private bool IsCaptchaSolved() =>
            _arrangement[0] == 0 && _arrangement[1] == 1 &&
            _arrangement[2] == 2 && _arrangement[3] == 3;

        // ── Публичный метод сброса (вызывается при выходе из системы) ──────────

        public void ResetForm()
        {
            txtLogin.Clear();
            txtPassword.Clear();
            ShufflePuzzle();
        }

        // ── Обработчики ────────────────────────────────────────────────────────

        private void btnShuffle_Click(object sender, RoutedEventArgs e) => ShufflePuzzle();

        private void btnEnter_Click(object sender, RoutedEventArgs e)
        {
            string login    = txtLogin.Text.Trim();
            string password = txtPassword.Password;

            if (string.IsNullOrEmpty(login) || string.IsNullOrEmpty(password))
            {
                MessageBox.Show("Заполните поля Логин и Пароль.", "Предупреждение",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var user = DatabaseHelper.GetUser(login);
            if (user == null)
            {
                MessageBox.Show(
                    "Вы ввели неверный логин или пароль. Пожалуйста проверьте ещё раз введенные данные.",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                ShufflePuzzle();
                return;
            }

            if (user.IsBlocked)
            {
                MessageBox.Show("Вы заблокированы. Обратитесь к администратору.",
                    "Доступ запрещён", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            bool captchaOk  = IsCaptchaSolved();
            bool passwordOk = DatabaseHelper.ValidatePassword(login, password);

            if (!captchaOk || !passwordOk)
            {
                DatabaseHelper.IncrementFailedAttempts(login);
                var updated = DatabaseHelper.GetUser(login);

                if (updated?.IsBlocked == true)
                    MessageBox.Show("Вы заблокированы. Обратитесь к администратору.",
                        "Доступ запрещён", MessageBoxButton.OK, MessageBoxImage.Error);
                else if (!captchaOk)
                    MessageBox.Show("Капча не пройдена. Сложите изображение правильно.",
                        "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                else
                    MessageBox.Show(
                        "Вы ввели неверный логин или пароль. Пожалуйста проверьте ещё раз введенные данные.",
                        "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);

                ShufflePuzzle();
                return;
            }

            DatabaseHelper.ResetFailedAttempts(login);
            MessageBox.Show("Вы успешно авторизовались.", "Успех",
                MessageBoxButton.OK, MessageBoxImage.Information);

            Window next = user.Role == "Администратор"
                ? new AdminWindow(login, this)
                : new UserWindow(login, this);
            next.Show();
            this.Hide();
        }
    }
}
