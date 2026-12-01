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
    public partial class ReportWindow : Window
    {
        public ReportWindow()
        {
            InitializeComponent();
            DpFrom.SelectedDate = DateTime.Today.AddMonths(-1);
            DpTo.SelectedDate = DateTime.Today;
        }

        private void BtnBuild_Click(object s, RoutedEventArgs e)
        {
            if (DpFrom.SelectedDate == null || DpTo.SelectedDate == null)
            {
                MessageBox.Show("Выберите период.", "Внимание",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (DpFrom.SelectedDate > DpTo.SelectedDate)
            {
                MessageBox.Show("Дата начала больше даты окончания.", "Внимание",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            DateTime d1 = DpFrom.SelectedDate.Value;
            DateTime d2 = DpTo.SelectedDate.Value;

            using (SqlConnection con = new SqlConnection(DbConfig.ConnectionString))
            {
                con.Open();

                string sql = @"
                    SELECT Decision, COUNT(*) AS Cnt
                    FROM KURS_VK_Commissions
                    WHERE CommissionDate BETWEEN @d1 AND @d2
                    GROUP BY Decision
                    ORDER BY Cnt DESC";
                SqlDataAdapter da = new SqlDataAdapter(sql, con);
                da.SelectCommand.Parameters.AddWithValue("@d1", d1);
                da.SelectCommand.Parameters.AddWithValue("@d2", d2);
                DataTable dt = new DataTable();
                da.Fill(dt);
                DgResult.ItemsSource = dt.DefaultView;

                SqlCommand c1 = new SqlCommand(
                    "SELECT COUNT(*) FROM KURS_VK_Commissions WHERE CommissionDate BETWEEN @d1 AND @d2", con);
                c1.Parameters.AddWithValue("@d1", d1);
                c1.Parameters.AddWithValue("@d2", d2);
                int totalDecisions = (int)c1.ExecuteScalar();

                SqlCommand c2 = new SqlCommand(
                    "SELECT COUNT(*) FROM KURS_VK_Summons WHERE IssueDate BETWEEN @d1 AND @d2", con);
                c2.Parameters.AddWithValue("@d1", d1);
                c2.Parameters.AddWithValue("@d2", d2);
                int totalSummons = (int)c2.ExecuteScalar();

                SqlCommand c3 = new SqlCommand(
                    "SELECT COUNT(*) FROM KURS_VK_Conscripts WHERE IsArchived=0", con);
                int totalConscripts = (int)c3.ExecuteScalar();

                TbSummary.Text = $"Всего призывников на учёте: {totalConscripts}. " +
                                 $"Решений за период: {totalDecisions}. " +
                                 $"Выдано повесток за период: {totalSummons}.";
            }
        }

        private void BtnClose_Click(object s, RoutedEventArgs e) => Close();
    }
}