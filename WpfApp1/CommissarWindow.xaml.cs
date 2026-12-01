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
    public partial class CommissarWindow : Window
    {
        private int userId;
        private int employeeId;
        private string fio;

        public CommissarWindow(int uid, int eid, string userFio)
        {
            InitializeComponent();
            userId = uid;
            employeeId = eid;
            fio = userFio;
            TbUser.Text = fio;

            LoadConscripts();
            LoadSummons();
            LoadCommissions();
        }

        private void LoadConscripts()
        {
            string sql = @"
                SELECT c.ConscriptID, c.LastName, c.FirstName, c.MiddleName, c.BirthDate,
                       c.Phone, c.Address, e.Name AS Education, f.Code AS Fitness
                FROM KURS_VK_Conscripts c
                JOIN KURS_VK_Educations e ON e.EducationID = c.EducationID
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
                       s.IssueDate, s.AppearanceDate, st.Name AS Status, s.Reason
                FROM KURS_VK_Summons s
                JOIN KURS_VK_Conscripts c ON c.ConscriptID = s.ConscriptID
                JOIN KURS_VK_SummonStatuses st ON st.StatusID = s.StatusID
                WHERE (@s = '' OR s.Number LIKE '%' + @s + '%'
                                OR c.LastName LIKE '%' + @s + '%')
                ORDER BY s.IssueDate DESC";
            using (SqlConnection con = new SqlConnection(DbConfig.ConnectionString))
            {
                con.Open();
                SqlDataAdapter da = new SqlDataAdapter(sql, con);
                da.SelectCommand.Parameters.AddWithValue("@s", TbSearchSummons.Text.Trim());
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

        private void TbSearchConscripts_TextChanged(object s, TextChangedEventArgs e) => LoadConscripts();
        private void TbSearchSummons_TextChanged(object s, TextChangedEventArgs e) => LoadSummons();

        private void BtnApprove_Click(object s, RoutedEventArgs e)
        {
            if (DgCommissions.SelectedItem == null)
            {
                MessageBox.Show("Выберите решение комиссии.", "Внимание",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            DataRowView row = (DataRowView)DgCommissions.SelectedItem;
            if (Convert.ToBoolean(row["IsApproved"]))
            {
                MessageBox.Show("Решение уже утверждено.", "Внимание",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            int id = (int)row["CommissionID"];
            using (SqlConnection con = new SqlConnection(DbConfig.ConnectionString))
            {
                con.Open();
                SqlCommand cmd = new SqlCommand(
                    "UPDATE KURS_VK_Commissions SET IsApproved=1 WHERE CommissionID=@id", con);
                cmd.Parameters.AddWithValue("@id", id);
                cmd.ExecuteNonQuery();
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