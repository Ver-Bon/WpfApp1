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
    public partial class SummonEditWindow : Window
    {
        private int userId;

        public SummonEditWindow(int uid)
        {
            InitializeComponent();
            userId = uid;
            DpIssue.SelectedDate = DateTime.Today;
            DpAppearance.SelectedDate = DateTime.Today.AddDays(14);
            LoadConscripts();
        }

        private void LoadConscripts()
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
                CbConscript.ItemsSource = dt.DefaultView;
                CbConscript.SelectedValuePath = "Id";
            }
        }

        private void BtnSave_Click(object s, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TbNumber.Text) ||
                CbConscript.SelectedValue == null ||
                DpIssue.SelectedDate == null ||
                DpAppearance.SelectedDate == null)
            {
                MessageBox.Show("Заполните все обязательные поля.", "Внимание",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (DpAppearance.SelectedDate < DpIssue.SelectedDate)
            {
                MessageBox.Show("Дата явки не может быть раньше даты выдачи.", "Внимание",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            int conscriptId = (int)CbConscript.SelectedValue;

            using (SqlConnection con = new SqlConnection(DbConfig.ConnectionString))
            {
                con.Open();

                SqlCommand check = new SqlCommand(
                    "SELECT COUNT(*) FROM KURS_VK_Conscripts WHERE ConscriptID=@id AND IsArchived=0", con);
                check.Parameters.AddWithValue("@id", conscriptId);
                if ((int)check.ExecuteScalar() == 0)
                {
                    MessageBox.Show("Призывник не найден в базе.", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                SqlCommand emp = new SqlCommand(
                    "SELECT EmployeeID FROM KURS_VK_Users WHERE UserID=@u", con);
                emp.Parameters.AddWithValue("@u", userId);
                int employeeId = (int)emp.ExecuteScalar();

                SqlTransaction tx = con.BeginTransaction();
                try
                {
                    SqlCommand insert = new SqlCommand(@"
                        INSERT INTO KURS_VK_Summons
                            (Number, ConscriptID, EmployeeID, StatusID, IssueDate, AppearanceDate, Reason)
                        VALUES (@num, @cid, @eid,
                                (SELECT StatusID FROM KURS_VK_SummonStatuses WHERE Name='Выдана'),
                                @d1, @d2, @r)", con, tx);
                    insert.Parameters.AddWithValue("@num", TbNumber.Text.Trim());
                    insert.Parameters.AddWithValue("@cid", conscriptId);
                    insert.Parameters.AddWithValue("@eid", employeeId);
                    insert.Parameters.AddWithValue("@d1", DpIssue.SelectedDate.Value);
                    insert.Parameters.AddWithValue("@d2", DpAppearance.SelectedDate.Value);
                    insert.Parameters.AddWithValue("@r", (object)TbReason.Text.Trim() ?? DBNull.Value);
                    insert.ExecuteNonQuery();
                    tx.Commit();
                }
                catch (Exception ex)
                {
                    tx.Rollback();
                    MessageBox.Show("Ошибка формирования повестки: " + ex.Message,
                        "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }
            }
            DialogResult = true;
            Close();
        }

        private void BtnCancel_Click(object s, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}