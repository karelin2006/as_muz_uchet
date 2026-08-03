using System;
using System.Windows;
using System.Windows.Controls;

namespace AS_MUZ_UCHET
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();

            // Показываем текущего пользователя в боковой панели
            TxtCurrentUser.Text = App.CurrentUserLogin;
            TxtCurrentRole.Text = RoleDisplayName(App.CurrentUserRole);

            MainFrame.Navigate(new Pages.StudentsPage());
            TxtTableName.Text = "Список студентов";
        }

        private string RoleDisplayName(string role)
        {
            switch (role)
            {
                case "admin":   return "Администратор";
                case "teacher": return "Преподаватель";
                default:        return "Просмотр";
            }
        }

        private void TableButton_Click(object sender, RoutedEventArgs e)
        {
            Button clickedButton = sender as Button;
            if (clickedButton == null) return;

            switch (clickedButton.Name)
            {
                case "BtnStudents":
                    MainFrame.Navigate(new Pages.StudentsPage());
                    TxtTableName.Text = "Список учеников";
                    break;
                case "BtnTeachers":
                    MainFrame.Navigate(new Pages.TeachersPage());
                    TxtTableName.Text = "Педагогический состав";
                    break;
                case "BtnItems":
                    MainFrame.Navigate(new Pages.ItemsPage());
                    TxtTableName.Text = "Музыкальные дисциплины";
                    break;
                case "BtnSpecialities":
                    MainFrame.Navigate(new Pages.SpecialitiesPage());
                    TxtTableName.Text = "Специальности";
                    break;
                case "BtnPlans":
                    MainFrame.Navigate(new Pages.PlansPage());
                    TxtTableName.Text = "Учебные планы";
                    break;
                case "BtnProgress":
                    MainFrame.Navigate(new Pages.ProgressPage());
                    TxtTableName.Text = "Успеваемость";
                    break;
                case "BtnReports":
                    MainFrame.Navigate(new Pages.ReportsPage());
                    TxtTableName.Text = "Отчёты и ведомости";
                    break;
            }
        }

        private void BtnLogout_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show("Вы действительно хотите выйти из системы?",
                "Выход", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                App.CurrentUserRole  = "";
                App.CurrentUserLogin = "";

                LoginWindow loginWindow = new LoginWindow();
                loginWindow.Show();
                this.Close();
            }
        }
    }
}
