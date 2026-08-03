using System;
using System.Data;
using System.Data.SQLite;
using System.Windows;
using System.Windows.Controls;

namespace AS_MUZ_UCHET.Pages
{
    public partial class ProgressPage : Page
    {
        private string connectionString = "Data Source=MusicSchool.db;Version=3;";

        public ProgressPage()
        {
            InitializeComponent();
            LoadAllComboBoxes();
            RefreshTable();
        }

        private void dgProgress_AutoGeneratingColumn(object sender, DataGridAutoGeneratingColumnEventArgs e)
        {
            if (e.PropertyName == "Id_progress" || e.PropertyName == "Id_student" ||
                e.PropertyName == "Id_item"     || e.PropertyName == "Id_teacher")
                e.Cancel = true;
        }

        private void LoadAllComboBoxes()
        {
            try
            {
                using (SQLiteConnection conn = new SQLiteConnection(connectionString))
                {
                    conn.Open();
                    using (SQLiteDataAdapter da = new SQLiteDataAdapter("SELECT Id_student, Name_stud FROM Student ORDER BY Name_stud", conn))
                    {
                        DataTable dt = new DataTable(); da.Fill(dt);
                        cmbStudent.SelectedValuePath = "Id_student";
                        cmbStudent.DisplayMemberPath = "Name_stud";
                        cmbStudent.ItemsSource = dt.DefaultView;
                    }
                    using (SQLiteDataAdapter da = new SQLiteDataAdapter("SELECT Id_item, Name_item FROM Item", conn))
                    {
                        DataTable dt = new DataTable(); da.Fill(dt);
                        cmbItem.SelectedValuePath = "Id_item";
                        cmbItem.DisplayMemberPath = "Name_item";
                        cmbItem.ItemsSource = dt.DefaultView;
                    }
                    using (SQLiteDataAdapter da = new SQLiteDataAdapter("SELECT Id_teacher, Name_teacher FROM Teacher ORDER BY Name_teacher", conn))
                    {
                        DataTable dt = new DataTable(); da.Fill(dt);
                        cmbTeacher.SelectedValuePath = "Id_teacher";
                        cmbTeacher.DisplayMemberPath = "Name_teacher";
                        cmbTeacher.ItemsSource = dt.DefaultView;
                    }
                }
            }
            catch (Exception ex) { MessageBox.Show("Ошибка загрузки справочников: " + ex.Message); }
        }

        private void RefreshTable()
        {
            try
            {
                using (SQLiteConnection conn = new SQLiteConnection(connectionString))
                {
                    conn.Open();
                    string query = @"
                        SELECT 
                            p.Id_progress,
                            p.Id_student,
                            p.Id_item,
                            p.Id_teacher,
                            st.Name_stud                            AS 'Студент',
                            it.Name_item                            AS 'Предмет',
                            t.Name_teacher                          AS 'Преподаватель',
                            p.Mark                                  AS 'Оценка',
                            p.Type_mark                             AS 'Тип оценки',
                            p.Year_number                           AS 'Год обучения',
                            strftime('%Y-%m-%d', p.Date_mark)       AS 'Дата выставления'
                        FROM Progress p
                        LEFT JOIN Student st ON p.Id_student = st.Id_student
                        LEFT JOIN Item it    ON p.Id_item    = it.Id_item
                        LEFT JOIN Teacher t  ON p.Id_teacher = t.Id_teacher
                        ORDER BY p.Date_mark DESC";

                    using (SQLiteDataAdapter adapter = new SQLiteDataAdapter(query, conn))
                    {
                        DataTable dt = new DataTable();
                        adapter.Fill(dt);
                        dgProgress.ItemsSource = dt.DefaultView;
                    }
                }
                ActionPanel.Visibility = Visibility.Collapsed;
                ClearForm();
            }
            catch (Exception ex) { MessageBox.Show("Ошибка обновления журнала: " + ex.Message); }
        }

        private void btnOpenAddPanel_Click(object sender, RoutedEventArgs e)
        {
            ClearForm();
            dgProgress.SelectedIndex = -1;
            lblPanelTitle.Text    = "Выставление новой оценки";
            btnSaveAction.Content = "Поставить оценку";
            btnDelete.Visibility  = Visibility.Collapsed;
            ActionPanel.Visibility = Visibility.Visible;
            dpDateMark.SelectedDate = DateTime.Today;
        }

        private void dgProgress_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (dgProgress.SelectedItem is DataRowView row)
            {
                txtId.Text = row["Id_progress"].ToString();
                cmbStudent.SelectedValue = row["Id_student"];
                cmbItem.SelectedValue    = row["Id_item"];
                cmbTeacher.SelectedValue = row["Id_teacher"];

                SelectComboByContent(cmbMark,     row["Оценка"].ToString());
                SelectComboByContent(cmbTypeMark, row["Тип оценки"].ToString());
                SelectComboByContent(cmbYearNumber, row["Год обучения"].ToString());

                if (DateTime.TryParse(row["Дата выставления"].ToString(), out DateTime d))
                    dpDateMark.SelectedDate = d;
                else
                    dpDateMark.SelectedDate = null;

                lblPanelTitle.Text    = "Редактирование оценки в журнале";
                btnSaveAction.Content = "Сохранить изменения";
                btnDelete.Visibility  = Visibility.Visible;
                ActionPanel.Visibility = Visibility.Visible;
            }
        }

        private void SelectComboByContent(ComboBox cmb, string value)
        {
            foreach (ComboBoxItem item in cmb.Items)
                if (item.Content.ToString() == value) { cmb.SelectedItem = item; return; }
        }

        private void btnSaveAction_Click(object sender, RoutedEventArgs e)
        {
            if (cmbStudent.SelectedValue == null || cmbItem.SelectedValue == null ||
                cmbTeacher.SelectedValue == null || cmbMark.SelectedItem == null)
            {
                MessageBox.Show("Выберите студента, предмет, преподавателя и оценку!", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            bool isNewRecord = string.IsNullOrEmpty(txtId.Text);
            int? yearNumber  = null;
            if (cmbYearNumber.SelectedItem is ComboBoxItem yi && int.TryParse(yi.Content.ToString(), out int yn))
                yearNumber = yn;

            try
            {
                using (SQLiteConnection conn = new SQLiteConnection(connectionString))
                {
                    conn.Open();
                    string query = isNewRecord
                        ? @"INSERT INTO Progress (Id_student, Id_item, Mark, Id_teacher, Type_mark, Year_number, Date_mark)
                            VALUES (@studentId, @itemId, @mark, @teacherId, @typeMark, @yearNum, @dateMark)"
                        : @"UPDATE Progress SET
                                Id_student=@studentId, Id_item=@itemId, Mark=@mark,
                                Id_teacher=@teacherId, Type_mark=@typeMark,
                                Year_number=@yearNum, Date_mark=@dateMark
                            WHERE Id_progress=@id";

                    using (SQLiteCommand cmd = new SQLiteCommand(query, conn))
                    {
                        if (!isNewRecord) cmd.Parameters.AddWithValue("@id", txtId.Text);
                        cmd.Parameters.AddWithValue("@studentId", cmbStudent.SelectedValue);
                        cmd.Parameters.AddWithValue("@itemId",    cmbItem.SelectedValue);
                        cmd.Parameters.AddWithValue("@teacherId", cmbTeacher.SelectedValue);
                        cmd.Parameters.AddWithValue("@mark",      Convert.ToInt32(((ComboBoxItem)cmbMark.SelectedItem).Content));
                        cmd.Parameters.AddWithValue("@typeMark",  cmbTypeMark.SelectedItem != null ? (object)((ComboBoxItem)cmbTypeMark.SelectedItem).Content : DBNull.Value);
                        cmd.Parameters.AddWithValue("@yearNum",   yearNumber.HasValue ? (object)yearNumber.Value : DBNull.Value);
                        cmd.Parameters.AddWithValue("@dateMark",  dpDateMark.SelectedDate.HasValue ? (object)dpDateMark.SelectedDate.Value.ToString("yyyy-MM-dd") : DBNull.Value);
                        cmd.ExecuteNonQuery();
                    }
                }
                MessageBox.Show(isNewRecord ? "Оценка выставлена!" : "Запись изменена!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                RefreshTable();
            }
            catch (Exception ex) { MessageBox.Show("Ошибка сохранения: " + ex.Message); }
        }

        private void btnDelete_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(txtId.Text)) return;
            var result = MessageBox.Show("Удалить эту оценку из журнала?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    using (SQLiteConnection conn = new SQLiteConnection(connectionString))
                    {
                        conn.Open();
                        using (SQLiteCommand cmd = new SQLiteCommand("DELETE FROM Progress WHERE Id_progress = @id", conn))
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

        private void btnClosePanel_Click(object sender, RoutedEventArgs e)
        {
            ActionPanel.Visibility = Visibility.Collapsed;
            dgProgress.SelectedIndex = -1;
            ClearForm();
        }

        private void ClearForm()
        {
            txtId.Clear();
            cmbStudent.SelectedIndex    = -1;
            cmbItem.SelectedIndex       = -1;
            cmbTeacher.SelectedIndex    = -1;
            cmbMark.SelectedIndex       = -1;
            cmbTypeMark.SelectedIndex   = -1;
            cmbYearNumber.SelectedIndex = -1;
            dpDateMark.SelectedDate     = null;
        }
    }
}
