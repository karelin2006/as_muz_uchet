using System;
using System.Data;
using System.Data.SQLite;
using System.Windows;
using System.Windows.Controls;

namespace AS_MUZ_UCHET.Pages
{
    public partial class SpecialitiesPage : Page
    {
        private string connectionString = "Data Source=MusicSchool.db;Version=3;";

        public SpecialitiesPage()
        {
            InitializeComponent();
            RefreshTable();
        }

        // Прячем первичный ключ Id_spec, чтобы таблица выглядела аккуратно
        private void dgSpecialities_AutoGeneratingColumn(object sender, DataGridAutoGeneratingColumnEventArgs e)
        {
            if (e.PropertyName == "Id_spec")
            {
                e.Cancel = true;
            }
        }

        // Обновление таблицы из БД
        private void RefreshTable()
        {
            try
            {
                using (SQLiteConnection conn = new SQLiteConnection(connectionString))
                {
                    conn.Open();
                    // Запрос строго по твоим колонкам из базы
                    string query = "SELECT Id_spec, Name_spec AS 'Название специальности' FROM Speciality";

                    using (SQLiteDataAdapter adapter = new SQLiteDataAdapter(query, conn))
                    {
                        DataTable dt = new DataTable();
                        adapter.Fill(dt);
                        dgSpecialities.ItemsSource = dt.DefaultView;
                    }
                }

                ActionPanel.Visibility = Visibility.Collapsed;
                ClearForm();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при обновлении таблицы специальностей: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Нажали на кнопку добавления новой записи
        private void btnOpenAddPanel_Click(object sender, RoutedEventArgs e)
        {
            ClearForm();
            dgSpecialities.SelectedIndex = -1;
            lblPanelTitle.Text = "Добавление новой специальности";
            btnSaveAction.Content = "Добавить в базу данных";
            btnDelete.Visibility = Visibility.Collapsed;
            ActionPanel.Visibility = Visibility.Visible;
        }

        // Выбрали строку для редактирования
        private void dgSpecialities_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (dgSpecialities.SelectedItem is DataRowView row)
            {
                txtId.Text = row["Id_spec"].ToString();
                txtSpecName.Text = row["Название специальности"].ToString();

                lblPanelTitle.Text = "Редактирование данных специальности";
                btnSaveAction.Content = "Сохранить изменения";
                btnDelete.Visibility = Visibility.Visible;
                ActionPanel.Visibility = Visibility.Visible;
            }
        }

        // Сохранение (INSERT или UPDATE)
        private void btnSaveAction_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtSpecName.Text))
            {
                MessageBox.Show("Пожалуйста, введите название специальности!", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            bool isNewRecord = string.IsNullOrEmpty(txtId.Text);

            try
            {
                using (SQLiteConnection conn = new SQLiteConnection(connectionString))
                {
                    conn.Open();
                    string query = isNewRecord
                        ? "INSERT INTO Speciality (Name_spec) VALUES (@name)"
                        : "UPDATE Speciality SET Name_spec = @name WHERE Id_spec = @id";

                    using (SQLiteCommand cmd = new SQLiteCommand(query, conn))
                    {
                        if (!isNewRecord) cmd.Parameters.AddWithValue("@id", txtId.Text);
                        cmd.Parameters.AddWithValue("@name", txtSpecName.Text.Trim());

                        cmd.ExecuteNonQuery();
                    }
                }

                MessageBox.Show(isNewRecord ? "Специальность успешно добавлена!" : "Название специальности успешно изменено!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                RefreshTable();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка сохранения: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Удаление специальности
        private void btnDelete_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(txtId.Text)) return;

            var result = MessageBox.Show(
                $"Вы действительно хотите удалить специальность \"{txtSpecName.Text}\"?\nВнимание: если она назначена студентам или преподавателям, база отклонит удаление!",
                "Подтверждение удаления",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning
            );

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    using (SQLiteConnection conn = new SQLiteConnection(connectionString))
                    {
                        conn.Open();
                        using (SQLiteCommand cmd = new SQLiteCommand("DELETE FROM Speciality WHERE Id_spec = @id", conn))
                        {
                            cmd.Parameters.AddWithValue("@id", txtId.Text);
                            cmd.ExecuteNonQuery();
                        }
                    }
                    MessageBox.Show("Специальность удалена из системы.", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                    RefreshTable();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Не удалось удалить специальность. Она используется у кого-то из преподавателей или студентов:\n" + ex.Message, "Ошибка связи таблиц", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        // Закрытие панели
        private void btnClosePanel_Click(object sender, RoutedEventArgs e)
        {
            ActionPanel.Visibility = Visibility.Collapsed;
            dgSpecialities.SelectedIndex = -1;
            ClearForm();
        }

        private void ClearForm()
        {
            txtId.Clear();
            txtSpecName.Clear();
        }
    }
}