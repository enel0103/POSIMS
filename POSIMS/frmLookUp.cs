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
    public partial class frmLookUp : Form
    {
        frmPOS f;
        SqlConnection cn = new SqlConnection();
        SqlCommand cm = new SqlCommand();
        DBConnection dbcon = new DBConnection();
        SqlDataReader dr;
        string stitle = "Simple POS System";

        public frmLookUp(frmPOS frm)
        {
            InitializeComponent();
            cn = new SqlConnection(dbcon.MyConnection());
            f = frm;
            this.KeyPreview = true;

            // INCREASE FONT SIZE FOR BETTER READABILITY
            dataGridView1.DefaultCellStyle.Font = new Font("Segoe UI", 12F, FontStyle.Regular);
            dataGridView1.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
            dataGridView1.RowTemplate.Height = 40;

            // ENABLE TEXT WRAPPING
            dataGridView1.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
            dataGridView1.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;

            // MIX OF FIXED AND FILL COLUMNS FOR OPTIMAL LAYOUT
            if (dataGridView1.Columns.Count >= 9)
            {
                // FIXED WIDTH COLUMNS
                dataGridView1.Columns[0].AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
                dataGridView1.Columns[0].Width = 18;

                dataGridView1.Columns[1].AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
                dataGridView1.Columns[1].Width = 80;

                dataGridView1.Columns[2].AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
                dataGridView1.Columns[2].Width = 130;

                dataGridView1.Columns[6].AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
                dataGridView1.Columns[6].Width = 60;

                dataGridView1.Columns[7].AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
                dataGridView1.Columns[7].Width = 45;

                dataGridView1.Columns[8].AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
                dataGridView1.Columns[8].Width = 18;

                // FLEXIBLE COLUMNS
                dataGridView1.Columns[3].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                dataGridView1.Columns[3].FillWeight = 200;

                dataGridView1.Columns[4].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                dataGridView1.Columns[4].FillWeight = 90;

                dataGridView1.Columns[5].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                dataGridView1.Columns[5].FillWeight = 140;
            }
        }

        private void pictureBox1_Click(object sender, EventArgs e)
        {
            this.Dispose();
        }

        public void LoadRecords()
        {
            int i = 0;
            dataGridView1.Rows.Clear();
            try
            {
                cn.Open();
                cm = new SqlCommand("SELECT p.pcode, p.barcode, p.pdesc, b.brand, c.category, p.price, ISNULL(p.qty, 0) as qty FROM tblProduct AS p INNER JOIN tblBrand AS b ON b.id = p.bid INNER JOIN tblCategory AS c ON c.id = p.cid WHERE p.is_deleted = 'Available' AND p.pdesc LIKE @search ORDER BY p.pdesc", cn);
                cm.Parameters.AddWithValue("@search", "%" + txtSearch.Text + "%");
                dr = cm.ExecuteReader();
                while (dr.Read())
                {
                    i++;
                    dataGridView1.Rows.Add(i, dr[0].ToString(), dr[1].ToString(), dr[2].ToString(), dr[3].ToString(), dr[4].ToString(), dr[5].ToString(), dr[6].ToString());
                }
                dr.Close();
                cn.Close();
            }
            catch (Exception ex)
            {
                if (cn.State == ConnectionState.Open)
                    cn.Close();
                MessageBox.Show("Error loading products: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void txtSearch_TextChanged(object sender, EventArgs e)
        {
            LoadRecords();
        }

        private void dataGridView1_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            string colName = dataGridView1.Columns[e.ColumnIndex].Name;
            if (colName == "Select")
            {
                try
                {
                    string pcode = dataGridView1.Rows[e.RowIndex].Cells[1].Value?.ToString() ?? "";
                    string qtyStr = dataGridView1.Rows[e.RowIndex].Cells[7].Value?.ToString() ?? "0";
                    string transno = f.lblTransno.Text;

                    if (!int.TryParse(qtyStr, out int qty))
                    {
                        qty = 0;
                    }

                    // Check if product has stock
                    if (qty <= 0)
                    {
                        MessageBox.Show("This product is out of stock (Qty: 0). Please add stock first before selling.", "Out of Stock", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    // GET BOTH RETAIL AND WHOLESALE PRICES FROM DATABASE
                    double retailPrice = 0;
                    double wholesalePrice = 0;

                    cn.Open();
                    cm = new SqlCommand("SELECT price, wholesale_price FROM tblProduct WHERE pcode = @pcode", cn);
                    cm.Parameters.AddWithValue("@pcode", pcode);
                    dr = cm.ExecuteReader();
                    if (dr.Read())
                    {
                        retailPrice = dr["price"] != DBNull.Value ? double.Parse(dr["price"].ToString()) : 0;
                        wholesalePrice = dr["wholesale_price"] != DBNull.Value ? double.Parse(dr["wholesale_price"].ToString()) : 0;
                    }
                    dr.Close();
                    cn.Close();

                    // DETERMINE WHICH PRICE TO USE BASED ON WHOLESALE MODE
                    double priceToUse;
                    if (f.isWholesaleMode && wholesalePrice > 0)
                    {
                        priceToUse = wholesalePrice; // Use wholesale price
                    }
                    else
                    {
                        priceToUse = retailPrice; // Use retail price
                    }

                    // Pass to quantity form with the correct price
                    frmQty frm = new frmQty(f);
                    frm.ProductDetails(pcode, priceToUse, transno, qty);
                    frm.ShowDialog();

                    this.Dispose();
                }
                catch (Exception ex)
                {
                    if (cn.State == ConnectionState.Open)
                        cn.Close();
                    MessageBox.Show("Error selecting product: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void frmLookUp_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                this.Dispose();
            }
        }
    }
}
