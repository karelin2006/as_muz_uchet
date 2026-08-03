using System;
using System.Data;
using System.Data.SQLite;
using System.Windows;
using System.Windows.Controls;

namespace AS_MUZ_UCHET.Pages
{
    public partial class TeachersPage : Page
    {
        private string connectionString = "Data Source=MusicSchool.db;Version=3;";

        public TeachersPage()
        {
            InitializeComponent();
            LoadComboBox();
            RefreshTable();
        }

        private void dgTeachers_AutoGeneratingColumn(object sender, DataGridAutoGeneratingColumnEventArgs e)
        {
            if (e.PropertyName == "Id_teacher")
            {
                e.Cancel = true;
            }
        }

        // Загрузка специальностей из базы
        private void LoadComboBox()
        {
            try
            {
                using (SQLiteConnection conn = new SQLiteConnection(connectionString))
                {
                    conn.Open();
                    using (SQLiteDataAdapter da = new SQLiteDataAdapter("SELECT Id_spec, Name_spec FROM Speciality", conn))
                    {
                        DataTable dt = new DataTable();
                        da.Fill(dt);

                        cmbSpeciality.SelectedValuePath = "Id_spec";
                        cmbSpeciality.DisplayMemberPath = "Name_spec";
                        cmbSpeciality.ItemsSource = dt.DefaultView;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки специальностей: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Вывод данных (strftime убирает часы и минуты из даты)
        private void RefreshTable()
        {
            try
            {
                using (SQLiteConnection conn = new SQLiteConnection(connectionString))
                {
                    conn.Open();
                    string query = @"
                        SELECT 
                            t.Id_teacher, 
                            t.Name_teacher AS 'ФИО Преподавателя', 
                            sp.Name_spec AS 'Специальность', 
                            t.Gender AS 'Пол', 
                            strftime('%Y-%m-%d', t.Date_birth) AS 'Дата рождения', 
                            t.Qualification AS 'Квалификация', 
                            t.Contact_teacher AS 'Контакты' 
                        FROM Teacher t
                        LEFT JOIN Speciality sp ON t.Id_spec = sp.Id_spec";

                    using (SQLiteDataAdapter adapter = new SQLiteDataAdapter(query, conn))
                    {
                        DataTable dt = new DataTable();
                        adapter.Fill(dt);
                        dgTeachers.ItemsSource = dt.DefaultView;
                    }
                }

                ActionPanel.Visibility = Visibility.Collapsed;
                ClearForm();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при обновлении таблицы: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnOpenAddPanel_Click(object sender, RoutedEventArgs e)
        {
            ClearForm();
            dgTeachers.SelectedIndex = -1;
            lblPanelTitle.Text = "Добавление нового преподавателя";
            btnSaveAction.Content = "Добавить в базу данных";
            btnDelete.Visibility = Visibility.Collapsed;
            ActionPanel.Visibility = Visibility.Visible;
        }

        // Клик на строку — переносим данные в панель управления
        private void dgTeachers_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (dgTeachers.SelectedItem is DataRowView row)
            {
                txtId.Text = row["Id_teacher"].ToString();
                txtTeacherName.Text = row["ФИО Преподавателя"].ToString();
                txtTeacherContact.Text = row["Контакты"].ToString();

                // Привязка специальности
                cmbSpeciality.Text = row["Специальность"].ToString();

                // Выбор Пола в ComboBox
                cmbGender.SelectedIndex = -1;
                string genderText = row["Пол"].ToString();
                foreach (ComboBoxItem item in cmbGender.Items)
                {
                    if (item.Content.ToString() == genderText)
                    {
                        cmbGender.SelectedItem = item;
                        break;
                    }
                }

                // Выбор Квалификации в ComboBox
                cmbQualification.SelectedIndex = -1;
                string qualifText = row["Квалификация"].ToString();
                foreach (ComboBoxItem item in cmbQualification.Items)
                {
                    if (item.Content.ToString() == qualifText)
                    {
                        cmbQualification.SelectedItem = item;
                        break;
                    }
                }

                // Выбор Даты рождения
                if (DateTime.TryParse(row["Дата рождения"].ToString(), out DateTime birthDate))
                {
                    dpDateBirth.SelectedDate = birthDate;
                }
                else
                {
                    dpDateBirth.SelectedDate = null;
                }

                lblPanelTitle.Text = "Редактирование данных преподавателя";
                btnSaveAction.Content = "Сохранить изменения";
                btnDelete.Visibility = Visibility.Visible;
                ActionPanel.Visibility = Visibility.Visible;
            }
        }

        // Сохранение изменений
        private void btnSaveAction_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtTeacherName.Text))
            {
                MessageBox.Show("Пожалуйста, заполните ФИО преподавателя!", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            bool isNewRecord = string.IsNullOrEmpty(txtId.Text);

            try
            {
                using (SQLiteConnection conn = new SQLiteConnection(connectionString))
                {
                    conn.Open();
                    string query = isNewRecord
                        ? @"INSERT INTO Teacher (Name_teacher, Id_spec, Gender, Date_birth, Qualification, Contact_teacher) 
                            VALUES (@name, @specId, @gender, @birth, @qualification, @contact)"
                        : @"UPDATE Teacher SET 
                                Name_teacher = @name, 
                                Id_spec = @specId, 
                                Gender = @gender, 
                                Date_birth = @birth, 
                                Qualification = @qualification, 
                                Contact_teacher = @contact 
                            WHERE Id_teacher = @id";

                    using (SQLiteCommand cmd = new SQLiteCommand(query, conn))
                    {
                        if (!isNewRecord) cmd.Parameters.AddWithValue("@id", txtId.Text);

                        cmd.Parameters.AddWithValue("@name", txtTeacherName.Text.Trim());
                        cmd.Parameters.AddWithValue("@specId", cmbSpeciality.SelectedValue ?? DBNull.Value);

                        // Вытаскиваем текст из выбранного ComboBoxItem (Пол)
                        cmd.Parameters.AddWithValue("@gender", cmbGender.SelectedItem != null
                            ? (object)((ComboBoxItem)cmbGender.SelectedItem).Content.ToString()
                            : DBNull.Value);

                        // Запись даты без времени (ISO формат)
                        cmd.Parameters.AddWithValue("@birth", dpDateBirth.SelectedDate.HasValue
                            ? (object)dpDateBirth.SelectedDate.Value.ToString("yyyy-MM-dd")
                            : DBNull.Value);

                        // Вытаскиваем текст из выбранного ComboBoxItem (Квалификация)
                        cmd.Parameters.AddWithValue("@qualification", cmbQualification.SelectedItem != null
                            ? (object)((ComboBoxItem)cmbQualification.SelectedItem).Content.ToString()
                            : DBNull.Value);

                        cmd.Parameters.AddWithValue("@contact", string.IsNullOrWhiteSpace(txtTeacherContact.Text) ? DBNull.Value : (object)txtTeacherContact.Text.Trim());

                        cmd.ExecuteNonQuery();
                    }
                }

                MessageBox.Show(isNewRecord ? "Преподаватель успешно добавлен!" : "Данные успешно обновлены!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                RefreshTable();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка сохранения данных: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnDelete_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(txtId.Text)) return;

            var result = MessageBox.Show(
                $"Вы действительно хотите удалить преподавателя \"{txtTeacherName.Text}\"?\nВнимание: если к нему привязаны студенты, это вызовет системную ошибку!",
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
                        using (SQLiteCommand cmd = new SQLiteCommand("DELETE FROM Teacher WHERE Id_teacher = @id", conn))
                        {
                            cmd.Parameters.AddWithValue("@id", txtId.Text);
                            cmd.ExecuteNonQuery();
                        }
                    }
                    MessageBox.Show("Преподаватель удален.", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                    RefreshTable();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Не удалось удалить преподавателя (скорее всего, за ним закреплены студенты): " + ex.Message, "Ошибка ссылки", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void btnClosePanel_Click(object sender, RoutedEventArgs e)
        {
            ActionPanel.Visibility = Visibility.Collapsed;
            dgTeachers.SelectedIndex = -1;
            ClearForm();
        }

        private void ClearForm()
        {
            txtId.Clear();
            txtTeacherName.Clear();
            txtTeacherContact.Clear();
            cmbGender.SelectedIndex = -1;
            cmbQualification.SelectedIndex = -1;
            dpDateBirth.SelectedDate = null;
            cmbSpeciality.SelectedIndex = -1;
        }
    }
}