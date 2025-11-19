using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Data.SqlClient;
using System.Linq.Expressions;

namespace POSIMS
{
    public partial class frmDiscount : Form
    {
        SqlConnection cn = new SqlConnection();
        SqlCommand cm = new SqlCommand();
        DBConnection dbcon = new DBConnection();
        SqlDataReader dr;
        string stitle = "Simple POS System";
        frmPOS f;

        public frmDiscount(frmPOS frm)
        {
            InitializeComponent();
            cn = new SqlConnection(dbcon.MyConnection());
            f = frm;
            this.KeyPreview = true;
        }

        private void pictureBox1_Click(object sender, EventArgs e)
        {
            this.Dispose();
        }

        private void txtPercent_TextChanged(object sender, EventArgs e)
        {
            decimal price, percent, discount;
            if (decimal.TryParse(txtPrice.Text, out price) && decimal.TryParse(txtPercent.Text, out percent))
            {
                // FIX: Divide by 100 to convert percentage to decimal (10% = 0.10)
                discount = price * (percent / 100);
                txtAmount.Text = discount.ToString("N2");
            }
            else
            {
                txtAmount.Text = "0.00";
            }
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            try
            {
                if (MessageBox.Show("Add discount? Click yes to confirm", stitle, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    decimal discount;
                    int id;

                    if (!string.IsNullOrWhiteSpace(txtAmount.Text) && !string.IsNullOrWhiteSpace(lblID.Text))
                    {
                        if (decimal.TryParse(txtAmount.Text, out discount) && int.TryParse(lblID.Text, out id))
                        {
                            using (SqlConnection cn = new SqlConnection(dbcon.MyConnection()))
                            {
                                cn.Open();
                                // FIX: Update BOTH disc AND total columns
                                // New total = (price * qty) - discount
                                using (SqlCommand cm = new SqlCommand("UPDATE tblcart SET disc = @disc, total = (price * qty) - @disc WHERE id = @id", cn))
                                {
                                    cm.Parameters.Add("@disc", SqlDbType.Decimal).Value = discount;
                                    cm.Parameters.Add("@id", SqlDbType.Int).Value = id;
                                    cm.ExecuteNonQuery();
                                }
                            }
                            f.LoadCart();
                            this.Dispose();
                        }
                        else
                        {
                            MessageBox.Show("Invalid discount amount or item ID.", stitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }
                    }
                    else
                    {
                        MessageBox.Show("Please enter a valid discount amount and item ID.", stitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, stitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void frmDiscount_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                this.Dispose();
            }
        }

        private void frmDiscount_Load(object sender, EventArgs e)
        {

        }
    }
}
