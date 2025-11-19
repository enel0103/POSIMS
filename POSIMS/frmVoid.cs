using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace POSIMS
{
    public partial class frmVoid : Form
    {

        SqlConnection cn = new SqlConnection();
        SqlCommand cm = new SqlCommand();
        DBConnection dbcon = new DBConnection();
        SqlDataReader dr;
        frmCancelDetails f;

        public frmVoid(frmCancelDetails frm)
        {
            InitializeComponent();
            cn = new SqlConnection(dbcon.MyConnection());
            f = frm;

            // Wire up the KeyPress events
            this.txtUser.KeyPress += new System.Windows.Forms.KeyPressEventHandler(this.txtUser_KeyPress);
            this.txtPass.KeyPress += new System.Windows.Forms.KeyPressEventHandler(this.txtPass_KeyPress);
        }

        private void pictureBox1_Click(object sender, EventArgs e)
        {
            this.Dispose();
        }

        private void btnVoid_Click(object sender, EventArgs e)
        {
            try
            {
                if (txtUser.Text == String.Empty)
                {
                    MessageBox.Show("Please enter username.", "Required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtUser.Focus();
                    return;
                }

                if (txtPass.Text == String.Empty)
                {
                    MessageBox.Show("Please enter password.", "Required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtPass.Focus();
                    return;
                }

                string user;
                string role;
                cn.Open();
                cm = new SqlCommand("select * from tbluser where username = @username and password = @password", cn);
                cm.Parameters.AddWithValue("@username", txtUser.Text);
                cm.Parameters.AddWithValue("@password", txtPass.Text);
                dr = cm.ExecuteReader();
                dr.Read();
                if (dr.HasRows)
                {
                    user = dr["username"].ToString();
                    role = dr["role"].ToString();
                    dr.Close();
                    cn.Close();

                    // CHECK IF USER IS ADMIN
                    if (role != "Administrator")
                    {
                        MessageBox.Show("Access Denied! Only administrators can void transactions.", "Access Denied", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        txtUser.Clear();
                        txtPass.Clear();
                        txtUser.Focus();
                        return;
                    }

                    // Save cancellation record
                    SaveCancelOrder(user);

                    // If "Yes" selected, add back to inventory
                    if (f.cboAction.Text == "Yes")
                    {
                        UpdateData("update tblproduct set qty = qty + " + int.Parse(f.txtCancelQty.Text) + " where pcode = '" + f.txtPcode.Text + "'");
                    }

                    // Update tblCart - mark as VOID or update quantity
                    int remainingQty = int.Parse(f.txtQty.Text) - int.Parse(f.txtCancelQty.Text);
                    if (remainingQty > 0)
                    {
                        // Partial cancellation - update quantity and total
                        UpdateData("update tblCart set qty = " + remainingQty + ", total = (price * " + remainingQty + ") where id = " + f.txtID.Text);
                    }
                    else
                    {
                        // Full cancellation - mark as VOID (don't delete, keep for records)
                        UpdateData("update tblCart set status = 'Void' where id = " + f.txtID.Text);
                    }

                    MessageBox.Show("Order transaction successfully cancelled!", "Cancel Order", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    this.Dispose();
                    f.RefreshList();
                    f.Dispose();
                }
                else
                {
                    dr.Close();
                    cn.Close();
                    MessageBox.Show("Invalid username or password!", "Access Denied", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    txtUser.Clear();
                    txtPass.Clear();
                    txtUser.Focus();
                }
            }
            catch (Exception ex)
            {
                if (cn.State == ConnectionState.Open)
                {
                    cn.Close();
                }
                MessageBox.Show(ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        public void SaveCancelOrder(string user)
        {
            try
            {
                cn.Open();
                cm = new SqlCommand("insert into tblcancel (transno, pcode, price, qty, sdate, voidby, cancelledby, reason, action)values(@transno, @pcode, @price, @qty, @sdate, @voidby, @cancelledby, @reason, @action)", cn);
                cm.Parameters.AddWithValue("@transno", f.txtTransNo.Text);
                cm.Parameters.AddWithValue("@pcode", f.txtPcode.Text);
                cm.Parameters.AddWithValue("@price", double.Parse(f.txtPrice.Text));
                cm.Parameters.AddWithValue("@qty", int.Parse(f.txtCancelQty.Text));
                cm.Parameters.AddWithValue("@sdate", DateTime.Now);
                cm.Parameters.AddWithValue("@voidby", user);
                cm.Parameters.AddWithValue("@cancelledby", f.txtCancel.Text);
                cm.Parameters.AddWithValue("@reason", f.txtReason.Text);
                cm.Parameters.AddWithValue("@action", f.cboAction.Text);
                cm.ExecuteNonQuery();
                cn.Close();
            }
            catch (Exception ex)
            {
                if (cn.State == ConnectionState.Open)
                {
                    cn.Close();
                }
                throw ex;
            }
        }

        public void UpdateData(string sql)
        {
            try
            {
                cn.Open();
                cm = new SqlCommand(sql, cn);
                cm.ExecuteNonQuery();
                cn.Close();
            }
            catch (Exception ex)
            {
                if (cn.State == ConnectionState.Open)
                {
                    cn.Close();
                }
                throw ex;
            }
        }

        private void frmVoid_Load(object sender, EventArgs e)
        {
            // Set focus to username when form loads
            txtUser.Focus();
            txtUser.Select();
        }

        private void txtUser_KeyPress(object sender, KeyPressEventArgs e)
        {
            // When Enter is pressed in Username field, move to Password
            if (e.KeyChar == (char)Keys.Enter)
            {
                txtPass.Focus();
                txtPass.Select();
                e.Handled = true;
            }
        }

        private void txtPass_KeyPress(object sender, KeyPressEventArgs e)
        {
            // When Enter is pressed in Password field, click Void button
            if (e.KeyChar == (char)Keys.Enter)
            {
                btnVoid_Click(sender, e);
                e.Handled = true;
            }
        }
    }
}
