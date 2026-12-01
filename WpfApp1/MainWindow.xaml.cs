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
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Data.SqlClient;

namespace WpfApp1
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
        }

        private void BtnLogin_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtLogin.Text))
            {
                MessageBox.Show("Введите логин!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                txtLogin.Focus();
                return;
            }
            if (string.IsNullOrWhiteSpace(txtPassword.Password))
            {
                MessageBox.Show("Введите пароль!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                txtPassword.Focus();
                return;
            }

            try
            {
                string query = @"
                    SELECT u.UserID, u.EmployeeID, r.RoleName,
                           e.LastName, e.FirstName, e.MiddleName
                    FROM KURS_VK_Users u
                    JOIN KURS_VK_Roles r ON r.RoleID = u.RoleID
                    JOIN KURS_VK_Employees e ON e.EmployeeID = u.EmployeeID
                    WHERE u.Login = @l AND u.PasswordHash = @p";

                using (SqlConnection con = new SqlConnection(DbConfig.ConnectionString))
                {
                    con.Open();
                    SqlCommand cmd = new SqlCommand(query, con);
                    cmd.Parameters.AddWithValue("@l", txtLogin.Text.Trim());
                    cmd.Parameters.AddWithValue("@p", txtPassword.Password);

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            int userId = reader.GetInt32(0);
                            int employeeId = reader.GetInt32(1);
                            string role = reader.GetString(2);
                            string fio = reader.GetString(3) + " " + reader.GetString(4) +
                                         (reader.IsDBNull(5) ? "" : " " + reader.GetString(5));
                            reader.Close();

                            if (role == "Администратор")
                            {
                                new AdminWindow(userId, employeeId, fio).Show();
                                this.Close();
                            }
                            else if (role == "Военный комиссар")
                            {
                                new CommissarWindow(userId, employeeId, fio).Show();
                                this.Close();
                            }
                            else
                            {
                                MessageBox.Show("Роль не поддерживается в системе.",
                                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                            }
                        }
                        else
                        {
                            MessageBox.Show("Неверный логин или пароль!",
                                "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка подключения: {ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}