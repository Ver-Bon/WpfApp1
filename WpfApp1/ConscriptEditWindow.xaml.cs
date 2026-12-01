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
    public partial class ConscriptEditWindow : Window
    {
        private int? conscriptId;

        public ConscriptEditWindow(int? id)
        {
            InitializeComponent();
            conscriptId = id;
            LoadCombo("SELECT EducationID AS Id, Name FROM KURS_VK_Educations ORDER BY EducationID", CbEducation);
            LoadCombo("SELECT MaritalStatusID AS Id, Name FROM KURS_VK_MaritalStatuses ORDER BY MaritalStatusID", CbMarital);
            LoadCombo("SELECT FitnessCategoryID AS Id, Code + ' — ' + Description AS Display FROM KURS_VK_FitnessCategories ORDER BY FitnessCategoryID", CbFitness);

            if (conscriptId != null) LoadConscript();
            else { DpBirthDate.SelectedDate = DateTime.Today.AddYears(-18); TbTitle.Text = "Новый призывник"; }
        }

        private void LoadCombo(string sql, System.Windows.Controls.ComboBox cb)
        {
            using (SqlConnection con = new SqlConnection(DbConfig.ConnectionString))
            {
                con.Open();
                SqlDataAdapter da = new SqlDataAdapter(sql, con);
                DataTable dt = new DataTable();
                da.Fill(dt);
                cb.ItemsSource = dt.DefaultView;
                cb.SelectedValuePath = "Id";
            }
        }

        private void LoadConscript()
        {
            using (SqlConnection con = new SqlConnection(DbConfig.ConnectionString))
            {
                con.Open();
                SqlCommand cmd = new SqlCommand("SELECT * FROM KURS_VK_Conscripts WHERE ConscriptID=@id", con);
                cmd.Parameters.AddWithValue("@id", conscriptId.Value);
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        TbLastName.Text = r["LastName"].ToString();
                        TbFirstName.Text = r["FirstName"].ToString();
                        TbMiddleName.Text = r["MiddleName"].ToString();
                        DpBirthDate.SelectedDate = Convert.ToDateTime(r["BirthDate"]);
                        TbPhone.Text = r["Phone"].ToString();
                        TbAddress.Text = r["Address"].ToString();
                        CbEducation.SelectedValue = r["EducationID"];
                        CbMarital.SelectedValue = r["MaritalStatusID"];
                        CbFitness.SelectedValue = r["FitnessCategoryID"];
                    }
                }
            }
        }

        private void BtnSave_Click(object s, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TbLastName.Text) ||
                string.IsNullOrWhiteSpace(TbFirstName.Text) ||
                DpBirthDate.SelectedDate == null ||
                string.IsNullOrWhiteSpace(TbAddress.Text) ||
                CbEducation.SelectedValue == null ||
                CbMarital.SelectedValue == null ||
                CbFitness.SelectedValue == null)
            {
                MessageBox.Show("Заполните все обязательные поля.", "Внимание",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            using (SqlConnection con = new SqlConnection(DbConfig.ConnectionString))
            {
                con.Open();
                SqlCommand cmd;
                if (conscriptId == null)
                {
                    cmd = new SqlCommand(@"
                        INSERT INTO KURS_VK_Conscripts
                            (LastName, FirstName, MiddleName, BirthDate, Address, Phone,
                             EducationID, MaritalStatusID, FitnessCategoryID)
                        VALUES (@ln, @fn, @mn, @bd, @ad, @ph, @ed, @ms, @fc)", con);
                }
                else
                {
                    cmd = new SqlCommand(@"
                        UPDATE KURS_VK_Conscripts SET
                            LastName=@ln, FirstName=@fn, MiddleName=@mn, BirthDate=@bd,
                            Address=@ad, Phone=@ph, EducationID=@ed,
                            MaritalStatusID=@ms, FitnessCategoryID=@fc
                        WHERE ConscriptID=@id", con);
                    cmd.Parameters.AddWithValue("@id", conscriptId.Value);
                }
                cmd.Parameters.AddWithValue("@ln", TbLastName.Text.Trim());
                cmd.Parameters.AddWithValue("@fn", TbFirstName.Text.Trim());
                cmd.Parameters.AddWithValue("@mn", (object)TbMiddleName.Text.Trim() ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@bd", DpBirthDate.SelectedDate.Value);
                cmd.Parameters.AddWithValue("@ad", TbAddress.Text.Trim());
                cmd.Parameters.AddWithValue("@ph", (object)TbPhone.Text.Trim() ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@ed", (int)CbEducation.SelectedValue);
                cmd.Parameters.AddWithValue("@ms", (int)CbMarital.SelectedValue);
                cmd.Parameters.AddWithValue("@fc", (int)CbFitness.SelectedValue);
                cmd.ExecuteNonQuery();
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