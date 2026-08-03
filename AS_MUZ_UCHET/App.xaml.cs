using System.Windows;

namespace AS_MUZ_UCHET
{
    public partial class App : Application
    {
        // Роль и логин текущего пользователя — доступны из любого места приложения
        public static string CurrentUserRole  { get; set; } = "";
        public static string CurrentUserLogin { get; set; } = "";

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            LoginWindow loginWindow = new LoginWindow();
            loginWindow.Show();
        }
    }
}
