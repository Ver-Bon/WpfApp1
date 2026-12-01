using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Data;
using System.Data.SqlClient;


namespace WpfApp1
{
    public partial class AdminWindow : Window
    {
        private int userId;
        private int employeeId;
        private string fio;
        private int? currentCommissionId = null;

        public AdminWindow(int uid, int eid, string userFio)
        {
            InitializeComponent();
            userId = uid;
            employeeId = eid;
            fio = userFio;
            TbUser.Text = fio;

            CbStatusFilter.Items.Add("Все");
            using (SqlConnection con = new SqlConnection(DbConfig.ConnectionString))
            {
                con.Open();
                SqlCommand cmd = new SqlCommand("SELECT Name FROM KURS_VK_SummonStatuses ORDER BY StatusID", con);
                using (SqlDataReader r = cmd.ExecuteReader())
                    while (r.Read()) CbStatusFilter.Items.Add(r.GetString(0));
                cmd = new SqlCommand("SELECT Name FROM KURS_VK_SummonStatuses ORDER BY StatusID", con);
                using (SqlDataReader r = cmd.ExecuteReader())
                    while (r.Read()) CbNewStatus.Items.Add(r.GetString(0));
            }
            CbStatusFilter.SelectedIndex = 0;
            CbNewStatus.SelectedIndex = 0;

            LoadConscripts();
            LoadSummons();
            LoadCommissions();
            LoadConscriptsCombo();
        }

        private void LoadConscripts()
        {
            string sql = @"
                SELECT c.ConscriptID, c.LastName, c.FirstName, c.MiddleName, c.BirthDate,
                       c.Phone, c.Address, e.Name AS Education, m.Name AS Marital,
                       f.Code AS Fitness
                FROM KURS_VK_Conscripts c
                JOIN KURS_VK_Educations e ON e.EducationID = c.EducationID
                JOIN KURS_VK_MaritalStatuses m ON m.MaritalStatusID = c.MaritalStatusID
                JOIN KURS_VK_FitnessCategories f ON f.FitnessCategoryID = c.FitnessCategoryID
                WHERE c.IsArchived = 0
                  AND (@s = '' OR (c.LastName + ' ' + c.FirstName + ' ' + ISNULL(c.MiddleName,''))
                       LIKE '%' + @s + '%')
                ORDER BY c.LastName";
            using (SqlConnection con = new SqlConnection(DbConfig.ConnectionString))
            {
                con.Open();
                SqlDataAdapter da = new SqlDataAdapter(sql, con);
                da.SelectCommand.Parameters.AddWithValue("@s", TbSearchConscripts.Text.Trim());
                DataTable dt = new DataTable();
                da.Fill(dt);
                DgConscripts.ItemsSource = dt.DefaultView;
            }
        }

        private void LoadSummons()
        {
            string sql = @"
                SELECT s.SummonID, s.Number,
                       c.LastName + ' ' + c.FirstName + ' ' + ISNULL(c.MiddleName,'') AS FIO,
                       s.IssueDate, s.AppearanceDate,
                       DATEDIFF(DAY, GETDATE(), s.AppearanceDate) AS DaysLeft,
                       st.Name AS Status, s.Reason
                FROM KURS_VK_Summons s
                JOIN KURS_VK_Conscripts c ON c.ConscriptID = s.ConscriptID
                JOIN KURS_VK_SummonStatuses st ON st.StatusID = s.StatusID
                WHERE (@s = '' OR s.Number LIKE '%' + @s + '%'
                                OR c.LastName LIKE '%' + @s + '%')
                  AND (@st = 'Все' OR st.Name = @st)
                ORDER BY s.IssueDate DESC";
            using (SqlConnection con = new SqlConnection(DbConfig.ConnectionString))
            {
                con.Open();
                SqlDataAdapter da = new SqlDataAdapter(sql, con);
                da.SelectCommand.Parameters.AddWithValue("@s", TbSearchSummons.Text.Trim());
                da.SelectCommand.Parameters.AddWithValue("@st",
                    CbStatusFilter.SelectedItem == null ? "Все" : CbStatusFilter.SelectedItem.ToString());
                DataTable dt = new DataTable();
                da.Fill(dt);
                DgSummons.ItemsSource = dt.DefaultView;
            }
        }

        private void LoadCommissions()
        {
            string sql = @"
                SELECT cm.CommissionID, cm.ProtocolNumber, cm.CommissionDate,
                       c.LastName + ' ' + c.FirstName + ' ' + ISNULL(c.MiddleName,'') AS FIO,
                       cm.Decision, cm.IsApproved
                FROM KURS_VK_Commissions cm
                JOIN KURS_VK_Conscripts c ON c.ConscriptID = cm.ConscriptID
                ORDER BY cm.CommissionDate DESC";
            using (SqlConnection con = new SqlConnection(DbConfig.ConnectionString))
            {
                con.Open();
                SqlDataAdapter da = new SqlDataAdapter(sql, con);
                DataTable dt = new DataTable();
                da.Fill(dt);
                DgCommissions.ItemsSource = dt.DefaultView;
            }
        }

        private void LoadConscriptsCombo()
        {
            string sql = @"
                SELECT ConscriptID AS Id,
                       LastName + ' ' + FirstName + ' ' + ISNULL(MiddleName,'') AS Display
                FROM KURS_VK_Conscripts WHERE IsArchived = 0 ORDER BY LastName";
            using (SqlConnection con = new SqlConnection(DbConfig.ConnectionString))
            {
                con.Open();
                SqlDataAdapter da = new SqlDataAdapter(sql, con);
                DataTable dt = new DataTable();
                da.Fill(dt);
                CbCommissionConscript.ItemsSource = dt.DefaultView;
                CbCommissionConscript.SelectedValuePath = "Id";
            }
        }

        private void TbSearchConscripts_TextChanged(object s, TextChangedEventArgs e) => LoadConscripts();
        private void TbSearchSummons_TextChanged(object s, TextChangedEventArgs e) => LoadSummons();
        private void CbStatusFilter_SelectionChanged(object s, SelectionChangedEventArgs e) => LoadSummons();
        private void BtnRefreshConscripts_Click(object s, RoutedEventArgs e) => LoadConscripts();
        private void BtnRefreshSummons_Click(object s, RoutedEventArgs e) => LoadSummons();

        private void BtnAddConscript_Click(object s, RoutedEventArgs e)
        {
            var w = new ConscriptEditWindow(null);
            if (w.ShowDialog() == true) LoadConscripts();
        }

        private void BtnEditConscript_Click(object s, RoutedEventArgs e)
        {
            if (DgConscripts.SelectedItem == null)
            {
                MessageBox.Show("Выберите призывника.", "Внимание",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            DataRowView row = (DataRowView)DgConscripts.SelectedItem;
            int id = (int)row["ConscriptID"];
            var w = new ConscriptEditWindow(id);
            if (w.ShowDialog() == true) LoadConscripts();
        }

        private void BtnArchiveConscript_Click(object s, RoutedEventArgs e)
        {
            if (DgConscripts.SelectedItem == null) return;
            DataRowView row = (DataRowView)DgConscripts.SelectedItem;
            int id = (int)row["ConscriptID"];
            if (MessageBox.Show("Отправить призывника в архив?", "Подтверждение",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
            using (SqlConnection con = new SqlConnection(DbConfig.ConnectionString))
            {
                con.Open();
                SqlCommand cmd = new SqlCommand("UPDATE KURS_VK_Conscripts SET IsArchived=1 WHERE ConscriptID=@id", con);
                cmd.Parameters.AddWithValue("@id", id);
                cmd.ExecuteNonQuery();
            }
            LoadConscripts();
        }

        private void BtnAddSummon_Click(object s, RoutedEventArgs e)
        {
            var w = new SummonEditWindow(userId);
            if (w.ShowDialog() == true) LoadSummons();
        }

        private void DgSummons_SelectionChanged(object s, SelectionChangedEventArgs e)
        {
            if (DgSummons.SelectedItem == null) return;
            DataRowView row = (DataRowView)DgSummons.SelectedItem;
            string st = row["Status"].ToString();
            int idx = CbNewStatus.Items.IndexOf(st);
            if (idx >= 0) CbNewStatus.SelectedIndex = idx;
        }

        private void BtnApplyStatus_Click(object s, RoutedEventArgs e)
        {
            if (DgSummons.SelectedItem == null)
            {
                MessageBox.Show("Выберите повестку.", "Внимание",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            DataRowView row = (DataRowView)DgSummons.SelectedItem;
            int id = (int)row["SummonID"];
            string newStatus = CbNewStatus.SelectedItem?.ToString();
            if (string.IsNullOrEmpty(newStatus)) return;
            using (SqlConnection con = new SqlConnection(DbConfig.ConnectionString))
            {
                con.Open();
                SqlCommand cmd = new SqlCommand(@"
                    UPDATE KURS_VK_Summons
                    SET StatusID = (SELECT StatusID FROM KURS_VK_SummonStatuses WHERE Name=@n)
                    WHERE SummonID=@id", con);
                cmd.Parameters.AddWithValue("@n", newStatus);
                cmd.Parameters.AddWithValue("@id", id);
                cmd.ExecuteNonQuery();
            }
            LoadSummons();
        }

        private void DgCommissions_SelectionChanged(object s, SelectionChangedEventArgs e)
        {
            if (DgCommissions.SelectedItem == null) return;
            DataRowView row = (DataRowView)DgCommissions.SelectedItem;
            currentCommissionId = (int)row["CommissionID"];
            TbProtocol.Text = row["ProtocolNumber"].ToString();
            DpCommissionDate.SelectedDate = Convert.ToDateTime(row["CommissionDate"]);
            CbDecision.Text = row["Decision"].ToString();
        }

        private void BtnNewCommission_Click(object s, RoutedEventArgs e)
        {
            currentCommissionId = null;
            TbProtocol.Text = "";
            DpCommissionDate.SelectedDate = DateTime.Today;
            CbDecision.SelectedIndex = 0;
            CbCommissionConscript.SelectedIndex = -1;
        }

        private void BtnSaveCommission_Click(object s, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TbProtocol.Text) ||
                DpCommissionDate.SelectedDate == null ||
                CbDecision.SelectedItem == null)
            {
                MessageBox.Show("Заполните протокол, дату и решение.",
                    "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            string decision = ((ComboBoxItem)CbDecision.SelectedItem).Content.ToString();

            using (SqlConnection con = new SqlConnection(DbConfig.ConnectionString))
            {
                con.Open();
                if (currentCommissionId == null)
                {
                    if (CbCommissionConscript.SelectedValue == null)
                    {
                        MessageBox.Show("Выберите призывника.", "Внимание",
                            MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }
                    SqlCommand cmd = new SqlCommand(@"
                        INSERT INTO KURS_VK_Commissions
                            (ProtocolNumber, CommissionDate, ConscriptID, Decision, IsApproved)
                        VALUES (@p, @d, @c, @dec, 0)", con);
                    cmd.Parameters.AddWithValue("@p", TbProtocol.Text.Trim());
                    cmd.Parameters.AddWithValue("@d", DpCommissionDate.SelectedDate.Value);
                    cmd.Parameters.AddWithValue("@c", (int)CbCommissionConscript.SelectedValue);
                    cmd.Parameters.AddWithValue("@dec", decision);
                    cmd.ExecuteNonQuery();
                }
                else
                {
                    SqlCommand cmd = new SqlCommand(@"
                        UPDATE KURS_VK_Commissions
                        SET ProtocolNumber=@p, CommissionDate=@d, Decision=@dec
                        WHERE CommissionID=@id", con);
                    cmd.Parameters.AddWithValue("@p", TbProtocol.Text.Trim());
                    cmd.Parameters.AddWithValue("@d", DpCommissionDate.SelectedDate.Value);
                    cmd.Parameters.AddWithValue("@dec", decision);
                    cmd.Parameters.AddWithValue("@id", currentCommissionId.Value);
                    cmd.ExecuteNonQuery();
                }
            }
            LoadCommissions();
        }

        private void BtnReport_Click(object s, RoutedEventArgs e)
        {
            new ReportWindow().ShowDialog();
        }

        private void BtnLogout_Click(object s, RoutedEventArgs e)
        {
            new MainWindow().Show();
            this.Close();
        }
    }
}