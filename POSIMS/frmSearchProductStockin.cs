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

namespace POSIMS
{
    public partial class frmSearchProductStockin : Form
    {
        SqlConnection cn = new SqlConnection();
        SqlCommand cm = new SqlCommand();
        DBConnection dbcon = new DBConnection();
        SqlDataReader dr;
        string stitle = "Simple POS System";
        frmStocksIn slist;

        public frmSearchProductStockin(frmStocksIn flist)
        {
            InitializeComponent();
            cn = new SqlConnection(dbcon.MyConnection());
            slist = flist;
        }

        private void pictureBox1_Click(object sender, EventArgs e)
        {
            this.Dispose();
        }

        public void LoadProduct()
        {
            int i = 0;
            dataGridView1.Rows.Clear();
            cn.Open();
            cm = new SqlCommand("SELECT pcode, pdesc, qty FROM tblproduct WHERE is_deleted = 'Available' AND pdesc LIKE @search ORDER BY pdesc", cn);
            cm.Parameters.AddWithValue("@search", "%" + txtSearch.Text + "%");
            dr = cm.ExecuteReader();
            while (dr.Read())
            {
                i++;
                dataGridView1.Rows.Add(i, dr[0].ToString(), dr[1].ToString(), dr[2].ToString());
            }
            dr.Close();
            cn.Close();
        }

        private void dataGridView1_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            string colName = dataGridView1.Columns[e.ColumnIndex].Name;
            if (colName == "colSelect")
            {
                // Validation
                if (string.IsNullOrWhiteSpace(slist.txtRefNo.Text))
                {
                    MessageBox.Show("Please enter reference no", stitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    slist.txtRefNo.Focus();
                    return;
                }
                if (string.IsNullOrWhiteSpace(slist.txtBy.Text))
                {
                    MessageBox.Show("Please enter Stock in By", stitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    slist.txtBy.Focus();
                    return;
                }

                if (MessageBox.Show("Add this item?", stitle, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    cn.Open();

                    // FIXED: Handle empty/null vendor ID - allow NULL for products without supplier
                    cm = new SqlCommand("insert into tblstockin(refno, pcode, sdate, stockinby, vendorid, qty, status) values(@refno, @pcode, @sdate, @stockinby, @vendorid, @qty, @status)", cn);
                    cm.Parameters.AddWithValue("@refno", slist.txtRefNo.Text);
                    cm.Parameters.AddWithValue("@pcode", dataGridView1.Rows[e.RowIndex].Cells[1].Value.ToString());
                    cm.Parameters.AddWithValue("@sdate", slist.dt1.Value);
                    cm.Parameters.AddWithValue("@stockinby", slist.txtBy.Text);

                    // Handle vendor ID - if empty/invalid, insert NULL instead of crashing
                    if (string.IsNullOrWhiteSpace(slist.lblVendorID.Text) || !int.TryParse(slist.lblVendorID.Text, out int vendorId))
                    {
                        cm.Parameters.AddWithValue("@vendorid", DBNull.Value); // Insert NULL if no vendor
                    }
                    else
                    {
                        cm.Parameters.AddWithValue("@vendorid", vendorId); // Insert valid vendor ID
                    }

                    cm.Parameters.AddWithValue("@qty", 0); // Initial qty = 0, user will edit in grid
                    cm.Parameters.AddWithValue("@status", "Pending");
                    cm.ExecuteNonQuery();
                    cn.Close();

                    MessageBox.Show("Successfully added!", stitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    slist.LoadStockIn();
                }
            }
        }

        private void txtSearch_TextChanged(object sender, EventArgs e)
        {
            LoadProduct();
        }
    }
}
