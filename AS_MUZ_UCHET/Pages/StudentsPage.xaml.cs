using System;
using System.Data;
using System.Data.SQLite;
using System.Windows;
using System.Windows.Controls;

namespace AS_MUZ_UCHET.Pages
{
    public partial class StudentsPage : Page
    {
        private string connectionString = "Data Source=MusicSchool.db;Version=3;";

        public StudentsPage()
        {
            InitializeComponent();
            LoadComboBoxes();
            RefreshTable();
        }

        private void dgStudents_AutoGeneratingColumn(object sender, DataGridAutoGeneratingColumnEventArgs e)
        {
            if (e.PropertyName == "Id_student")
                e.Cancel = true;
        }

        private void LoadComboBoxes()
        {
            try
            {
                using (SQLiteConnection conn = new SQLiteConnection(connectionString))
                {
                    conn.Open();
                    using (SQLiteDataAdapter da = new SQLiteDataAdapter("SELECT Id_teacher, Name_teacher FROM Teacher", conn))
                    {
                        DataTable dt = new DataTable(); da.Fill(dt);
                        cmbTeacher.SelectedValuePath = "Id_teacher";
                        cmbTeacher.DisplayMemberPath = "Name_teacher";
                        cmbTeacher.ItemsSource = dt.DefaultView;
                    }
                    using (SQLiteDataAdapter da = new SQLiteDataAdapter("SELECT Id_spec, Name_spec FROM Speciality", conn))
                    {
                        DataTable dt = new DataTable(); da.Fill(dt);
                        // Заполнение основного комбобокса формы редактирования
                        cmbSpeciality.SelectedValuePath = "Id_spec";
                        cmbSpeciality.DisplayMemberPath = "Name_spec";
                        cmbSpeciality.ItemsSource = dt.DefaultView;

                        // Заполнение комбобокса для ФИЛЬТРАЦИИ (поиск по инструменту)
                        cmbSearchSpeciality.SelectedValuePath = "Id_spec";
                        cmbSearchSpeciality.DisplayMemberPath = "Name_spec";
                        cmbSearchSpeciality.ItemsSource = dt.DefaultView;
                    }
                    using (SQLiteDataAdapter da = new SQLiteDataAdapter("SELECT Id_plan, Name_plan FROM Educational_plan", conn))
                    {
                        DataTable dt = new DataTable(); da.Fill(dt);
                        cmbPlan.SelectedValuePath = "Id_plan";
                        cmbPlan.DisplayMemberPath = "Name_plan";
                        cmbPlan.ItemsSource = dt.DefaultView;
                    }
                }
            }
            catch (Exception ex) { MessageBox.Show("Ошибка выпадающих списков: " + ex.Message); }
        }

        // МЕТОД ОБНОВЛЕНИЯ И МНОГОКРИТЕРИАЛЬНОЙ ФИЛЬТРАЦИИ
        private void RefreshTable()
        {
            // Жесткая подстраховка: если DataGrid или ключевые фильтры еще не созданы в XAML,
            // выходим из метода, чтобы не спровоцировать NullReferenceException
            if (dgStudents == null || txtSearchName == null || cmbSearchClass == null || txtSearchAge == null || cmbSearchSpeciality == null)
                return;

            try
            {
                using (SQLiteConnection conn = new SQLiteConnection(connectionString))
                {
                    conn.Open();

                    // Базовый SQL-запрос
                    string query = @"
                        SELECT 
                            s.Id_student,
                            s.Name_stud          AS 'ФИО Студента',
                            s.Date_birth         AS 'Дата рождения',
                            (strftime('%Y', 'now') - strftime('%Y', s.Date_birth)) - (strftime('%m-%d', 'now') < strftime('%m-%d', s.Date_birth)) AS 'Возраст',
                            (strftime('%Y', 'now') - s.Year_admition + 1) AS 'Класс обучения',
                            t.Name_teacher       AS 'Преподаватель',
                            sp.Name_spec         AS 'Специальность',
                            p.Name_plan          AS 'Учебный план',
                            s.Contact_student    AS 'Телефон студента',
                            s.Year_admition      AS 'Год поступления',
                            s.Year_issue         AS 'Год выпуска',
                            s.Status             AS 'Статус',
                            s.Name_parent        AS 'ФИО Родителя',
                            s.Contact_parent     AS 'Телефон родителя'
                        FROM Student s
                        LEFT JOIN Teacher t          ON s.Id_teacher = t.Id_teacher
                        LEFT JOIN Speciality sp      ON s.Id_spec    = sp.Id_spec
                        LEFT JOIN Educational_plan p ON s.Id_plan    = p.Id_plan
                        WHERE 1=1 ";

                    SQLiteCommand cmd = new SQLiteCommand(query, conn);

                    // 1. Фильтр по Фамилии (Частичное совпадение)
                    if (!string.IsNullOrWhiteSpace(txtSearchName.Text))
                    {
                        cmd.CommandText += " AND s.Name_stud LIKE @name";
                        cmd.Parameters.AddWithValue("@name", "%" + txtSearchName.Text.Trim() + "%");
                    }

                    // 2. Фильтр по Классу обучения
                    if (cmbSearchClass.SelectedIndex > 0)
                    {
                        int selectedClass = cmbSearchClass.SelectedIndex;
                        cmd.CommandText += " AND (strftime('%Y', 'now') - s.Year_admition + 1) = @class";
                        cmd.Parameters.AddWithValue("@class", selectedClass);
                    }

                    // 3. Фильтр по Возрасту
                    if (!string.IsNullOrWhiteSpace(txtSearchAge.Text))
                    {
                        if (int.TryParse(txtSearchAge.Text.Trim(), out int age))
                        {
                            cmd.CommandText += " AND ((strftime('%Y', 'now') - strftime('%Y', s.Date_birth)) - (strftime('%m-%d', 'now') < strftime('%m-%d', s.Date_birth))) = @age";
                            cmd.Parameters.AddWithValue("@age", age);
                        }
                    }

                    // 4. Фильтр по Специальности
                    if (cmbSearchSpeciality.SelectedValue != null)
                    {
                        cmd.CommandText += " AND s.Id_spec = @specId";
                        cmd.Parameters.AddWithValue("@specId", cmbSearchSpeciality.SelectedValue);
                    }

                    using (SQLiteDataAdapter adapter = new SQLiteDataAdapter(cmd))
                    {
                        DataTable dt = new DataTable();
                        adapter.Fill(dt);
                        dgStudents.ItemsSource = dt.DefaultView;
                    }
                }

                if (ActionPanel != null) ActionPanel.Visibility = Visibility.Collapsed;
                ClearForm();
            }
            catch (Exception ex) { MessageBox.Show("Ошибка обновления таблицы: " + ex.Message); }
        }

        // ОБРАБОТЧИКИ СОБЫТИЙ ИЗМЕНЕНИЯ КРИТЕРИЕВ ПОИСКА С ЗАЩИТОЙ ОТ ПРЕЖДЕВРЕМЕННОГО ВЫЗОВА
        private void txtSearchName_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!this.IsLoaded) return;
            RefreshTable();
        }

        private void cmbSearchClass_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!this.IsLoaded) return;
            RefreshTable();
        }

        private void txtSearchAge_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!this.IsLoaded) return;
            RefreshTable();
        }

        private void cmbSearchSpeciality_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!this.IsLoaded) return;
            RefreshTable();
        }

        private void btnResetSearch_Click(object sender, RoutedEventArgs e)
        {
            txtSearchName.Clear();
            cmbSearchClass.SelectedIndex = 0;
            txtSearchAge.Clear();
            cmbSearchSpeciality.SelectedIndex = -1;
            RefreshTable();
        }

        private void dgStudents_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (dgStudents.SelectedItem is DataRowView row)
            {
                txtId.Text = row["Id_student"].ToString();
                txtLastName.Text = row["ФИО Студента"].ToString();
                txtPhone.Text = row["Телефон студента"].ToString();
                txtYearAdmit.Text = row["Год поступления"].ToString();
                txtYearIssue.Text = row["Год выпуска"].ToString();
                txtParentName.Text = row["ФИО Родителя"].ToString();
                txtParentPhone.Text = row["Телефон родителя"].ToString();

                if (DateTime.TryParse(row["Дата рождения"].ToString(), out DateTime birthDate))
                    dpDateBirth.SelectedDate = birthDate;
                else
                    dpDateBirth.SelectedDate = null;

                cmbTeacher.Text = row["Преподаватель"].ToString();
                cmbSpeciality.Text = row["Специальность"].ToString();
                cmbPlan.Text = row["Учебный план"].ToString();

                string status = row["Статус"].ToString();
                foreach (ComboBoxItem item in cmbStatus.Items)
                {
                    if (item.Content.ToString() == status)
                    {
                        cmbStatus.SelectedItem = item;
                        break;
                    }
                }

                lblPanelTitle.Text = "Редактирование данных студента";
                btnSaveAction.Content = "Сохранить изменения";
                btnDelete.Visibility = Visibility.Visible;
                ActionPanel.Visibility = Visibility.Visible;
            }
        }

        private void cmbPlan_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!this.IsLoaded) return;
            CalculateYearIssue();
        }

        private void txtYearAdmit_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!this.IsLoaded) return;
            CalculateYearIssue();
        }

        private void CalculateYearIssue()
        {
            if (txtYearAdmit == null || txtYearIssue == null || cmbPlan == null) return;
            if (!int.TryParse(txtYearAdmit.Text.Trim(), out int yearAdmit)) { txtYearIssue.Clear(); return; }
            if (cmbPlan.SelectedValue == null) { txtYearIssue.Clear(); return; }
            try
            {
                using (SQLiteConnection conn = new SQLiteConnection(connectionString))
                {
                    conn.Open();
                    using (SQLiteCommand cmd = new SQLiteCommand("SELECT Count_years FROM Educational_plan WHERE Id_plan = @planId", conn))
                    {
                        cmd.Parameters.AddWithValue("@planId", cmbPlan.SelectedValue);
                        object result = cmd.ExecuteScalar();
                        if (result != null && result != DBNull.Value)
                            txtYearIssue.Text = (yearAdmit + Convert.ToInt32(result)).ToString();
                    }
                }
            }
            catch (Exception ex) { System.Diagnostics.Debug.WriteLine("Ошибка авторасчета: " + ex.Message); }
        }

        private void btnSaveAction_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtLastName.Text))
            {
                MessageBox.Show("Заполните поле ФИО студента!", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            bool isNewRecord = string.IsNullOrEmpty(txtId.Text);
            string status = cmbStatus.SelectedItem is ComboBoxItem si ? si.Content.ToString() : "Обучается";

            try
            {
                using (SQLiteConnection conn = new SQLiteConnection(connectionString))
                {
                    conn.Open();
                    string query = isNewRecord
                        ? @"INSERT INTO Student 
                                (Name_stud, Date_birth, Id_teacher, Id_spec, Id_plan, Contact_student,
                                 Year_admition, Year_issue, Name_parent, Contact_parent, Status) 
                            VALUES 
                                (@name, @birth, @teacherId, @specId, @planId, @phone,
                                 @yearAdmit, @yearIssue, @parentName, @parentPhone, @status)"
                        : @"UPDATE Student SET 
                                Name_stud=@name, Date_birth=@birth, Id_teacher=@teacherId,
                                Id_spec=@specId, Id_plan=@planId, Contact_student=@phone,
                                Year_admition=@yearAdmit, Year_issue=@yearIssue,
                                Name_parent=@parentName, Contact_parent=@parentPhone, Status=@status
                            WHERE Id_student=@id";

                    using (SQLiteCommand cmd = new SQLiteCommand(query, conn))
                    {
                        if (!isNewRecord) cmd.Parameters.AddWithValue("@id", txtId.Text);
                        cmd.Parameters.AddWithValue("@name", txtLastName.Text.Trim());
                        cmd.Parameters.AddWithValue("@birth", dpDateBirth.SelectedDate.HasValue ? (object)dpDateBirth.SelectedDate.Value.ToString("yyyy-MM-dd") : DBNull.Value);
                        cmd.Parameters.AddWithValue("@teacherId", cmbTeacher.SelectedValue ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@specId", cmbSpeciality.SelectedValue ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@planId", cmbPlan.SelectedValue ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@phone", string.IsNullOrWhiteSpace(txtPhone.Text) ? DBNull.Value : (object)txtPhone.Text.Trim());
                        cmd.Parameters.AddWithValue("@yearAdmit", string.IsNullOrWhiteSpace(txtYearAdmit.Text) ? DBNull.Value : (object)txtYearAdmit.Text.Trim());
                        cmd.Parameters.AddWithValue("@yearIssue", string.IsNullOrWhiteSpace(txtYearIssue.Text) ? DBNull.Value : (object)txtYearIssue.Text.Trim());
                        cmd.Parameters.AddWithValue("@parentName", string.IsNullOrWhiteSpace(txtParentName.Text) ? DBNull.Value : (object)txtParentName.Text.Trim());
                        cmd.Parameters.AddWithValue("@parentPhone", string.IsNullOrWhiteSpace(txtParentPhone.Text) ? DBNull.Value : (object)txtParentPhone.Text.Trim());
                        cmd.Parameters.AddWithValue("@status", status);
                        cmd.ExecuteNonQuery();
                    }
                }
                MessageBox.Show(isNewRecord ? "Студент добавлен!" : "Данные изменены!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                RefreshTable();
            }
            catch (Exception ex) { MessageBox.Show("Ошибка сохранения: " + ex.Message); }
        }

        private void btnDelete_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(txtId.Text)) return;
            var result = MessageBox.Show($"Удалить студента \"{txtLastName.Text}\"?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    using (SQLiteConnection conn = new SQLiteConnection(connectionString))
                    {
                        conn.Open();
                        using (SQLiteCommand cmd = new SQLiteCommand("DELETE FROM Student WHERE Id_student = @id", conn))
                        {
                            cmd.Parameters.AddWithValue("@id", txtId.Text);
                            cmd.ExecuteNonQuery();
                        }
                    }
                    RefreshTable();
                }
                catch (Exception ex) { MessageBox.Show("Ошибка удаления: " + ex.Message); }
            }
        }

        private void btnOpenAddPanel_Click(object sender, RoutedEventArgs e)
        {
            ClearForm();
            dgStudents.SelectedIndex = -1;
            lblPanelTitle.Text = "Добавление нового студента";
            btnSaveAction.Content = "Добавить в базу данных";
            btnDelete.Visibility = Visibility.Collapsed;
            ActionPanel.Visibility = Visibility.Visible;
            cmbStatus.SelectedIndex = 0;
        }

        private void btnClosePanel_Click(object sender, RoutedEventArgs e)
        {
            ActionPanel.Visibility = Visibility.Collapsed;
            dgStudents.SelectedIndex = -1;
            ClearForm();
        }

        private void ClearForm()
        {
            if (txtId == null) return; // Страховка на случай вызова до инициализации элементов
            txtId.Clear(); txtLastName.Clear(); txtPhone.Clear();
            txtYearAdmit.Clear(); txtYearIssue.Clear();
            txtParentName.Clear(); txtParentPhone.Clear();
            dpDateBirth.SelectedDate = null;
            cmbTeacher.SelectedIndex = -1;
            cmbSpeciality.SelectedIndex = -1;
            cmbPlan.SelectedIndex = -1;
            cmbStatus.SelectedIndex = -1;
        }
    }
}