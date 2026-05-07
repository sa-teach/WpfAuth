# Гайд: WPF-приложение с авторизацией, ролями и пазл-капчей

Пошаговая инструкция для самостоятельного создания приложения с нуля.
Перед каждым блоком кода — теория: что это, зачем и как работает.
Попробуйте написать код сами по объяснению, а готовый вариант используйте для проверки.

---

## Содержание

1. [Создание проекта](#1-создание-проекта)
2. [Как устроен WPF-проект](#2-как-устроен-wpf-проект)
3. [Подключение SQLite](#3-подключение-sqlite)
4. [Подготовка изображений для пазла](#4-подготовка-изображений-для-пазла)
5. [Класс DatabaseHelper](#5-класс-databasehelper)
6. [App.xaml — точка входа](#6-appxaml--точка-входа)
7. [AuthWindow — разметка XAML](#7-authwindow--разметка-xaml)
8. [AuthWindow — пазл-капча (теория + код)](#8-authwindow--пазл-капча-теория--код)
9. [AuthWindow — логика входа](#9-authwindow--логика-входа)
10. [AdminWindow — разметка XAML](#10-adminwindow--разметка-xaml)
11. [AdminWindow — логика](#11-adminwindow--логика)
12. [UserWindow](#12-userwindow)
13. [Адаптация под свою базу данных](#13-адаптация-под-свою-базу-данных)
14. [Проверка работы](#14-проверка-работы)

---

## 1. Создание проекта

1. Запустите Visual Studio → **Создать новый проект**
2. В поиске наберите `WPF` → выберите **Приложение WPF** (шаблон с C#, не VB и не Framework)
3. Название проекта: `WpfAuth`, расположение — выбранная вами папка
4. Версия .NET → **Создать**

> <img width="886" height="572" alt="image" src="https://github.com/user-attachments/assets/135d4c44-fad1-4733-ae9e-1c420eb7e43d" />
> выбор шаблона «Приложение WPF»

После создания Visual Studio откроет `MainWindow.xaml`. Переименуйте его:
- В Solution Explorer: ПКМ на `MainWindow.xaml` → **Переименовать** → `AuthWindow.xaml`
- На вопрос «Переименовать все вхождения?» → **Да**

---

## 2. Как устроен WPF-проект

Прежде чем писать код, разберёмся со структурой. В WPF каждое окно состоит из двух файлов:

### XAML-файл (`.xaml`)

Это **разметка** — описание внешнего вида окна. Записывается в формате XML.
Вместо того чтобы вручную расставлять кнопки по координатам (как в WinForms),
в XAML вы описываете **структуру**: «здесь Grid с тремя строками, в первой — заголовок, во второй — поле ввода».

```xml
<Window Title="Привет" Width="300" Height="200">
    <Grid>
        <TextBlock Text="Добро пожаловать!" 
                   HorizontalAlignment="Center"
                   VerticalAlignment="Center"/>
    </Grid>
</Window>
```

### Code-behind файл (`.xaml.cs`)

Это **логика** — обработчики событий, вычисления, работа с БД.
Файл привязан к XAML через атрибут `x:Class` в корневом элементе:

```xml
<Window x:Class="WpfAuth.AuthWindow" ...>
```

```csharp
// AuthWindow.xaml.cs
namespace WpfAuth
{
    public partial class AuthWindow : Window
    {
        // здесь логика
    }
}
```

Ключевое слово `partial` означает, что класс разделён на два файла (XAML и cs).
`InitializeComponent()` в конструкторе запускает разбор XAML и создаёт все элементы.

### Главный принцип WPF: разделение UI и логики

В WPF принято держать XAML «чистым» (только вёрстка), а в `.cs` — только логику.
Это делает код читаемым и удобным для изменений.

---

## 3. Подключение SQLite

### Зачем NuGet-пакет?

.NET «из коробки» умеет работать с SQL Server через встроенные классы.
Для SQLite нужна сторонняя библиотека — `Microsoft.Data.Sqlite`.
SQLite хранит всю базу данных в одном файле `.db`, не требует сервера — идеально для локальных приложений.

### Установка

**Способ 1 — через интерфейс:**
1. ПКМ на проект в Solution Explorer → **Управление пакетами NuGet**
2. Вкладка **Обзор** → поиск `Microsoft.Data.Sqlite`
3. Выбрать пакет от Microsoft → **Установить**

> <img width="1456" height="477" alt="image" src="https://github.com/user-attachments/assets/8a82c8d4-f8e7-4fdb-9986-48d22ee02d8c" />
> NuGet Manager с результатами поиска

**Способ 2 — через консоль (Инструменты → Диспетчер пакетов NuGet → Консоль):**
```
Install-Package Microsoft.Data.Sqlite
```

После установки в `.csproj` появится:
```xml
<PackageReference Include="Microsoft.Data.Sqlite" Version="10.x.x" />
```

---

## 4. Подготовка изображений для пазла

Пазл — это **4 отдельных картинки**, которые перемешиваются и которые нужно собрать в правильном порядке.
- Ровно 4 файла: `1.png`, `2.png`, `3.png`, `4.png`

### Добавление в проект

1. ПКМ на проект → **Добавить → Новая папка** → имя `Images`
2. ПКМ на папку `Images` → **Добавить → Существующий элемент** → выбрать все 4 файла

> <img width="521" height="203" alt="image" src="https://github.com/user-attachments/assets/2788a834-c6f3-40a4-b253-2c8cc5f0a067" />
> папка Images в Solution Explorer с 4 файлами

### Настройка копирования при сборке

Для каждого из 4 файлов:
- Кликнуть на файл → в окне **Свойства** (F4) → `Копировать в выходной каталог` → **Копировать, если новее**

**Или через `.csproj`** (открыть двойным кликом и добавить):
```xml
<ItemGroup>
  <Content Include="Images\*.png">
    <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
  </Content>
</ItemGroup>
```

---

## 5. Класс DatabaseHelper

### Теория: как работают запросы к SQLite

Взаимодействие с базой данных проходит через три объекта:

| Объект | За что отвечает |
|--------|----------------|
| `SqliteConnection` | Соединение с файлом БД |
| `SqliteCommand` | SQL-запрос (текст + параметры) |
| `SqliteDataReader` | Построчное чтение результата SELECT |

Базовый шаблон любого запроса:
```csharp
using var conn = new SqliteConnection("Data Source=mydb.db");
conn.Open();
using var cmd = conn.CreateCommand();
cmd.CommandText = "SELECT * FROM Таблица WHERE Id = @id";
cmd.Parameters.AddWithValue("@id", 42);  // параметр вместо строки — защита от SQL-инъекций
using var reader = cmd.ExecuteReader();
while (reader.Read())
{
    string name = reader.GetString(0); // 0 = первый столбец
}
```

`using var` автоматически закрывает соединение, когда блок кода заканчивается.

> **Почему `@параметры`, а не конкатенация строк?**
> Если бы мы написали `"WHERE Login = '" + login + "'"`, злоумышленник мог бы вместо логина ввести `'; DROP TABLE Пользователи; --` и удалить всю базу. Параметры — это защита от SQL-инъекций.

### Теория: хеширование паролей

Никогда не храните пароли в открытом виде. SHA-256 — это **односторонняя** функция:
по хешу невозможно восстановить исходный пароль. При проверке вы хешируете
введённый пароль и сравниваете хеши:

```
"admin123" → SHA256 → "240be518..." → сохраняем в БД
Пользователь вводит "admin123" → SHA256 → "240be518..." → совпадает ✓
Пользователь вводит "wrongpwd" → SHA256 → "9f86d081..." → не совпадает ✗
```

### Создание файла

ПКМ на проект → **Добавить → Класс** → имя `DatabaseHelper.cs`.

Добавьте `using` в начало файла:
```csharp
using Microsoft.Data.Sqlite;
using System.IO;
using System.Security.Cryptography;
using System.Text;
```

> **Почему `System.IO`?** — нужен для `Path.Combine()`.
> **Почему `System.Security.Cryptography`?** — содержит класс `SHA256` для хеширования.

### Код

Попробуйте написать сами, опираясь на шаблон запроса выше и список методов:
- `Initialize()` — создать таблицу, добавить тестовых пользователей
- `HashPassword(string)` → `string` — SHA-256 хеш
- `GetUser(string login)` → `UserRecord?` — найти пользователя
- `ValidatePassword(string, string)` → `bool`
- `IncrementFailedAttempts(string)` — +1 к счётчику, автоблокировка при ≥3
- `ResetFailedAttempts(string)` — обнулить счётчик
- `GetAllUsers()` → `List<UserRecord>` — все пользователи
- `LoginExists(string)` → `bool`
- `AddUser(string, string, string)` — добавить нового
- `UpdateUser(int, string, string?, string, bool)` — изменить существующего

<details>
<summary>▶ Готовый код DatabaseHelper.cs</summary>

```csharp
using Microsoft.Data.Sqlite;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace WpfAuth
{
    internal static class DatabaseHelper
    {
        private static readonly string DbPath =
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "users.db");

        private static string ConnectionString => $"Data Source={DbPath}";

        public static void Initialize()
        {
            using var conn = new SqliteConnection(ConnectionString);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                CREATE TABLE IF NOT EXISTS Пользователи (
                    Id             INTEGER PRIMARY KEY AUTOINCREMENT,
                    Login          TEXT    NOT NULL UNIQUE,
                    Password       TEXT    NOT NULL,
                    Role           TEXT    NOT NULL DEFAULT 'Пользователь',
                    IsBlocked      INTEGER NOT NULL DEFAULT 0,
                    FailedAttempts INTEGER NOT NULL DEFAULT 0
                )";
            cmd.ExecuteNonQuery();

            SeedUser("admin", "admin123", "Администратор");
            SeedUser("user1", "user123",  "Пользователь");
        }

        private static void SeedUser(string login, string password, string role)
        {
            using var conn = new SqliteConnection(ConnectionString);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"INSERT OR IGNORE INTO Пользователи (Login, Password, Role)
                                VALUES (@login, @password, @role)";
            cmd.Parameters.AddWithValue("@login",    login);
            cmd.Parameters.AddWithValue("@password", HashPassword(password));
            cmd.Parameters.AddWithValue("@role",     role);
            cmd.ExecuteNonQuery();
        }

        public static string HashPassword(string password)
        {
            var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(password));
            return Convert.ToHexString(bytes).ToLower();
        }

        // record — компактная неизменяемая запись данных (C# 9+)
        public record UserRecord(int Id, string Login, string Role,
                                 bool IsBlocked, int FailedAttempts);

        public static UserRecord? GetUser(string login)
        {
            using var conn = new SqliteConnection(ConnectionString);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText =
                "SELECT Id, Login, Role, IsBlocked, FailedAttempts FROM Пользователи WHERE Login = @login";
            cmd.Parameters.AddWithValue("@login", login);
            using var reader = cmd.ExecuteReader();
            if (!reader.Read()) return null;
            return new UserRecord(
                reader.GetInt32(0), reader.GetString(1), reader.GetString(2),
                reader.GetInt32(3) != 0, reader.GetInt32(4));
        }

        public static bool ValidatePassword(string login, string password)
        {
            using var conn = new SqliteConnection(ConnectionString);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT Password FROM Пользователи WHERE Login = @login";
            cmd.Parameters.AddWithValue("@login", login);
            var stored = cmd.ExecuteScalar() as string;
            return stored == HashPassword(password);
        }

        public static void IncrementFailedAttempts(string login)
        {
            using var conn = new SqliteConnection(ConnectionString);
            conn.Open();
            using var cmd = conn.CreateCommand();
            // CASE WHEN ... THEN ... ELSE ... END — условное выражение прямо в SQL
            cmd.CommandText = @"UPDATE Пользователи
                SET FailedAttempts = FailedAttempts + 1,
                    IsBlocked = CASE WHEN FailedAttempts + 1 >= 3 THEN 1 ELSE IsBlocked END
                WHERE Login = @login";
            cmd.Parameters.AddWithValue("@login", login);
            cmd.ExecuteNonQuery();
        }

        public static void ResetFailedAttempts(string login)
        {
            using var conn = new SqliteConnection(ConnectionString);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "UPDATE Пользователи SET FailedAttempts = 0 WHERE Login = @login";
            cmd.Parameters.AddWithValue("@login", login);
            cmd.ExecuteNonQuery();
        }

        public static List<UserRecord> GetAllUsers()
        {
            var list = new List<UserRecord>();
            using var conn = new SqliteConnection(ConnectionString);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText =
                "SELECT Id, Login, Role, IsBlocked, FailedAttempts FROM Пользователи ORDER BY Id";
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
                list.Add(new UserRecord(
                    reader.GetInt32(0), reader.GetString(1), reader.GetString(2),
                    reader.GetInt32(3) != 0, reader.GetInt32(4)));
            return list;
        }

        public static bool LoginExists(string login)
        {
            using var conn = new SqliteConnection(ConnectionString);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT COUNT(*) FROM Пользователи WHERE Login = @login";
            cmd.Parameters.AddWithValue("@login", login);
            return Convert.ToInt64(cmd.ExecuteScalar()!) > 0;
        }

        public static void AddUser(string login, string password, string role)
        {
            using var conn = new SqliteConnection(ConnectionString);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText =
                "INSERT INTO Пользователи (Login, Password, Role) VALUES (@login, @password, @role)";
            cmd.Parameters.AddWithValue("@login",    login);
            cmd.Parameters.AddWithValue("@password", HashPassword(password));
            cmd.Parameters.AddWithValue("@role",     role);
            cmd.ExecuteNonQuery();
        }

        public static void UpdateUser(int id, string login, string? newPassword,
                                      string role, bool isBlocked)
        {
            using var conn = new SqliteConnection(ConnectionString);
            conn.Open();
            using var cmd = conn.CreateCommand();
            // newPassword == null означает "не менять пароль"
            if (newPassword != null)
            {
                cmd.CommandText = @"UPDATE Пользователи
                    SET Login=@login, Password=@password, Role=@role,
                        IsBlocked=@blocked, FailedAttempts=@fa
                    WHERE Id=@id";
                cmd.Parameters.AddWithValue("@password", HashPassword(newPassword));
            }
            else
            {
                cmd.CommandText = @"UPDATE Пользователи
                    SET Login=@login, Role=@role, IsBlocked=@blocked, FailedAttempts=@fa
                    WHERE Id=@id";
            }
            cmd.Parameters.AddWithValue("@login",   login);
            cmd.Parameters.AddWithValue("@role",    role);
            cmd.Parameters.AddWithValue("@blocked", isBlocked ? 1 : 0);
            cmd.Parameters.AddWithValue("@fa",      isBlocked ? 3 : 0); // сброс при разблокировке
            cmd.Parameters.AddWithValue("@id",      id);
            cmd.ExecuteNonQuery();
        }
    }
}
```

</details>

---

## 6. App.xaml — точка входа

### Теория: Application и жизненный цикл WPF

В WPF класс `Application` (файл `App.xaml`) управляет жизненным циклом приложения.
По умолчанию он запускает окно, указанное в `StartupUri`:

```xml
<Application StartupUri="AuthWindow.xaml">
```

Это удобно для простых случаев, но нам нужно **до** открытия окна инициализировать базу данных.
Для этого используем событие `Startup` вместо `StartupUri`.

`Startup` — это событие, которое срабатывает когда приложение запускается, но ещё ничего не показано.
Идеальное место для: подключения к БД, загрузки настроек, проверки первого запуска.

### Как ShutdownMode влияет на закрытие

Важный нюанс: WPF закрывает приложение, когда закрывается **последнее открытое окно** (по умолчанию).
Скрытые окна (`Hide()`) всё ещё считаются открытыми. Это значит:
- Пользователь входит → AuthWindow скрывается, открывается AdminWindow
- Пользователь закрывает AdminWindow → AdminWindow закрывается, мы показываем AuthWindow снова
- Пользователь закрывает AuthWindow → больше открытых окон нет → приложение завершается

### Код App.xaml

```xml
<Application x:Class="WpfAuth.App"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             Startup="Application_Startup">
    <Application.Resources>
    </Application.Resources>
</Application>
```

### Код App.xaml.cs

```csharp
using System.Windows;

namespace WpfAuth
{
    public partial class App : Application
    {
        private void Application_Startup(object sender, StartupEventArgs e)
        {
            DatabaseHelper.Initialize(); // создаём таблицу и тестовых пользователей
            new AuthWindow().Show();     // открываем окно авторизации
        }
    }
}
```

> **Обратите внимание:** мы удалили `StartupUri` из App.xaml и вместо него используем событие `Startup`.
> Если оставить оба — `StartupUri` откроет окно ДО события `Startup`, и порядок инициализации нарушится.

---

## 7. AuthWindow — разметка XAML

### Теория: Grid и система строк/столбцов

`Grid` — главный контейнер в WPF. Он делит пространство на строки и столбцы.

```xml
<Grid>
    <Grid.RowDefinitions>
        <RowDefinition Height="50"/>   <!-- фиксированная высота 50px -->
        <RowDefinition Height="*"/>    <!-- занимает всё оставшееся место -->
        <RowDefinition Height="Auto"/> <!-- высота по содержимому -->
    </Grid.RowDefinitions>

    <TextBlock Grid.Row="0" Text="Первая строка"/>
    <TextBlock Grid.Row="1" Text="Средняя (растягивается)"/>
    <TextBlock Grid.Row="2" Text="Последняя (по размеру текста)"/>
</Grid>
```

Аналогично для столбцов — `Grid.ColumnDefinitions` и атрибут `Grid.Column="..."`.

### Теория: TextBlock vs Label vs TextBox

| Элемент | Назначение |
|---------|-----------|
| `TextBlock` | Отображение текста (только чтение, лёгкий) |
| `Label` | Подпись к другому элементу (поддерживает горячие клавиши через `_`) |
| `TextBox` | Поле ввода текста пользователем |
| `PasswordBox` | Поле ввода пароля (скрывает символы, хранит безопаснее) |

В WPF `PasswordBox` — отдельный контрол, а не TextBox с настройкой.
Это сделано специально: пароль в PasswordBox защищён от утечки через буфер обмена и доступен только через свойство `Password` (а не `Text`).

### Теория: UniformGrid

`UniformGrid` — специальный вид сетки, где **все ячейки одинакового размера**.
Удобен для раскладки пазла: задаёте `Rows="2" Columns="2"` — и получаете сетку 2×2,
где каждый добавленный дочерний элемент автоматически занимает следующую ячейку.

```xml
<UniformGrid Rows="2" Columns="2" Width="200" Height="200">
    <!-- Эти 4 элемента займут ячейки (0,0), (0,1), (1,0), (1,1) автоматически -->
    <Border Background="Red"/>
    <Border Background="Blue"/>
    <Border Background="Green"/>
    <Border Background="Yellow"/>
</UniformGrid>
```

### Теория: Border

`Border` — контейнер с рамкой, фоном и скруглением углов. Может содержать **один** дочерний элемент.
Используется для визуального выделения: когда пользователь выбирает фрагмент пазла,
мы меняем `BorderBrush` на золотой — получается подсветка выбранной ячейки.

```xml
<Border BorderThickness="3" BorderBrush="Gold" CornerRadius="2">
    <Image Source="..."/>
</Border>
```

### Теория: стиль кнопки через ControlTemplate

В WPF стандартная кнопка имеет системный вид (серый прямоугольник с эффектом нажатия).
Чтобы полностью изменить вид — например, сделать скруглённую синюю кнопку — нужен `ControlTemplate`.
Это шаблон, который описывает, как элемент **выглядит** (не путать с тем, как он **работает**).

```xml
<Button Content="Войти" Background="#4682B4" Foreground="White">
    <Button.Style>
        <Style TargetType="Button">
            <Setter Property="Template">
                <Setter.Value>
                    <ControlTemplate TargetType="Button">
                        <Border Background="{TemplateBinding Background}"
                                CornerRadius="4">
                            <ContentPresenter HorizontalAlignment="Center"
                                              VerticalAlignment="Center"/>
                        </Border>
                    </ControlTemplate>
                </Setter.Value>
            </Setter>
        </Style>
    </Button.Style>
</Button>
```

`{TemplateBinding Background}` означает «возьми значение свойства Background кнопки» — так шаблон подхватывает цвет, заданный снаружи.
`ContentPresenter` — место, где отображается текст кнопки (или любой другой `Content`).

### Создание AuthWindow.xaml

Откройте `AuthWindow.xaml`. Замените всё содержимое:

```xml
<Window x:Class="WpfAuth.AuthWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        Title="Авторизация"
        Width="460" Height="590"
        ResizeMode="NoResize"
        WindowStartupLocation="CenterScreen">

    <Grid Margin="24,16,24,16">
        <Grid.RowDefinitions>
            <RowDefinition Height="52"/>   <!-- заголовок -->
            <RowDefinition Height="36"/>   <!-- поле логин -->
            <RowDefinition Height="36"/>   <!-- поле пароль -->
            <RowDefinition Height="28"/>   <!-- подсказка капчи -->
            <RowDefinition Height="270"/>  <!-- пазл -->
            <RowDefinition Height="36"/>   <!-- кнопка "Перемешать" -->
            <RowDefinition Height="48"/>   <!-- кнопка "Войти" -->
        </Grid.RowDefinitions>

        <!-- Заголовок -->
        <TextBlock Grid.Row="0"
                   Text="Авторизация"
                   FontSize="22" FontWeight="Bold"
                   HorizontalAlignment="Center" VerticalAlignment="Center"/>

        <!-- Поле: Логин -->
        <Grid Grid.Row="1">
            <Grid.ColumnDefinitions>
                <ColumnDefinition Width="80"/>
                <ColumnDefinition Width="*"/>
            </Grid.ColumnDefinitions>
            <TextBlock Grid.Column="0" Text="Логин:"
                       HorizontalAlignment="Right" VerticalAlignment="Center"
                       Margin="0,0,8,0"/>
            <TextBox Grid.Column="1" x:Name="txtLogin"
                     Height="28" VerticalContentAlignment="Center" Padding="4,0"/>
        </Grid>

        <!-- Поле: Пароль -->
        <Grid Grid.Row="2">
            <Grid.ColumnDefinitions>
                <ColumnDefinition Width="80"/>
                <ColumnDefinition Width="*"/>
            </Grid.ColumnDefinitions>
            <TextBlock Grid.Column="0" Text="Пароль:"
                       HorizontalAlignment="Right" VerticalAlignment="Center"
                       Margin="0,0,8,0"/>
            <!-- PasswordBox — специальный контрол для паролей, свойство .Password -->
            <PasswordBox Grid.Column="1" x:Name="txtPassword"
                         Height="28" Padding="4,4,0,0"/>
        </Grid>

        <!-- Подсказка для капчи -->
        <TextBlock Grid.Row="3"
                   Text="Сложите изображение (кликните два фрагмента, чтобы поменять местами):"
                   TextWrapping="Wrap" VerticalAlignment="Center"
                   FontSize="11" Foreground="#555"/>

        <!-- UniformGrid 2×2 — ячейки добавляются программно в коде -->
        <UniformGrid Grid.Row="4" x:Name="gridPuzzle"
                     Rows="2" Columns="2"
                     Width="260" Height="260"
                     HorizontalAlignment="Center" VerticalAlignment="Center"/>

        <!-- Кнопка: Перемешать -->
        <Button Grid.Row="5"
                Content="Перемешать"
                Width="200" Height="28"
                HorizontalAlignment="Center"
                Click="btnShuffle_Click"/>

        <!-- Кнопка: Войти (со скруглёнными углами через ControlTemplate) -->
        <Button Grid.Row="6"
                Content="Войти"
                Width="200" Height="38"
                HorizontalAlignment="Center" VerticalAlignment="Center"
                FontSize="13" FontWeight="Bold"
                Background="#4682B4" Foreground="White"
                BorderThickness="0"
                Click="btnEnter_Click">
            <Button.Style>
                <Style TargetType="Button">
                    <Setter Property="Template">
                        <Setter.Value>
                            <ControlTemplate TargetType="Button">
                                <Border Background="{TemplateBinding Background}"
                                        CornerRadius="4"
                                        Padding="{TemplateBinding Padding}">
                                    <ContentPresenter HorizontalAlignment="Center"
                                                      VerticalAlignment="Center"/>
                                </Border>
                            </ControlTemplate>
                        </Setter.Value>
                    </Setter>
                </Style>
            </Button.Style>
        </Button>
    </Grid>
</Window>
```

> <img width="1079" height="701" alt="image" src="https://github.com/user-attachments/assets/15cdfe4c-a485-4708-a350-21a3d7688e3c" />
> предпросмотр AuthWindow в дизайнере XAML

---

## 8. AuthWindow — пазл-капча (теория + код)

### Теория: BitmapImage — как загружать картинки в WPF

В WPF изображения отображаются через элемент `Image`, а источник задаётся через `ImageSource`.
Чтобы загрузить файл с диска, используйте `BitmapImage`:

```csharp
var bi = new BitmapImage();
bi.BeginInit();                                           // начало настройки
bi.UriSource   = new Uri(@"C:\путь\к\файлу.png");       // путь к файлу
bi.CacheOption = BitmapCacheOption.OnLoad;               // загрузить в память сразу,
bi.EndInit();                                             // чтобы не блокировать файл

myImage.Source = bi;  // присвоить картинке
```

`BitmapCacheOption.OnLoad` важен: без него файл остаётся заблокированным на диске,
пока окно открыто. С этой опцией файл читается в память и сразу освобождается.

### Теория: динамическое добавление элементов в Panel

В WPF любой контейнер, унаследованный от `Panel` (`Grid`, `StackPanel`, `UniformGrid` и т.д.),
хранит дочерние элементы в коллекции `Children`. Можно добавлять из кода:

```csharp
var myBorder = new Border { Background = Brushes.LightBlue };
myUniformGrid.Children.Add(myBorder);
```

Так работает наш пазл: в XAML мы создаём пустой `UniformGrid`, а в коде добавляем 4 `Border` с картинками.

### Теория: замыкание переменной цикла

В C# когда вы пишете:
```csharp
for (int i = 0; i < 4; i++)
{
    button.Click += (s, e) => Console.WriteLine(i); // НЕПРАВИЛЬНО
}
// При нажатии любой кнопки выведет "4" (последнее значение i)
```

Проблема в том, что лямбда захватывает **переменную** `i`, а не её **значение**.
К моменту клика цикл уже закончился, `i == 4`.

Решение — создать локальную копию:
```csharp
for (int i = 0; i < 4; i++)
{
    int ci = i; // ci — новая переменная для каждой итерации
    button.Click += (s, e) => Console.WriteLine(ci); // ПРАВИЛЬНО
}
```

В нашем пазле это критично: каждая из 4 ячеек должна знать свой номер.

### Код: AuthWindow.xaml.cs

Откройте `AuthWindow.xaml.cs`. Добавьте `using` в начало:

```csharp
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
```

Добавьте поля в класс и методы:

<details>
<summary>▶ Полный готовый код AuthWindow.xaml.cs</summary>

```csharp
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
        // Массив загруженных картинок (правильный порядок: [0]=1.png, [1]=2.png...)
        private BitmapImage[]? _pieces;

        // Текущий порядок фрагментов в ячейках
        // _arrangement[i] = j означает "в ячейке i стоит фрагмент j"
        private readonly int[] _arrangement = [0, 1, 2, 3];

        // Индекс выбранной ячейки (-1 = ничего не выбрано)
        private int _selectedCell = -1;

        // Визуальные контейнеры (рамки) для каждой ячейки
        private readonly Border[] _cellBorders = new Border[4];

        // Элементы Image внутри каждой рамки
        private readonly Image[] _cellImages = new Image[4];

        public AuthWindow()
        {
            InitializeComponent();
            InitializeCaptcha();
        }

        // ── Инициализация капчи ────────────────────────────────────────────────

        private void InitializeCaptcha()
        {
            // Загружаем 4 картинки из папки Images рядом с .exe
            string imgDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images");
            _pieces = new BitmapImage[4];
            for (int i = 0; i < 4; i++)
            {
                var bi = new BitmapImage();
                bi.BeginInit();
                bi.UriSource   = new Uri(Path.Combine(imgDir, $"{i + 1}.png"));
                bi.CacheOption = BitmapCacheOption.OnLoad; // освобождаем файл после загрузки
                bi.EndInit();
                _pieces[i] = bi;
            }

            // Создаём 4 ячейки и добавляем в UniformGrid
            for (int i = 0; i < 4; i++)
            {
                int ci = i; // захватываем значение, а не переменную!

                _cellImages[i] = new Image { Stretch = Stretch.Fill };

                _cellBorders[i] = new Border
                {
                    BorderThickness = new Thickness(3),
                    BorderBrush     = Brushes.LightGray,
                    Margin          = new Thickness(3),
                    Cursor          = Cursors.Hand,
                    Child           = _cellImages[i]
                };

                // Клик по рамке вызывает CellClick с номером этой ячейки
                _cellBorders[i].MouseLeftButtonDown += (_, _) => CellClick(ci);
                gridPuzzle.Children.Add(_cellBorders[i]);
            }

            ShufflePuzzle();
        }

        // ── Перемешивание ──────────────────────────────────────────────────────

        private void ShufflePuzzle()
        {
            var rng = new Random();
            // Перемешиваем до тех пор, пока не получим НЕправильный порядок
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

        // ── Обновление картинок в ячейках ─────────────────────────────────────

        private void UpdatePuzzleDisplay()
        {
            if (_pieces == null) return;
            for (int i = 0; i < 4; i++)
            {
                // Показываем тот фрагмент, который сейчас "стоит" в этой ячейке
                _cellImages[i].Source = _pieces[_arrangement[i]];

                // Подсвечиваем выбранную ячейку золотым, остальные — серым
                _cellBorders[i].BorderBrush =
                    (i == _selectedCell) ? Brushes.Gold : Brushes.LightGray;
            }
        }

        // ── Обработка клика по ячейке ─────────────────────────────────────────

        private void CellClick(int idx)
        {
            if (_selectedCell == -1)
            {
                // Первый клик: выбираем ячейку
                _selectedCell = idx;
                _cellBorders[idx].BorderBrush = Brushes.Gold;
            }
            else if (_selectedCell == idx)
            {
                // Клик по той же ячейке: снимаем выделение
                _selectedCell = -1;
                _cellBorders[idx].BorderBrush = Brushes.LightGray;
            }
            else
            {
                // Клик по другой ячейке: меняем фрагменты местами
                (_arrangement[_selectedCell], _arrangement[idx]) =
                    (_arrangement[idx], _arrangement[_selectedCell]);
                _selectedCell = -1;
                UpdatePuzzleDisplay();
            }
        }

        // ── Проверка: пазл сложен верно? ──────────────────────────────────────

        // Правильный порядок: фрагмент 0 в ячейке 0, фрагмент 1 в ячейке 1, и т.д.
        private bool IsCaptchaSolved() =>
            _arrangement[0] == 0 && _arrangement[1] == 1 &&
            _arrangement[2] == 2 && _arrangement[3] == 3;

        // ── Публичный сброс (вызывается при выходе из системы) ────────────────

        public void ResetForm()
        {
            txtLogin.Clear();
            txtPassword.Clear();
            ShufflePuzzle();
        }

        // ── Кнопка "Перемешать" ────────────────────────────────────────────────

        private void btnShuffle_Click(object sender, RoutedEventArgs e) => ShufflePuzzle();

        // ── Кнопка "Войти" ────────────────────────────────────────────────────

        private void btnEnter_Click(object sender, RoutedEventArgs e)
        {
            string login    = txtLogin.Text.Trim();
            string password = txtPassword.Password; // PasswordBox — свойство Password, не Text!

            // 1. Проверяем, что поля заполнены
            if (string.IsNullOrEmpty(login) || string.IsNullOrEmpty(password))
            {
                MessageBox.Show("Заполните поля Логин и Пароль.", "Предупреждение",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // 2. Ищем пользователя в базе
            var user = DatabaseHelper.GetUser(login);
            if (user == null)
            {
                MessageBox.Show(
                    "Вы ввели неверный логин или пароль. Пожалуйста проверьте ещё раз введенные данные.",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                ShufflePuzzle();
                return;
            }

            // 3. Проверяем, не заблокирован ли
            if (user.IsBlocked)
            {
                MessageBox.Show("Вы заблокированы. Обратитесь к администратору.",
                    "Доступ запрещён", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            // 4. Проверяем капчу и пароль (один счётчик на обе проверки)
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

            // 5. Успешный вход
            DatabaseHelper.ResetFailedAttempts(login);
            MessageBox.Show("Вы успешно авторизовались.", "Успех",
                MessageBoxButton.OK, MessageBoxImage.Information);

            // Открываем нужное окно в зависимости от роли
            Window next = user.Role == "Администратор"
                ? new AdminWindow(login, this)
                : new UserWindow(login, this);
            next.Show();
            this.Hide(); // скрываем, а не закрываем — приложение продолжает работать
        }
    }
}
```

</details>

---

## 9. AuthWindow — логика входа

Ключевые моменты из кода выше, которые стоит запомнить:

**`txtPassword.Password`** — в WPF пароль читается именно так, а не `.Text`.

**`this.Hide()` вместо `this.Close()`** — мы скрываем окно входа, но не закрываем.
Когда пользователь выйдет из системы, мы снова покажем его через `authWindow.ResetForm(); authWindow.Show();`.

**`MessageBoxButton.OK`** и **`MessageBoxImage.Error`** — в WPF это enum-значения с другими именами, чем в WinForms (`MessageBoxButtons` → `MessageBoxButton`, `MessageBoxIcon` → `MessageBoxImage`).

---

## 10. AdminWindow — разметка XAML

### Теория: DataGrid и привязка данных (Binding)

`DataGrid` в WPF устроен иначе, чем `DataGridView` в WinForms.
Вместо того чтобы добавлять строки вручную (`dgv.Rows.Add(...)`),
вы задаёте **источник данных** — список объектов:

```csharp
dgvUsers.ItemsSource = myList; // List<UserRow>
```

DataGrid сам пробегает по списку и для каждого объекта создаёт строку.
Столбцы настраиваются в XAML через **привязку (Binding)**:

```xml
<DataGridTextColumn Header="Логин" Binding="{Binding Login}"/>
```

`{Binding Login}` означает: «для каждого объекта в ItemsSource возьми свойство `Login`».

Поэтому нам нужен специальный класс `UserRow` — **модель для строки таблицы**.
Каждое свойство класса становится ячейкой в таблице.

### Теория: SelectionChanged

`SelectionChanged` — событие DataGrid, которое срабатывает когда пользователь кликает на строку.
В обработчике мы получаем выбранный объект через `dgvUsers.SelectedItem`:

```csharp
private void dgvUsers_SelectionChanged(object sender, SelectionChangedEventArgs e)
{
    if (dgvUsers.SelectedItem is not UserRow row) return; // если ничего не выбрано
    txtEditLogin.Text = row.Login; // заполняем поля редактирования
}
```

`is not UserRow row` — это паттерн-матчинг C# 9: проверяет тип и одновременно
создаёт переменную `row` нужного типа. Если `SelectedItem == null` или другого типа — выходим.

### Теория: OnClosing

`OnClosing` — виртуальный метод, который вызывается когда окно закрывается
**любым способом**: кнопкой «Выйти», кнопкой X, Alt+F4.
Это позволяет вернуть форму авторизации в любом случае, не только при нажатии кнопки «Выйти».

```csharp
protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
{
    base.OnClosing(e);
    _authWindow.ResetForm(); // сбросить поля входа
    _authWindow.Show();      // показать форму входа
}
```

### Создание AdminWindow.xaml

ПКМ на проект → **Добавить → Окно (WPF)** → имя `AdminWindow.xaml`.

```xml
<Window x:Class="WpfAuth.AdminWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        Title="Рабочий стол администратора"
        Width="820" Height="510"
        ResizeMode="NoResize"
        WindowStartupLocation="CenterScreen">

    <Grid>
        <Grid.RowDefinitions>
            <RowDefinition Height="50"/>   <!-- шапка -->
            <RowDefinition Height="24"/>   <!-- метка таблицы -->
            <RowDefinition Height="*"/>    <!-- таблица (растягивается) -->
            <RowDefinition Height="24"/>   <!-- метка редактирования -->
            <RowDefinition Height="40"/>   <!-- поля редактирования -->
            <RowDefinition Height="40"/>   <!-- кнопки -->
            <RowDefinition Height="28"/>   <!-- статус -->
        </Grid.RowDefinitions>

        <!-- Шапка: заголовок + кнопка выйти -->
        <Grid Grid.Row="0" Margin="10,8,10,6">
            <TextBlock x:Name="lblTitle"
                       Text="Рабочий стол администратора"
                       FontSize="13" FontWeight="Bold"
                       VerticalAlignment="Center"/>
            <Button Content="Выйти"
                    Width="88" Height="28"
                    HorizontalAlignment="Right" VerticalAlignment="Center"
                    Background="#CD5C5C" Foreground="White" BorderThickness="0"
                    Click="btnLogout_Click"/>
        </Grid>

        <!-- Метка таблицы -->
        <TextBlock Grid.Row="1" Text="Список пользователей:"
                   FontWeight="Bold" Margin="10,0,0,0" VerticalAlignment="Center"/>

        <!-- Таблица пользователей -->
        <!-- AutoGenerateColumns="False" — столбцы задаём вручную -->
        <!-- IsReadOnly="True" — запрещаем редактирование прямо в ячейках -->
        <!-- RowHeaderWidth="0" — убираем заголовки строк слева -->
        <DataGrid Grid.Row="2" x:Name="dgvUsers"
                  Margin="10,2,10,4"
                  AutoGenerateColumns="False"
                  IsReadOnly="True"
                  SelectionMode="Single"
                  CanUserAddRows="False"
                  CanUserDeleteRows="False"
                  RowHeaderWidth="0"
                  GridLinesVisibility="Horizontal"
                  SelectionChanged="dgvUsers_SelectionChanged">
            <DataGrid.Columns>
                <!-- Binding="{Binding Login}" — берём свойство Login из объекта UserRow -->
                <DataGridTextColumn Header="Логин"         Binding="{Binding Login}"          Width="*"/>
                <DataGridTextColumn Header="Роль"          Binding="{Binding Role}"           Width="160"/>
                <DataGridTextColumn Header="Заблокирован"  Binding="{Binding BlockedText}"    Width="115"/>
                <DataGridTextColumn Header="Попыток"       Binding="{Binding FailedAttempts}" Width="80"/>
            </DataGrid.Columns>
        </DataGrid>

        <!-- Метка редактирования -->
        <TextBlock Grid.Row="3" Text="Добавление / редактирование пользователя:"
                   FontWeight="Bold" Margin="10,0,0,0" VerticalAlignment="Center"/>

        <!-- Поля редактирования (7 столбцов) -->
        <Grid Grid.Row="4" Margin="10,4,10,0">
            <Grid.ColumnDefinitions>
                <ColumnDefinition Width="52"/>    <!-- метка "Логин:" -->
                <ColumnDefinition Width="145"/>   <!-- поле логин -->
                <ColumnDefinition Width="62"/>    <!-- метка "Пароль:" -->
                <ColumnDefinition Width="145"/>   <!-- поле пароль -->
                <ColumnDefinition Width="46"/>    <!-- метка "Роль:" -->
                <ColumnDefinition Width="155"/>   <!-- выпадающий список ролей -->
                <ColumnDefinition Width="*"/>     <!-- чекбокс "Заблокирован" -->
            </Grid.ColumnDefinitions>

            <TextBlock Grid.Column="0" Text="Логин:"
                       HorizontalAlignment="Right" VerticalAlignment="Center" Margin="0,0,6,0"/>
            <TextBox Grid.Column="1" x:Name="txtEditLogin"
                     Height="26" VerticalContentAlignment="Center" Padding="4,0"/>

            <TextBlock Grid.Column="2" Text="Пароль:"
                       HorizontalAlignment="Right" VerticalAlignment="Center" Margin="8,0,6,0"/>
            <PasswordBox Grid.Column="3" x:Name="txtEditPassword"
                         Height="26" Padding="4,4,0,0"/>

            <TextBlock Grid.Column="4" Text="Роль:"
                       HorizontalAlignment="Right" VerticalAlignment="Center" Margin="8,0,6,0"/>
            <ComboBox Grid.Column="5" x:Name="cmbEditRole"
                      Height="26" VerticalContentAlignment="Center"/>

            <CheckBox Grid.Column="6" x:Name="chkBlocked"
                      Content="Заблокирован"
                      VerticalAlignment="Center" Margin="12,0,0,0"/>
        </Grid>

        <!-- Кнопки: Новый / Сохранить -->
        <StackPanel Grid.Row="5" Orientation="Horizontal"
                    Margin="10,4,0,0" VerticalAlignment="Center">
            <Button Content="Новый пользователь"
                    Width="175" Height="28" Margin="0,0,8,0"
                    Click="btnNew_Click"/>
            <Button Content="Сохранить"
                    Width="145" Height="28"
                    Background="#4682B4" Foreground="White" BorderThickness="0"
                    Click="btnSave_Click"/>
        </StackPanel>

        <!-- Строка статуса -->
        <TextBlock Grid.Row="6" x:Name="lblStatus"
                   Margin="10,4,0,0"
                   Foreground="#228B22" FontStyle="Italic"
                   VerticalAlignment="Center"/>
    </Grid>
</Window>
```

---

## 11. AdminWindow — логика

### Класс UserRow — модель строки таблицы

Создайте **в начале** файла `AdminWindow.xaml.cs` (или в отдельном файле) класс `UserRow`.
Его свойства соответствуют столбцам DataGrid. `BlockedText` — вычисляемое свойство:
вместо `true/false` DataGrid покажет `"Да"/"Нет"`.

```csharp
public class UserRow
{
    public int    Id             { get; set; }
    public string Login          { get; set; } = "";
    public string Role           { get; set; } = "";
    public bool   IsBlocked      { get; set; }
    public string BlockedText    => IsBlocked ? "Да" : "Нет"; // вычисляемое, не хранится в БД
    public int    FailedAttempts { get; set; }
}
```

<details>
<summary>▶ Полный готовый код AdminWindow.xaml.cs</summary>

```csharp
using System.Windows;
using System.Windows.Controls;

namespace WpfAuth
{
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
        private int?                _editingId; // null = добавляем нового

        public AdminWindow(string adminLogin, AuthWindow authWindow)
        {
            _adminLogin = adminLogin;
            _authWindow = authWindow;
            InitializeComponent();

            // Заполняем ComboBox ролями
            cmbEditRole.Items.Add("Пользователь");
            cmbEditRole.Items.Add("Администратор");
            cmbEditRole.SelectedIndex = 0;

            lblTitle.Text = $"Рабочий стол администратора — {adminLogin}";
            LoadUsers();
        }

        private void LoadUsers()
        {
            // LINQ-запрос: преобразуем UserRecord в UserRow для отображения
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

        private void dgvUsers_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // Паттерн-матчинг: если SelectedItem — это UserRow, присваиваем переменную row
            if (dgvUsers.SelectedItem is not UserRow row) return;

            _editingId               = row.Id;
            txtEditLogin.Text        = row.Login;
            txtEditPassword.Password = string.Empty; // пароль не показываем из соображений безопасности
            cmbEditRole.SelectedItem = row.Role;
            chkBlocked.IsChecked     = row.IsBlocked;
        }

        private void btnNew_Click(object sender, RoutedEventArgs e)
        {
            _editingId                = null;   // сигнал: режим добавления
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

            if (_editingId == null) // ── добавление нового ──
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
            else // ── редактирование существующего ──
            {
                // Проверяем: не занят ли новый логин другим пользователем
                var existing = DatabaseHelper.GetUser(login);
                if (existing != null && existing.Id != _editingId)
                {
                    MessageBox.Show($"Пользователь с логином «{login}» уже существует.", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }
                // Если поле пароля пустое — передаём null (не менять пароль)
                DatabaseHelper.UpdateUser(_editingId.Value, login,
                    string.IsNullOrEmpty(password) ? null : password,
                    role, blocked);
                lblStatus.Text = $"Данные пользователя «{login}» обновлены.";
            }

            LoadUsers();
            btnNew_Click(sender, e);
        }

        // Просто закрываем окно — OnClosing сделает всё остальное
        private void btnLogout_Click(object sender, RoutedEventArgs e) => this.Close();

        // Вызывается при любом закрытии окна (X, Alt+F4, btnLogout)
        protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            base.OnClosing(e);
            _authWindow.ResetForm(); // очищаем поля и перемешиваем пазл
            _authWindow.Show();      // показываем форму входа
        }
    }
}
```

</details>

---

## 12. UserWindow

### Теория: StackPanel

`StackPanel` — простой контейнер, который выстраивает дочерние элементы **в ряд**:
- `Orientation="Vertical"` (по умолчанию) — сверху вниз
- `Orientation="Horizontal"` — слева направо

Отступы между элементами задаются через `Margin` каждого дочернего элемента
(в WPF нет свойства `Spacing` как в других фреймворках, это добавили позже в WinUI).

### UserWindow.xaml

ПКМ на проект → **Добавить → Окно (WPF)** → имя `UserWindow.xaml`.

```xml
<Window x:Class="WpfAuth.UserWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        Title="Рабочий стол"
        Width="500" Height="300"
        ResizeMode="NoResize"
        WindowStartupLocation="CenterScreen">

    <Grid>
        <StackPanel HorizontalAlignment="Center" VerticalAlignment="Center">
            <TextBlock Text="Рабочий стол пользователя"
                       FontSize="20" FontWeight="Bold"
                       TextAlignment="Center"
                       Margin="0,0,0,14"/>

            <TextBlock x:Name="lblWelcome"
                       Text="Добро пожаловать!"
                       FontSize="14"
                       TextAlignment="Center"
                       Margin="0,0,0,8"/>

            <TextBlock x:Name="lblRole"
                       Text="Роль: Пользователь"
                       FontSize="10" FontStyle="Italic"
                       Foreground="Gray"
                       TextAlignment="Center"
                       Margin="0,0,0,22"/>

            <Button Content="Выйти"
                    Width="120" Height="32"
                    HorizontalAlignment="Center"
                    Background="#CD5C5C" Foreground="White" BorderThickness="0"
                    Click="btnLogout_Click"/>
        </StackPanel>
    </Grid>
</Window>
```

### UserWindow.xaml.cs

```csharp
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

        protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            base.OnClosing(e);
            _authWindow.ResetForm();
            _authWindow.Show();
        }
    }
}
```

---

## 13. Адаптация под свою базу данных

### Если таблица уже существует

Добавьте недостающие столбцы:

```sql
-- SQL Server / MySQL
ALTER TABLE Пользователи ADD IsBlocked      BIT           NOT NULL DEFAULT 0;
ALTER TABLE Пользователи ADD FailedAttempts INT           NOT NULL DEFAULT 0;
ALTER TABLE Пользователи ADD Role           NVARCHAR(50)  NOT NULL DEFAULT N'Пользователь';
```

```sql
-- SQLite
ALTER TABLE Пользователи ADD COLUMN IsBlocked      INTEGER NOT NULL DEFAULT 0;
ALTER TABLE Пользователи ADD COLUMN FailedAttempts INTEGER NOT NULL DEFAULT 0;
ALTER TABLE Пользователи ADD COLUMN Role           TEXT    NOT NULL DEFAULT 'Пользователь';
```

> SQLite не поддерживает добавление столбца с `UNIQUE` или `NOT NULL` без `DEFAULT` через `ALTER TABLE`.
> Если нужно — пересоздайте таблицу.

### Смена провайдера

Установите нужный NuGet пакет и замените **только** три строки в `DatabaseHelper.cs`:

| СУБД | NuGet пакет | Строка using | Класс соединения |
|------|------------|-------------|-----------------|
| SQLite | `Microsoft.Data.Sqlite` | `using Microsoft.Data.Sqlite;` | `SqliteConnection` |
| SQL Server | `Microsoft.Data.SqlClient` | `using Microsoft.Data.SqlClient;` | `SqlConnection` |
| MySQL | `MySql.Data` | `using MySql.Data.MySqlClient;` | `MySqlConnection` |
| PostgreSQL | `Npgsql` | `using Npgsql;` | `NpgsqlConnection` |

Пример строк подключения:

```csharp
// SQLite (текущий вариант — файл рядом с .exe)
"Data Source=users.db"

// SQL Server (Windows-аутентификация)
"Server=localhost;Database=MyDb;Trusted_Connection=True;TrustServerCertificate=True;"

// SQL Server (логин/пароль)
"Server=localhost;Database=MyDb;User Id=sa;Password=yourpassword;TrustServerCertificate=True;"

// MySQL
"Server=localhost;Database=mydb;Uid=root;Pwd=yourpassword;"

// PostgreSQL
"Host=localhost;Database=mydb;Username=postgres;Password=yourpassword;"
```

Все SQL-запросы и параметры (`@login`, `@password` и т.д.) работают **одинаково** для всех этих СУБД.

---

## 14. Проверка работы

### Чек-лист перед запуском

- [ ] Папка `Images` с файлами `1.png`–`4.png` добавлена в проект
- [ ] Для каждого файла: **Копировать в выходной каталог = Копировать, если новее**
- [ ] В `App.xaml` атрибут `Startup="Application_Startup"` (не `StartupUri`)
- [ ] В `App.xaml.cs` вызывается `DatabaseHelper.Initialize()`

### Таблица проверки

| Действие | Ожидаемый результат |
|----------|---------------------|
| Запустить → оставить поля пустыми → «Войти» | Предупреждение «Заполните поля» |
| Ввести `admin / admin123`, не решить капчу → «Войти» | «Капча не пройдена» |
| Ввести `admin / НЕВЕРНЫЙ` 3 раза подряд | «Вы заблокированы…» |
| Войти как `user1 / user123` + решить капчу | UserWindow открывается |
| Войти как `admin / admin123` + решить капчу | AdminWindow открывается |
| В AdminWindow: добавить пользователя с уже существующим логином | «Уже существует» |
| В AdminWindow: снять чекбокс «Заблокирован» и сохранить | Пользователь разблокирован |
| В AdminWindow: закрыть окно кнопкой X (не «Выйти») | Возврат на форму авторизации |

### Капча: проверка поведения

| Действие | Ожидаемый результат |
|----------|---------------------|
| Открыть форму | Фрагменты перемешаны случайно |
| Кнопка «Перемешать» | Новое перемешивание |
| Кликнуть фрагмент | Рамка подсвечивается золотым |
| Кликнуть другой фрагмент | Два фрагмента меняются местами |
| Кликнуть уже выбранный | Выделение снимается |
| Сложить все фрагменты верно → «Войти» | Капча пройдена |

---

