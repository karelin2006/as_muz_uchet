using System;
using System.Data;
using System.Data.SQLite;
using System.Windows;
using System.Windows.Controls;

namespace AS_MUZ_UCHET.Pages
{
    public partial class PlansPage : Page
    {
        private string connectionString = "Data Source=MusicSchool.db;Version=3;";
        private int? selectedPlanId = null;

        public PlansPage()
        {
            InitializeComponent();
            LoadSubjectComboBoxes();
            RefreshPlans();
        }

        // ===================== ПЛАНЫ =====================

        private void dgPlans_AutoGeneratingColumn(object sender, DataGridAutoGeneratingColumnEventArgs e)
        {
            if (e.PropertyName == "Id_plan") e.Cancel = true;
        }

        private void RefreshPlans()
        {
            try
            {
                using (SQLiteConnection conn = new SQLiteConnection(connectionString))
                {
                    conn.Open();
                    string query = @"
                        SELECT 
                            Id_plan,
                            Name_plan       AS 'Название плана',
                            Count_years     AS 'Срок обучения (лет)'
                        FROM Educational_plan
                        ORDER BY Id_plan";
                    using (SQLiteDataAdapter adapter = new SQLiteDataAdapter(query, conn))
                    {
                        DataTable dt = new DataTable();
                        adapter.Fill(dt);
                        dgPlans.ItemsSource = dt.DefaultView;
                    }
                }
                PlanPanel.Visibility = Visibility.Collapsed;
                ClearPlanForm();
            }
            catch (Exception ex) { MessageBox.Show("Ошибка загрузки планов: " + ex.Message); }
        }

        private void dgPlans_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (dgPlans.SelectedItem is DataRowView row)
            {
                selectedPlanId = Convert.ToInt32(row["Id_plan"]);

                // Заполняем форму редактирования плана
                txtPlanId.Text     = selectedPlanId.ToString();
                txtPlanName.Text   = row["Название плана"].ToString();
                txtCountYears.Text = row["Срок обучения (лет)"].ToString();
                lblPlanTitle.Text  = "Редактирование плана";
                btnDeletePlan.Visibility = Visibility.Visible;
                PlanPanel.Visibility = Visibility.Visible;

                // Обновляем таблицу предметов и разблокируем кнопку
                lblSubjectsTitle.Text = $"Предметы плана: {row["Название плана"]}";
                btnOpenSubjectPanel.IsEnabled = true;
                SubjectPanel.Visibility = Visibility.Collapsed;
                RefreshSubjects();
            }
        }

        private void btnOpenPlanPanel_Click(object sender, RoutedEventArgs e)
        {
            dgPlans.SelectedIndex = -1;
            selectedPlanId = null;
            ClearPlanForm();
            lblPlanTitle.Text = "Добавление нового плана";
            btnDeletePlan.Visibility = Visibility.Collapsed;
            PlanPanel.Visibility = Visibility.Visible;
        }

        private void btnSavePlan_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtPlanName.Text))
            {
                MessageBox.Show("Введите название плана!", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (!int.TryParse(txtCountYears.Text.Trim(), out int years))
            {
                MessageBox.Show("Срок обучения должен быть числом!", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            bool isNew = string.IsNullOrEmpty(txtPlanId.Text);
            try
            {
                using (SQLiteConnection conn = new SQLiteConnection(connectionString))
                {
                    conn.Open();
                    string query = isNew
                        ? "INSERT INTO Educational_plan (Name_plan, Count_years) VALUES (@name, @years)"
                        : "UPDATE Educational_plan SET Name_plan=@name, Count_years=@years WHERE Id_plan=@id";
                    using (SQLiteCommand cmd = new SQLiteCommand(query, conn))
                    {
                        if (!isNew) cmd.Parameters.AddWithValue("@id", txtPlanId.Text);
                        cmd.Parameters.AddWithValue("@name",  txtPlanName.Text.Trim());
                        cmd.Parameters.AddWithValue("@years", years);
                        cmd.ExecuteNonQuery();
                    }
                }
                MessageBox.Show(isNew ? "План добавлен!" : "План обновлён!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                RefreshPlans();
            }
            catch (Exception ex) { MessageBox.Show("Ошибка сохранения: " + ex.Message); }
        }

        private void btnDeletePlan_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(txtPlanId.Text)) return;
            var res = MessageBox.Show($"Удалить план \"{txtPlanName.Text}\"?\nВсе предметы этого плана тоже будут удалены.",
                "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (res == MessageBoxResult.Yes)
            {
                try
                {
                    using (SQLiteConnection conn = new SQLiteConnection(connectionString))
                    {
                        conn.Open();
                        // Сначала удаляем связанные предметы
                        using (SQLiteCommand cmd = new SQLiteCommand("DELETE FROM Plan_Speciality_Item WHERE Id_plan=@id", conn))
                        {
                            cmd.Parameters.AddWithValue("@id", txtPlanId.Text);
                            cmd.ExecuteNonQuery();
                        }
                        using (SQLiteCommand cmd = new SQLiteCommand("DELETE FROM Educational_plan WHERE Id_plan=@id", conn))
                        {
                            cmd.Parameters.AddWithValue("@id", txtPlanId.Text);
                            cmd.ExecuteNonQuery();
                        }
                    }
                    selectedPlanId = null;
                    dgSubjects.ItemsSource = null;
                    lblSubjectsTitle.Text = "Выберите план выше";
                    btnOpenSubjectPanel.IsEnabled = false;
                    RefreshPlans();
                }
                catch (Exception ex) { MessageBox.Show("Ошибка удаления: " + ex.Message); }
            }
        }

        private void btnClosePlanPanel_Click(object sender, RoutedEventArgs e)
        {
            PlanPanel.Visibility = Visibility.Collapsed;
            dgPlans.SelectedIndex = -1;
            ClearPlanForm();
        }

        private void ClearPlanForm()
        {
            txtPlanId.Clear();
            txtPlanName.Clear();
            txtCountYears.Clear();
        }

        // ===================== ПРЕДМЕТЫ ПЛАНА =====================

        private void LoadSubjectComboBoxes()
        {
            try
            {
                using (SQLiteConnection conn = new SQLiteConnection(connectionString))
                {
                    conn.Open();
                    using (SQLiteDataAdapter da = new SQLiteDataAdapter("SELECT Id_spec, Name_spec FROM Speciality ORDER BY Name_spec", conn))
                    {
                        DataTable dt = new DataTable(); da.Fill(dt);
                        cmbSubjSpec.SelectedValuePath = "Id_spec";
                        cmbSubjSpec.DisplayMemberPath = "Name_spec";
                        cmbSubjSpec.ItemsSource = dt.DefaultView;
                    }
                    using (SQLiteDataAdapter da = new SQLiteDataAdapter("SELECT Id_item, Name_item FROM Item ORDER BY Name_item", conn))
                    {
                        DataTable dt = new DataTable(); da.Fill(dt);
                        cmbSubjItem.SelectedValuePath = "Id_item";
                        cmbSubjItem.DisplayMemberPath = "Name_item";
                        cmbSubjItem.ItemsSource = dt.DefaultView;
                    }
                }
            }
            catch (Exception ex) { MessageBox.Show("Ошибка загрузки справочников: " + ex.Message); }
        }

        private void dgSubjects_AutoGeneratingColumn(object sender, DataGridAutoGeneratingColumnEventArgs e)
        {
            if (e.PropertyName == "Id" || e.PropertyName == "Id_plan" ||
                e.PropertyName == "Id_spec" || e.PropertyName == "Id_item")
                e.Cancel = true;
        }

        private void RefreshSubjects()
        {
            if (selectedPlanId == null) return;
            try
            {
                using (SQLiteConnection conn = new SQLiteConnection(connectionString))
                {
                    conn.Open();
                    string query = @"
                        SELECT 
                            psi.Id,
                            psi.Id_plan,
                            psi.Id_spec,
                            psi.Id_item,
                            sp.Name_spec    AS 'Специальность',
                            it.Name_item    AS 'Предмет',
                            psi.Year_number AS 'Год обучения',
                            psi.Hours_per_year AS 'Часов в год'
                        FROM Plan_Speciality_Item psi
                        JOIN Speciality sp ON psi.Id_spec = sp.Id_spec
                        JOIN Item it       ON psi.Id_item = it.Id_item
                        WHERE psi.Id_plan = @planId
                        ORDER BY sp.Name_spec, psi.Year_number, it.Name_item";
                    using (SQLiteDataAdapter adapter = new SQLiteDataAdapter(query, conn))
                    {
                        adapter.SelectCommand.Parameters.AddWithValue("@planId", selectedPlanId);
                        DataTable dt = new DataTable();
                        adapter.Fill(dt);
                        dgSubjects.ItemsSource = dt.DefaultView;
                    }
                }
                SubjectPanel.Visibility = Visibility.Collapsed;
                ClearSubjectForm();
            }
            catch (Exception ex) { MessageBox.Show("Ошибка загрузки предметов: " + ex.Message); }
        }

        private void dgSubjects_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (dgSubjects.SelectedItem is DataRowView row)
            {
                txtSubjectId.Text = row["Id"].ToString();
                cmbSubjSpec.SelectedValue = row["Id_spec"];
                cmbSubjItem.SelectedValue = row["Id_item"];

                string year = row["Год обучения"].ToString();
                foreach (ComboBoxItem item in cmbSubjYear.Items)
                    if (item.Content.ToString() == year) { cmbSubjYear.SelectedItem = item; break; }

                txtHours.Text = row["Часов в год"].ToString();

                lblSubjectPanelTitle.Text  = "Редактирование записи предмета";
                btnDeleteSubject.Visibility = Visibility.Visible;
                SubjectPanel.Visibility    = Visibility.Visible;
            }
        }

        private void btnOpenSubjectPanel_Click(object sender, RoutedEventArgs e)
        {
            dgSubjects.SelectedIndex = -1;
            ClearSubjectForm();
            lblSubjectPanelTitle.Text   = "Добавить предмет в план";
            btnDeleteSubject.Visibility = Visibility.Collapsed;
            SubjectPanel.Visibility     = Visibility.Visible;
        }

        private void btnSaveSubject_Click(object sender, RoutedEventArgs e)
        {
            if (selectedPlanId == null) return;
            if (cmbSubjSpec.SelectedValue == null || cmbSubjItem.SelectedValue == null || cmbSubjYear.SelectedItem == null)
            {
                MessageBox.Show("Выберите специальность, предмет и год обучения!", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            bool isNew = string.IsNullOrEmpty(txtSubjectId.Text);
            int year   = Convert.ToInt32(((ComboBoxItem)cmbSubjYear.SelectedItem).Content);
            int? hours = null;
            if (int.TryParse(txtHours.Text.Trim(), out int h)) hours = h;

            try
            {
                using (SQLiteConnection conn = new SQLiteConnection(connectionString))
                {
                    conn.Open();
                    string query = isNew
                        ? @"INSERT INTO Plan_Speciality_Item (Id_plan, Id_spec, Id_item, Year_number, Hours_per_year)
                            VALUES (@planId, @specId, @itemId, @year, @hours)"
                        : @"UPDATE Plan_Speciality_Item SET
                                Id_spec=@specId, Id_item=@itemId, Year_number=@year, Hours_per_year=@hours
                            WHERE Id=@id";
                    using (SQLiteCommand cmd = new SQLiteCommand(query, conn))
                    {
                        if (!isNew) cmd.Parameters.AddWithValue("@id", txtSubjectId.Text);
                        cmd.Parameters.AddWithValue("@planId", selectedPlanId);
                        cmd.Parameters.AddWithValue("@specId", cmbSubjSpec.SelectedValue);
                        cmd.Parameters.AddWithValue("@itemId", cmbSubjItem.SelectedValue);
                        cmd.Parameters.AddWithValue("@year",   year);
                        cmd.Parameters.AddWithValue("@hours",  hours.HasValue ? (object)hours.Value : DBNull.Value);
                        cmd.ExecuteNonQuery();
                    }
                }
                MessageBox.Show(isNew ? "Предмет добавлен в план!" : "Запись обновлена!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                RefreshSubjects();
            }
            catch (Exception ex) { MessageBox.Show("Ошибка сохранения: " + ex.Message); }
        }

        private void btnDeleteSubject_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(txtSubjectId.Text)) return;
            var res = MessageBox.Show("Удалить эту запись из плана?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (res == MessageBoxResult.Yes)
            {
                try
                {
                    using (SQLiteConnection conn = new SQLiteConnection(connectionString))
                    {
                        conn.Open();
                        using (SQLiteCommand cmd = new SQLiteCommand("DELETE FROM Plan_Speciality_Item WHERE Id=@id", conn))
                        {
                            cmd.Parameters.AddWithValue("@id", txtSubjectId.Text);
                            cmd.ExecuteNonQuery();
                        }
                    }
                    RefreshSubjects();
                }
                catch (Exception ex) { MessageBox.Show("Ошибка удаления: " + ex.Message); }
            }
        }

        private void btnCloseSubjectPanel_Click(object sender, RoutedEventArgs e)
        {
            SubjectPanel.Visibility = Visibility.Collapsed;
            dgSubjects.SelectedIndex = -1;
            ClearSubjectForm();
        }

        private void ClearSubjectForm()
        {
            txtSubjectId.Clear();
            cmbSubjSpec.SelectedIndex  = -1;
            cmbSubjItem.SelectedIndex  = -1;
            cmbSubjYear.SelectedIndex  = -1;
            txtHours.Clear();
        }
    }
}
