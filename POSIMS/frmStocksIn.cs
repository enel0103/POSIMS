using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml.Serialization;

namespace POSIMS
{
    public partial class frmStocksIn : Form
    {
        SqlConnection cn = new SqlConnection();
        SqlCommand cm = new SqlCommand();
        DBConnection dbcon = new DBConnection();
        SqlDataReader dr;
        string stitle = "Simple POS System";
        string dateFormat = "yyyy-MM-dd";

        public frmStocksIn()
        {
            InitializeComponent();
            cn = new SqlConnection(dbcon.MyConnection());
            LoadVendor();
        }

        private void pictureBox1_Click(object sender, EventArgs e)
        {
            this.Dispose();
        }

        private void dataGridView1_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {

        }

        // FIXED: Proper column mapping and handle NULL vendors
        public void LoadStockIn()
        {
            int i = 0;
            dataGridView2.Rows.Clear();
            cn.Open();
            // Use LEFT JOIN to include records with NULL vendor
            cm = new SqlCommand(@"
                SELECT 
                    s.id,           
                    s.refno,        
                    s.pcode,        
                    p.pdesc,        
                    s.qty,          
                    s.sdate,        
                    s.stockinby,    
                    ISNULL(v.vendor, 'No Vendor') as vendor
                FROM tblstockin s
                INNER JOIN tblProduct p ON s.pcode = p.pcode
                LEFT JOIN tblVendor v ON s.vendorid = v.id
                WHERE s.refno = @refno AND s.status = 'Pending'
                ORDER BY s.id", cn);
            cm.Parameters.AddWithValue("@refno", txtRefNo.Text);
            dr = cm.ExecuteReader();
            while (dr.Read())
            {
                i++;
                // Add in the exact same order as your grid columns:
                // #, ID, REF#, PCODE, DESCRIPTION, QTY, STOCK IN DATE, STOCK IN BY, SUPPLIER
                dataGridView2.Rows.Add(
                    i,                         // Column 0: #
                    dr["id"].ToString(),       // Column 1: ID (hidden/internal)
                    dr["refno"].ToString(),    // Column 2: REF#
                    dr["pcode"].ToString(),    // Column 3: PCODE
                    dr["pdesc"].ToString(),    // Column 4: DESCRIPTION
                    dr["qty"].ToString(),      // Column 5: QTY
                    Convert.ToDateTime(dr["sdate"]).ToString("yyyy-MM-dd"), // Column 6: STOCK IN DATE
                    dr["stockinby"].ToString(), // Column 7: STOCK IN BY
                    dr["vendor"].ToString()     // Column 8: SUPPLIER (shows "No Vendor" if NULL)
                );
            }
            dr.Close();
            cn.Close();
        }

        // FIXED: Handle NULL vendors and proper date parsing
        private void LoadStockInHistory()
        {
            int i = 0;
            dataGridView1.Rows.Clear();
            try
            {
                cn.Open();
                // Use LEFT JOIN to include records with NULL vendor
                cm = new SqlCommand(@"
                    SELECT 
                        s.id,
                        s.refno,
                        s.pcode,
                        p.pdesc,
                        s.qty,
                        s.sdate,
                        s.stockinby,
                        ISNULL(v.vendor, 'No Vendor') as vendor,
                        s.status
                    FROM tblstockin s
                    INNER JOIN tblProduct p ON s.pcode = p.pcode
                    LEFT JOIN tblVendor v ON s.vendorid = v.id
                    WHERE CAST(s.sdate AS DATE) BETWEEN @date1 AND @date2 
                    AND s.status = 'Done'
                    ORDER BY s.sdate DESC", cn);

                cm.Parameters.AddWithValue("@date1", date1.Value.Date);
                cm.Parameters.AddWithValue("@date2", date2.Value.Date);

                dr = cm.ExecuteReader();
                while (dr.Read())
                {
                    i++;
                    // Add data to history grid
                    dataGridView1.Rows.Add(
                        i,                                                      // #
                        dr["id"].ToString(),                                    // ID
                        dr["refno"].ToString(),                                 // REF#
                        dr["pcode"].ToString(),                                 // PCODE
                        dr["pdesc"].ToString(),                                 // DESCRIPTION
                        dr["qty"].ToString(),                                   // QTY
                        Convert.ToDateTime(dr["sdate"]).ToString("yyyy-MM-dd"), // STOCK IN DATE
                        dr["stockinby"].ToString(),                             // STOCK IN BY
                        dr["vendor"].ToString(),                                // SUPPLIER
                        dr["status"].ToString()                                 // Order Status
                    );
                }
                dr.Close();
                cn.Close();
            }
            catch (Exception ex)
            {
                if (cn.State == ConnectionState.Open)
                    cn.Close();
                MessageBox.Show("Error loading history: " + ex.Message, stitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        public void Clear()
        {
            txtBy.Clear();
            txtRefNo.Clear();
            dt1.Value = DateTime.Now;
        }

        private void dataGridView2_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            string colName = dataGridView2.Columns[e.ColumnIndex].Name;
            if (colName == "colDelete")
            {
                if (MessageBox.Show("Remove this item?", stitle, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    cn.Open();
                    cm = new SqlCommand("delete from tblstockin where id = @id", cn);
                    cm.Parameters.AddWithValue("@id", dataGridView2.Rows[e.RowIndex].Cells[1].Value.ToString());
                    cm.ExecuteNonQuery();
                    cn.Close();
                    MessageBox.Show("Items has been successfully removed", stitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    LoadStockIn();
                }
            }
        }

        private void linkLabel1_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            frmSearchProductStockin frm = new frmSearchProductStockin(this);
            frm.LoadProduct();
            frm.ShowDialog();
        }

        // FIXED: Read correct cell indexes, validate qty, and handle NULL values
        private void btnSave_Click(object sender, EventArgs e)
        {
            try
            {
                if (dataGridView2.Rows.Count == 0)
                {
                    MessageBox.Show("No items to save.", stitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (MessageBox.Show("Are you sure you want to save these records?", stitle, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                    return;

                for (int r = 0; r < dataGridView2.Rows.Count; r++)
                {
                    // Column indexes based on LoadStockIn mapping:
                    // 0:# 1:ID 2:REF# 3:PCODE 4:DESCRIPTION 5:QTY 6:DATE 7:STOCKINBY 8:SUPPLIER

                    string pcode = dataGridView2.Rows[r].Cells[3].Value?.ToString() ?? "";
                    string qtyText = dataGridView2.Rows[r].Cells[5].Value?.ToString() ?? "0";

                    if (!int.TryParse(qtyText, out int qty) || qty <= 0)
                    {
                        MessageBox.Show($"Row {r + 1}: Please enter a valid quantity greater than 0.", stitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    string id = dataGridView2.Rows[r].Cells[1].Value?.ToString() ?? "";

                    // 1) Update product qty - FIXED: Handle NULL values with ISNULL
                    cn.Open();
                    string query = "UPDATE tblProduct SET qty = ISNULL(qty, 0) + @qty WHERE pcode = @pcode";
                    cm = new SqlCommand(query, cn);
                    cm.Parameters.AddWithValue("@qty", qty);
                    cm.Parameters.AddWithValue("@pcode", pcode);
                    cm.ExecuteNonQuery();
                    cn.Close();

                    // 2) Update tblstockin qty and mark as Done
                    cn.Open();
                    query = "UPDATE tblstockin SET qty = @qty, status = 'Done' WHERE id = @id";
                    cm = new SqlCommand(query, cn);
                    cm.Parameters.AddWithValue("@qty", qty);
                    cm.Parameters.AddWithValue("@id", id);
                    cm.ExecuteNonQuery();
                    cn.Close();
                }

                Clear();
                LoadStockIn();
                MessageBox.Show("Stock-in records saved successfully!", stitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                cn.Close();
                MessageBox.Show(ex.Message, stitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void btnLoad_Click(object sender, EventArgs e)
        {
            LoadStockInHistory();
        }

        private void frmStocksIn_Load(object sender, EventArgs e)
        {

        }

        public void LoadVendor()
        {
            cn.Open();
            cm = new SqlCommand("select * from tblVendor", cn);
            dr = cm.ExecuteReader();
            while (dr.Read())
            {
                cboVendor.Items.Add(dr["vendor"].ToString());
            }
            dr.Close();
            cn.Close();
        }

        private void cboVendor_KeyPress(object sender, KeyPressEventArgs e)
        {
            e.Handled = true;
        }

        private void cboVendor_TextChanged(object sender, EventArgs e)
        {
            cn.Open();
            cm = new SqlCommand("select * from tblVendor where vendor like @vendor", cn);
            cm.Parameters.AddWithValue("@vendor", cboVendor.Text);
            dr = cm.ExecuteReader();
            dr.Read();
            if (dr.HasRows)
            {
                lblVendorID.Text = dr["id"].ToString();
                txtContact.Text = dr["contactperson"].ToString();
                txtAddress.Text = dr["address"].ToString();
            }
            dr.Close();
            cn.Close();
        }

        private void linkLabel2_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            Random rnd = new Random();
            txtRefNo.Clear();
            txtRefNo.Text = rnd.Next().ToString();
        }

        private void cboVendor_SelectedIndexChanged(object sender, EventArgs e)
        {

        }

        private void dataGridView1_CellContentClick_1(object sender, DataGridViewCellEventArgs e)
        {

        }

        private void panel1_Paint(object sender, PaintEventArgs e)
        {

        }
    }
}
