using System;
using System.Data;
using System.Data.SQLite;
using System.Windows;
using System.Windows.Controls;

namespace AS_MUZ_UCHET.Pages
{
    public partial class ItemsPage : Page
    {
        private string connectionString = "Data Source=MusicSchool.db;Version=3;";

        public ItemsPage()
        {
            InitializeComponent();
            RefreshTable();
        }

        // Отменяем генерацию колонки Id_item для DataGrid на экране
        private void dgItems_AutoGeneratingColumn(object sender, DataGridAutoGeneratingColumnEventArgs e)
        {
            if (e.PropertyName == "Id_item")
            {
                e.Cancel = true;
            }
        }

        // Метод обновления таблицы предметов
        private void RefreshTable()
        {
            try
            {
                using (SQLiteConnection conn = new SQLiteConnection(connectionString))
                {
                    conn.Open();
                    // Запрос к твоей таблице Item
                    string query = "SELECT Id_item, Name_item AS 'Название предмета' FROM Item";

                    using (SQLiteDataAdapter adapter = new SQLiteDataAdapter(query, conn))
                    {
                        DataTable dt = new DataTable();
                        adapter.Fill(dt);
                        dgItems.ItemsSource = dt.DefaultView;
                    }
                }

                ActionPanel.Visibility = Visibility.Collapsed;
                ClearForm();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при обновлении списка предметов: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Нажатие кнопки "+ Добавить новый предмет"
        private void btnOpenAddPanel_Click(object sender, RoutedEventArgs e)
        {
            ClearForm();
            dgItems.SelectedIndex = -1;
            lblPanelTitle.Text = "Добавление нового учебного предмета";
            btnSaveAction.Content = "Добавить в базу данных";
            btnDelete.Visibility = Visibility.Collapsed;
            ActionPanel.Visibility = Visibility.Visible;
        }

        // Клик по строке в DataGrid (Редактирование)
        private void dgItems_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (dgItems.SelectedItem is DataRowView row)
            {
                txtId.Text = row["Id_item"].ToString();
                txtItemName.Text = row["Название предмета"].ToString();

                lblPanelTitle.Text = "Редактирование данных предмета";
                btnSaveAction.Content = "Сохранить изменения";
                btnDelete.Visibility = Visibility.Visible;
                ActionPanel.Visibility = Visibility.Visible;
            }
        }

        // Сохранение изменений (INSERT / UPDATE)
        private void btnSaveAction_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtItemName.Text))
            {
                MessageBox.Show("Пожалуйста, заполните название предмета!", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            bool isNewRecord = string.IsNullOrEmpty(txtId.Text);

            try
            {
                using (SQLiteConnection conn = new SQLiteConnection(connectionString))
                {
                    conn.Open();
                    string query = isNewRecord
                        ? "INSERT INTO Item (Name_item) VALUES (@name)"
                        : "UPDATE Item SET Name_item = @name WHERE Id_item = @id";

                    using (SQLiteCommand cmd = new SQLiteCommand(query, conn))
                    {
                        if (!isNewRecord) cmd.Parameters.AddWithValue("@id", txtId.Text);
                        cmd.Parameters.AddWithValue("@name", txtItemName.Text.Trim());

                        cmd.ExecuteNonQuery();
                    }
                }

                MessageBox.Show(isNewRecord ? "Предмет успешно добавлен!" : "Название предмета успешно обновлено!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                RefreshTable();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при сохранении предмета: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Удаление предмета
        private void btnDelete_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(txtId.Text)) return;

            var result = MessageBox.Show(
                $"Вы действительно хотите удалить предмет \"{txtItemName.Text}\"?\nВнимание: если этот предмет привязан к учебным планам или оценкам, база данных заблокирует удаление!",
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
                        using (SQLiteCommand cmd = new SQLiteCommand("DELETE FROM Item WHERE Id_item = @id", conn))
                        {
                            cmd.Parameters.AddWithValue("@id", txtId.Text);
                            cmd.ExecuteNonQuery();
                        }
                    }
                    MessageBox.Show("Предмет удален из системы.", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                    RefreshTable();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Не удалось удалить предмет. Возможно, он используется в других таблицах (например, Расписание или Оценки):\n" + ex.Message, "Ошибка зависимостей", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        // Закрытие выпадающей панели
        private void btnClosePanel_Click(object sender, RoutedEventArgs e)
        {
            ActionPanel.Visibility = Visibility.Collapsed;
            dgItems.SelectedIndex = -1;
            ClearForm();
        }

        private void ClearForm()
        {
            txtId.Clear();
            txtItemName.Clear();
        }
    }
}