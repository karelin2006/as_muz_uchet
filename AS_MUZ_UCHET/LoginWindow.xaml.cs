using System;
using System.Data.SQLite;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Windows.Input;

namespace AS_MUZ_UCHET
{
    public partial class LoginWindow : Window
    {
        private string connectionString = "Data Source=MusicSchool.db;Version=3;";

        public LoginWindow()
        {
            InitializeComponent();
            EnsureDefaultAdmin();
            txtLogin.Focus();
        }

        // Создаёт учётную запись admin/admin при первом запуске,
        // если таблица User пустая
        private void EnsureDefaultAdmin()
        {
            try
            {
                using (SQLiteConnection conn = new SQLiteConnection(connectionString))
                {
                    conn.Open();

                    // Создаём таблицу User, если вдруг ещё не создана
                    string createTable = @"
                        CREATE TABLE IF NOT EXISTS User (
                            Id_user       INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                            Login         VARCHAR(100) NOT NULL UNIQUE,
                            Password_hash VARCHAR(255) NOT NULL,
                            Role          VARCHAR(50)  NOT NULL DEFAULT 'viewer'
                                          CHECK(Role IN ('admin','teacher','viewer')),
                            Id_teacher    INTEGER REFERENCES Teacher(Id_teacher),
                            Is_active     INTEGER NOT NULL DEFAULT 1 CHECK(Is_active IN (0,1)),
                            Created_at    TEXT NOT NULL DEFAULT (datetime('now')),
                            Last_login    TEXT
                        );";
                    using (SQLiteCommand cmd = new SQLiteCommand(createTable, conn))
                        cmd.ExecuteNonQuery();

                    // Если пользователей нет — добавляем admin
                    using (SQLiteCommand cmd = new SQLiteCommand("SELECT COUNT(*) FROM User", conn))
                    {
                        long count = (long)cmd.ExecuteScalar();
                        if (count == 0)
                        {
                            string hash = HashPassword("admin");
                            using (SQLiteCommand ins = new SQLiteCommand(
                                "INSERT INTO User (Login, Password_hash, Role) VALUES (@login, @hash, 'admin')", conn))
                            {
                                ins.Parameters.AddWithValue("@login", "admin");
                                ins.Parameters.AddWithValue("@hash", hash);
                                ins.ExecuteNonQuery();
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка инициализации БД: " + ex.Message);
            }
        }

        private void btnLogin_Click(object sender, RoutedEventArgs e)
        {
            TryLogin();
        }

        // Нажатие Enter в полях логина или пароля запускает вход
        private void Input_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
                TryLogin();
        }

        private void TryLogin()
        {
            string login = txtLogin.Text.Trim();
            string password = pbPassword.Password;

            if (string.IsNullOrEmpty(login) || string.IsNullOrEmpty(password))
            {
                ShowError("Введите логин и пароль.");
                return;
            }

            try
            {
                using (SQLiteConnection conn = new SQLiteConnection(connectionString))
                {
                    conn.Open();
                    string query = "SELECT Id_user, Password_hash, Role, Is_active FROM User WHERE Login = @login";
                    using (SQLiteCommand cmd = new SQLiteCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@login", login);
                        using (SQLiteDataReader reader = cmd.ExecuteReader())
                        {
                            if (!reader.Read())
                            {
                                ShowError("Неверный логин или пароль.");
                                return;
                            }

                            int userId    = reader.GetInt32(0);
                            string dbHash = reader.GetString(1);
                            string role   = reader.GetString(2);
                            bool isActive = reader.GetInt32(3) == 1;

                            if (!isActive)
                            {
                                ShowError("Учётная запись заблокирована. Обратитесь к администратору.");
                                return;
                            }

                            if (HashPassword(password) != dbHash)
                            {
                                ShowError("Неверный логин или пароль.");
                                return;
                            }

                            // Обновляем дату последнего входа
                            reader.Close();
                            using (SQLiteCommand upd = new SQLiteCommand(
                                "UPDATE User SET Last_login = datetime('now') WHERE Id_user = @id", conn))
                            {
                                upd.Parameters.AddWithValue("@id", userId);
                                upd.ExecuteNonQuery();
                            }

                            // Сохраняем роль для использования в приложении
                            App.CurrentUserRole = role;
                            App.CurrentUserLogin = login;
                        }
                    }
                }

                // Открываем главное окно и закрываем окно входа
                MainWindow mainWindow = new MainWindow();
                mainWindow.Show();
                this.Close();
            }
            catch (Exception ex)
            {
                ShowError("Ошибка подключения к базе данных: " + ex.Message);
            }
        }

        private void ShowError(string message)
        {
            txtError.Text = message;
            txtError.Visibility = Visibility.Visible;
        }

        private void BtnExit_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown(); // Полностью закрывает программу
        }

        // SHA-256 хэш пароля
        public static string HashPassword(string password)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(password));
                StringBuilder sb = new StringBuilder();
                foreach (byte b in bytes)
                    sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }
    }
}
