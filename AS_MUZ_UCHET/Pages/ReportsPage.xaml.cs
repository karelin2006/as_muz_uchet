using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SQLite;
using System.IO;
using System.Windows;
using System.Windows.Controls;

// Для Excel-экспорта используем NPOI (или ClosedXML).
// Здесь реализован экспорт через ClosedXML — добавить NuGet-пакет ClosedXML.
using ClosedXML.Excel;

namespace AS_MUZ_UCHET.Pages
{
    public partial class ReportsPage : Page
    {
        private readonly string connectionString = "Data Source=MusicSchool.db;Version=3;";

        // Текущая активная вкладка
        private string activeTab = "Stats";

        public ReportsPage()
        {
            InitializeComponent();
            LoadComboBoxes();
            LoadStats();
        }

        // ====================================================
        //  ПЕРЕКЛЮЧЕНИЕ ВКЛАДОК
        // ====================================================

        private void TabButton_Click(object sender, RoutedEventArgs e)
        {
            Button btn = sender as Button;
            if (btn == null) return;

            // Сброс стилей всех кнопок-вкладок
            SetTabButtonStyle(BtnTabStats,    active: false);
            SetTabButtonStyle(BtnTabStudent,  active: false);
            SetTabButtonStyle(BtnTabQuarter,  active: false);

            // Скрыть все вкладки
            TabStats.Visibility   = Visibility.Collapsed;
            TabStudent.Visibility = Visibility.Collapsed;
            TabQuarter.Visibility = Visibility.Collapsed;

            // Показать нужную и загрузить данные
            if (btn.Name == "BtnTabStats")
            {
                activeTab = "Stats";
                TabStats.Visibility = Visibility.Visible;
                SetTabButtonStyle(BtnTabStats, active: true);
                LoadStats();
            }
            else if (btn.Name == "BtnTabStudent")
            {
                activeTab = "Student";
                TabStudent.Visibility = Visibility.Visible;
                SetTabButtonStyle(BtnTabStudent, active: true);
            }
            else if (btn.Name == "BtnTabQuarter")
            {
                activeTab = "Quarter";
                TabQuarter.Visibility = Visibility.Visible;
                SetTabButtonStyle(BtnTabQuarter, active: true);
            }
        }

        private void SetTabButtonStyle(Button btn, bool active)
        {
            if (active)
            {
                btn.Background = new System.Windows.Media.SolidColorBrush(
                    (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#8C7D73"));
                btn.Foreground = System.Windows.Media.Brushes.White;
                btn.BorderThickness = new Thickness(0);
            }
            else
            {
                btn.Background = new System.Windows.Media.SolidColorBrush(
                    (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#FDFBF7"));
                btn.Foreground = new System.Windows.Media.SolidColorBrush(
                    (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#332A24"));
                btn.BorderThickness = new Thickness(1);
            }
        }

        // ====================================================
        //  ЗАГРУЗКА КОМБОБОКСОВ
        // ====================================================

        private void LoadComboBoxes()
        {
            try
            {
                using (SQLiteConnection conn = new SQLiteConnection(connectionString))
                {
                    conn.Open();

                    // Ученики для вкладки "Ведомость ученика"
                    using (SQLiteDataAdapter da = new SQLiteDataAdapter(
                        "SELECT Id_student, Name_stud FROM Student ORDER BY Name_stud", conn))
                    {
                        DataTable dt = new DataTable();
                        da.Fill(dt);
                        cmbStudentReport.SelectedValuePath = "Id_student";
                        cmbStudentReport.DisplayMemberPath = "Name_stud";
                        cmbStudentReport.ItemsSource = dt.DefaultView;
                    }

                    // Ученики для вкладки "Четвертная ведомость" (тот же список)
                    using (SQLiteDataAdapter da = new SQLiteDataAdapter(
                        "SELECT Id_student, Name_stud FROM Student ORDER BY Name_stud", conn))
                    {
                        DataTable dt = new DataTable();
                        da.Fill(dt);
                        cmbQStudent.SelectedValuePath = "Id_student";
                        cmbQStudent.DisplayMemberPath = "Name_stud";
                        cmbQStudent.ItemsSource = dt.DefaultView;
                    }
                }
            }
            catch (Exception ex) { MessageBox.Show("Ошибка загрузки справочников: " + ex.Message); }
        }

        // При выборе ученика — подтягиваем его специальность, план, год обучения, преподавателя
        private void cmbQStudent_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            StudentInfoCard.Visibility = Visibility.Collapsed;
            dgQuarterReport.ItemsSource = null;
            BtnExportQuarter.IsEnabled = false;
            _quarterPreviewTable = null;

            if (cmbQStudent.SelectedValue == null) return;

            try
            {
                using (SQLiteConnection conn = new SQLiteConnection(connectionString))
                {
                    conn.Open();
                    string sql = @"
                        SELECT
                            sp.Name_spec    AS SpecName,
                            ep.Name_plan    AS PlanName,
                            s.Year_admition AS YearAdmit,
                            ep.Count_years  AS CountYears,
                            t.Name_teacher  AS TeacherName,
                            s.Id_spec, s.Id_plan
                        FROM Student s
                        LEFT JOIN Speciality sp      ON sp.Id_spec    = s.Id_spec
                        LEFT JOIN Educational_plan ep ON ep.Id_plan   = s.Id_plan
                        LEFT JOIN Teacher t           ON t.Id_teacher = s.Id_teacher
                        WHERE s.Id_student = @id";

                    using (SQLiteCommand cmd = new SQLiteCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@id", cmbQStudent.SelectedValue);
                        using (SQLiteDataReader r = cmd.ExecuteReader())
                        {
                            if (r.Read())
                            {
                                // Вычисляем текущий год обучения
                                int yearAdmit  = r["YearAdmit"]  != DBNull.Value ? Convert.ToInt32(r["YearAdmit"])  : DateTime.Now.Year;
                                int countYears = r["CountYears"] != DBNull.Value ? Convert.ToInt32(r["CountYears"]) : 1;
                                int currentYear = DateTime.Now.Year - yearAdmit + 1;
                                if (currentYear < 1) currentYear = 1;
                                if (currentYear > countYears) currentYear = countYears;

                                TxtQSpec.Text    = r["SpecName"]?.ToString()    ?? "—";
                                TxtQPlan.Text    = r["PlanName"]?.ToString()    ?? "—";
                                TxtQYear.Text    = currentYear.ToString();
                                TxtQTeacher.Text = r["TeacherName"]?.ToString() ?? "—";

                                StudentInfoCard.Visibility = Visibility.Visible;
                            }
                        }
                    }
                }
            }
            catch (Exception ex) { MessageBox.Show("Ошибка загрузки данных ученика: " + ex.Message); }
        }

        private void cmbStudentReport_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            BtnExportStudent.IsEnabled = false;
            dgStudentReport.ItemsSource = null;
        }

        // ====================================================
        //  ВКЛАДКА 1 — СРЕДНИЕ БАЛЛЫ
        // ====================================================

        private void LoadStats()
        {
            try
            {
                using (SQLiteConnection conn = new SQLiteConnection(connectionString))
                {
                    conn.Open();

                    // По преподавателям
                    string sqlTeachers = @"
                        SELECT
                            t.Name_teacher                          AS 'Преподаватель',
                            COUNT(p.Mark)                           AS 'Кол-во оценок',
                            ROUND(AVG(CAST(p.Mark AS REAL)), 2)     AS 'Средний балл'
                        FROM Teacher t
                        LEFT JOIN Progress p ON p.Id_teacher = t.Id_teacher
                        GROUP BY t.Id_teacher
                        ORDER BY AVG(CAST(p.Mark AS REAL)) DESC";
                    using (SQLiteDataAdapter da = new SQLiteDataAdapter(sqlTeachers, conn))
                    {
                        DataTable dt = new DataTable();
                        da.Fill(dt);
                        dgStatTeachers.ItemsSource = dt.DefaultView;
                    }

                    // По специальностям
                    string sqlSpec = @"
                        SELECT
                            sp.Name_spec                            AS 'Специальность',
                            COUNT(p.Mark)                           AS 'Кол-во оценок',
                            ROUND(AVG(CAST(p.Mark AS REAL)), 2)     AS 'Средний балл'
                        FROM Speciality sp
                        LEFT JOIN Student s  ON s.Id_spec = sp.Id_spec
                        LEFT JOIN Progress p ON p.Id_student = s.Id_student
                        GROUP BY sp.Id_spec
                        ORDER BY AVG(CAST(p.Mark AS REAL)) DESC";
                    using (SQLiteDataAdapter da = new SQLiteDataAdapter(sqlSpec, conn))
                    {
                        DataTable dt = new DataTable();
                        da.Fill(dt);
                        dgStatSpec.ItemsSource = dt.DefaultView;
                    }

                    // По предметам
                    string sqlItems = @"
                        SELECT
                            it.Name_item                            AS 'Предмет',
                            COUNT(p.Mark)                           AS 'Кол-во оценок',
                            ROUND(AVG(CAST(p.Mark AS REAL)), 2)     AS 'Средний балл'
                        FROM Item it
                        LEFT JOIN Progress p ON p.Id_item = it.Id_item
                        GROUP BY it.Id_item
                        ORDER BY AVG(CAST(p.Mark AS REAL)) DESC";
                    using (SQLiteDataAdapter da = new SQLiteDataAdapter(sqlItems, conn))
                    {
                        DataTable dt = new DataTable();
                        da.Fill(dt);
                        dgStatItems.ItemsSource = dt.DefaultView;
                    }
                }
            }
            catch (Exception ex) { MessageBox.Show("Ошибка загрузки статистики: " + ex.Message); }
        }

        // ====================================================
        //  ВКЛАДКА 2 — ВЕДОМОСТЬ УЧЕНИКА
        // ====================================================

        private void BtnBuildStudentReport_Click(object sender, RoutedEventArgs e)
        {
            if (cmbStudentReport.SelectedValue == null)
            {
                MessageBox.Show("Выберите ученика!", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            int studentId = Convert.ToInt32(cmbStudentReport.SelectedValue);

            // Фильтр по году обучения
            string yearFilter = "";
            if (cmbYearReport.SelectedItem is ComboBoxItem yi && yi.Content.ToString() != "Все годы")
                yearFilter = $"AND p.Year_number = {yi.Content}";

            try
            {
                using (SQLiteConnection conn = new SQLiteConnection(connectionString))
                {
                    conn.Open();
                    string sql = $@"
                        SELECT
                            it.Name_item                            AS 'Предмет',
                            t.Name_teacher                          AS 'Преподаватель',
                            p.Mark                                  AS 'Оценка',
                            p.Type_mark                             AS 'Тип оценки',
                            p.Year_number                           AS 'Год обучения',
                            strftime('%d.%m.%Y', p.Date_mark)       AS 'Дата'
                        FROM Progress p
                        JOIN Item it       ON it.Id_item    = p.Id_item
                        JOIN Teacher t     ON t.Id_teacher  = p.Id_teacher
                        WHERE p.Id_student = @studentId
                        {yearFilter}
                        ORDER BY p.Year_number, it.Name_item, p.Date_mark";

                    using (SQLiteDataAdapter da = new SQLiteDataAdapter(sql, conn))
                    {
                        da.SelectCommand.Parameters.AddWithValue("@studentId", studentId);
                        DataTable dt = new DataTable();
                        da.Fill(dt);
                        dgStudentReport.ItemsSource = dt.DefaultView;
                        BtnExportStudent.IsEnabled = dt.Rows.Count > 0;

                        if (dt.Rows.Count == 0)
                            MessageBox.Show("Оценок для выбранного ученика не найдено.", "Информация",
                                            MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
            }
            catch (Exception ex) { MessageBox.Show("Ошибка формирования ведомости: " + ex.Message); }
        }

        private void BtnExportStudent_Click(object sender, RoutedEventArgs e)
        {
            if (cmbStudentReport.SelectedValue == null) return;

            // Имя ученика
            string studentName = (cmbStudentReport.SelectedItem as DataRowView)?
                ["Name_stud"]?.ToString() ?? "Ученик";
            string yearLabel = (cmbYearReport.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "все";

            // Данные из таблицы
            DataView dv = dgStudentReport.ItemsSource as DataView;
            if (dv == null || dv.Count == 0) return;

            try
            {
                using (var wb = new XLWorkbook())
                {
                    var ws = wb.Worksheets.Add("Ведомость");

                    // Шапка
                    ws.Cell(1, 1).Value = $"Индивидуальная ведомость успеваемости";
                    ws.Cell(1, 1).Style.Font.Bold = true;
                    ws.Cell(1, 1).Style.Font.FontSize = 14;
                    ws.Range(1, 1, 1, 6).Merge();

                    ws.Cell(2, 1).Value = $"Ученик: {studentName}";
                    ws.Cell(2, 1).Style.Font.Bold = true;
                    ws.Range(2, 1, 2, 6).Merge();

                    ws.Cell(3, 1).Value = $"Год обучения: {yearLabel}";
                    ws.Range(3, 1, 3, 6).Merge();

                    ws.Cell(4, 1).Value = $"Дата формирования: {DateTime.Now:dd.MM.yyyy}";
                    ws.Range(4, 1, 4, 6).Merge();

                    // Заголовки столбцов
                    int headerRow = 6;
                    DataTable dt = dv.Table;
                    for (int c = 0; c < dt.Columns.Count; c++)
                    {
                        var cell = ws.Cell(headerRow, c + 1);
                        cell.Value = dt.Columns[c].ColumnName;
                        cell.Style.Font.Bold = true;
                        cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#8C7D73");
                        cell.Style.Font.FontColor = XLColor.White;
                        cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                        cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                    }

                    // Данные
                    int dataRow = headerRow + 1;
                    foreach (DataRowView row in dv)
                    {
                        for (int c = 0; c < dt.Columns.Count; c++)
                        {
                            var cell = ws.Cell(dataRow, c + 1);
                            cell.Value = row[c]?.ToString() ?? "";
                            cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                            if (dataRow % 2 == 0)
                                cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#FDFBF7");
                        }
                        dataRow++;
                    }

                    ws.Columns().AdjustToContents();

                    // Сохранение
                    string fileName = $"Ведомость_{SanitizeFileName(studentName)}_{DateTime.Now:yyyy-MM-dd}.xlsx";
                    string path = Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.Desktop), fileName);

                    wb.SaveAs(path);
                    MessageBox.Show($"Ведомость сохранена на Рабочий стол:\n{fileName}",
                                    "Экспорт выполнен", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex) { MessageBox.Show("Ошибка экспорта: " + ex.Message); }
        }

        // ====================================================
        //  ВКЛАДКА 3 — ЧЕТВЕРТНАЯ ВЕДОМОСТЬ (на конкретного ученика)
        // ====================================================

        // Данные последнего сформированного предпросмотра
        private DataTable _quarterPreviewTable = null;
        private string    _quarterLabel        = "";
        private string    _quarterStudentName  = "";
        private string    _quarterTeacherName  = "";
        private string    _quarterQuarter      = "";

        private void BtnBuildQuarter_Click(object sender, RoutedEventArgs e)
        {
            if (cmbQStudent.SelectedValue == null)
            {
                MessageBox.Show("Выберите ученика!", "Внимание",
                                MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            int studentId = Convert.ToInt32(cmbQStudent.SelectedValue);
            string quarter = ((ComboBoxItem)cmbQQuarter.SelectedItem).Content.ToString();
            _quarterQuarter = quarter;

            // Считываем данные ученика напрямую из БД
            int specId = 0, planId = 0, year = 1;
            string specName = "", planName = "", teacherName = "";
            _quarterStudentName = (cmbQStudent.SelectedItem as DataRowView)?["Name_stud"]?.ToString() ?? "";

            try
            {
                using (SQLiteConnection conn = new SQLiteConnection(connectionString))
                {
                    conn.Open();
                    string sqlStudent = @"
                        SELECT s.Id_spec, s.Id_plan, s.Year_admition,
                               ep.Count_years, ep.Name_plan,
                               sp.Name_spec,
                               t.Name_teacher
                        FROM Student s
                        LEFT JOIN Educational_plan ep ON ep.Id_plan   = s.Id_plan
                        LEFT JOIN Speciality sp        ON sp.Id_spec   = s.Id_spec
                        LEFT JOIN Teacher t            ON t.Id_teacher = s.Id_teacher
                        WHERE s.Id_student = @id";

                    using (SQLiteCommand cmd = new SQLiteCommand(sqlStudent, conn))
                    {
                        cmd.Parameters.AddWithValue("@id", studentId);
                        using (SQLiteDataReader r = cmd.ExecuteReader())
                        {
                            if (!r.Read())
                            {
                                MessageBox.Show("Ученик не найден в базе.", "Ошибка",
                                                MessageBoxButton.OK, MessageBoxImage.Warning);
                                return;
                            }
                            specId      = r["Id_spec"]  != DBNull.Value ? Convert.ToInt32(r["Id_spec"])  : 0;
                            planId      = r["Id_plan"]  != DBNull.Value ? Convert.ToInt32(r["Id_plan"])  : 0;
                            specName    = r["Name_spec"]?.ToString()    ?? "—";
                            planName    = r["Name_plan"]?.ToString()    ?? "—";
                            teacherName = r["Name_teacher"]?.ToString() ?? "—";
                            _quarterTeacherName = teacherName;

                            int yearAdmit  = r["Year_admition"] != DBNull.Value ? Convert.ToInt32(r["Year_admition"]) : DateTime.Now.Year;
                            int countYears = r["Count_years"]   != DBNull.Value ? Convert.ToInt32(r["Count_years"])   : 1;
                            year = DateTime.Now.Year - yearAdmit + 1;
                            if (year < 1) year = 1;
                            if (year > countYears) year = countYears;
                        }
                    }
                }
            }
            catch (Exception ex) { MessageBox.Show("Ошибка загрузки данных ученика: " + ex.Message); return; }

            if (specId == 0 || planId == 0)
            {
                MessageBox.Show("У ученика не задана специальность или учебный план.", "Внимание",
                                MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            _quarterLabel = $"{_quarterStudentName}  |  {specName}  |  {planName}  |  {year} год обучения  |  {quarter} четверть";

            try
            {
                List<string> subjects = new List<string>();

                using (SQLiteConnection conn = new SQLiteConnection(connectionString))
                {
                    conn.Open();

                    // Предметы из учебного плана по специальности и году обучения
                    string sqlSubjects = @"
                        SELECT DISTINCT it.Name_item
                        FROM Plan_Speciality_Item psi
                        JOIN Item it ON it.Id_item = psi.Id_item
                        WHERE psi.Id_plan = @planId
                          AND psi.Id_spec = @specId
                          AND psi.Year_number = @year
                        ORDER BY it.Name_item";

                    using (SQLiteCommand cmd = new SQLiteCommand(sqlSubjects, conn))
                    {
                        cmd.Parameters.AddWithValue("@planId", planId);
                        cmd.Parameters.AddWithValue("@specId", specId);
                        cmd.Parameters.AddWithValue("@year", year);
                        using (SQLiteDataReader r = cmd.ExecuteReader())
                            while (r.Read()) subjects.Add(r.GetString(0));
                    }
                }

                if (subjects.Count == 0)
                {
                    MessageBox.Show("Предметы для данного ученика не найдены в учебном плане.\n" +
                                    "Проверьте, что в плане есть предметы для специальности и года обучения.",
                                    "Нет данных", MessageBoxButton.OK, MessageBoxImage.Warning);
                    BtnExportQuarter.IsEnabled = false;
                    return;
                }

                // Строим таблицу: одна строка — один ученик, столбцы — предметы (пустые для оценок)
                DataTable dt = new DataTable();
                dt.Columns.Add("ФИО ученика", typeof(string));
                foreach (string subj in subjects)
                    dt.Columns.Add(subj, typeof(string));
                dt.Columns.Add("Итог за четверть", typeof(string));

                DataRow row = dt.NewRow();
                row["ФИО ученика"] = _quarterStudentName;
                foreach (string subj in subjects) row[subj] = "";
                row["Итог за четверть"] = "";
                dt.Rows.Add(row);

                _quarterPreviewTable = dt;
                dgQuarterReport.ItemsSource = dt.DefaultView;
                BtnExportQuarter.IsEnabled = true;
            }
            catch (Exception ex) { MessageBox.Show("Ошибка формирования ведомости: " + ex.Message); }
        }

        private void BtnExportQuarter_Click(object sender, RoutedEventArgs e)
        {
            if (_quarterPreviewTable == null) return;

            try
            {
                using (var wb = new XLWorkbook())
                {
                    var ws = wb.Worksheets.Add("Четвертная ведомость");

                    // ---- Шапка документа ----
                    ws.Cell(1, 1).Value = "ЧЕТВЕРТНАЯ ВЕДОМОСТЬ УСПЕВАЕМОСТИ";
                    ws.Cell(1, 1).Style.Font.Bold = true;
                    ws.Cell(1, 1).Style.Font.FontSize = 14;
                    ws.Cell(1, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    int totalCols = _quarterPreviewTable.Columns.Count;
                    ws.Range(1, 1, 1, totalCols).Merge();

                    ws.Cell(2, 1).Value = _quarterLabel;
                    ws.Cell(2, 1).Style.Font.Bold = true;
                    ws.Cell(2, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    ws.Range(2, 1, 2, totalCols).Merge();

                    ws.Cell(3, 1).Value = $"Преподаватель: {_quarterTeacherName}";
                    ws.Range(3, 1, 3, totalCols).Merge();

                    ws.Cell(4, 1).Value = $"Дата формирования: {DateTime.Now:dd.MM.yyyy}";
                    ws.Range(4, 1, 4, totalCols).Merge();

                    // ---- Заголовки столбцов ----
                    int headerRow = 6;
                    for (int c = 0; c < _quarterPreviewTable.Columns.Count; c++)
                    {
                        var cell = ws.Cell(headerRow, c + 1);
                        cell.Value = _quarterPreviewTable.Columns[c].ColumnName;
                        cell.Style.Font.Bold = true;
                        cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#8C7D73");
                        cell.Style.Font.FontColor = XLColor.White;
                        cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                        cell.Style.Alignment.WrapText = true;
                        cell.Style.Border.OutsideBorder = XLBorderStyleValues.Medium;
                    }

                    // ---- Строки данных (пустые ячейки для ручного заполнения) ----
                    int dataRow = headerRow + 1;
                    foreach (DataRow row in _quarterPreviewTable.Rows)
                    {
                        for (int c = 0; c < _quarterPreviewTable.Columns.Count; c++)
                        {
                            var cell = ws.Cell(dataRow, c + 1);
                            cell.Value = row[c]?.ToString() ?? "";
                            cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                            cell.Style.Alignment.Horizontal = c == 0
                                ? XLAlignmentHorizontalValues.Left
                                : XLAlignmentHorizontalValues.Center;
                        }
                        dataRow++;
                    }

                    // ---- Строка подписей ----
                    dataRow += 2;
                    ws.Cell(dataRow,     1).Value = $"Преподаватель: {_quarterTeacherName}   Подпись: _______________";
                    ws.Cell(dataRow + 1, 1).Value = "Дата: ___________________________";

                    // ---- Ширина столбцов ----
                    ws.Column(1).Width = 35;  // ФИО ученика
                    for (int c = 2; c <= totalCols; c++)
                        ws.Column(c).Width = 14;

                    // Названия предметов — вертикально (кроме первого и последнего столбцов)
                    ws.Row(headerRow).Height = 90;
                    for (int c = 2; c < totalCols; c++)
                        ws.Cell(headerRow, c).Style.Alignment.TextRotation = 90;

                    // ---- Сохранение ----
                    string safe = SanitizeFileName(_quarterStudentName);
                    string fileName = $"Четвертная_ведомость_{safe}_{_quarterQuarter}четверть_{DateTime.Now:yyyy-MM-dd}.xlsx";
                    string path = Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.Desktop), fileName);

                    wb.SaveAs(path);
                    MessageBox.Show($"Ведомость сохранена на Рабочий стол:\n{fileName}",
                                    "Экспорт выполнен", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex) { MessageBox.Show("Ошибка экспорта: " + ex.Message); }
        }

        // ====================================================
        //  ВСПОМОГАТЕЛЬНЫЕ МЕТОДЫ
        // ====================================================

        private static string SanitizeFileName(string name)
        {
            foreach (char c in Path.GetInvalidFileNameChars())
                name = name.Replace(c, '_');
            return name;
        }
    }
}
