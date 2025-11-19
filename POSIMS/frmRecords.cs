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

namespace POSIMS
{
    public partial class frmRecords : Form
    {
        SqlConnection cn = new SqlConnection();
        SqlCommand cm = new SqlCommand();
        SqlDataReader dr;
        DBConnection dbcon = new DBConnection();

        public frmRecords()
        {
            InitializeComponent();
            cn = new SqlConnection(dbcon.MyConnection());

            // Initialize the cancelled orders grid
            InitializeCancelledOrdersGrid();
        }

        // Initialize Cancelled Orders DataGridView
        private void InitializeCancelledOrdersGrid()
        {
            // Set font and row height for better readability
            dataGridView7.DefaultCellStyle.Font = new Font("Segoe UI", 10F);
            dataGridView7.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            dataGridView7.RowTemplate.Height = 30;

            // Make it read-only (no editing)
            dataGridView7.ReadOnly = true;
            dataGridView7.AllowUserToAddRows = false;

            // Set column widths
            if (dataGridView7.Columns.Count >= 11)
            {
                dataGridView7.Columns[0].Width = 40;   // #
                dataGridView7.Columns[1].Width = 130;  // Transaction #
                dataGridView7.Columns[2].Width = 150;  // Date
                dataGridView7.Columns[3].Width = 80;   // PCode
                dataGridView7.Columns[4].Width = 250;  // Description
                dataGridView7.Columns[5].Width = 80;   // Price
                dataGridView7.Columns[6].Width = 60;   // Qty
                dataGridView7.Columns[7].Width = 100;  // Total
                dataGridView7.Columns[8].Width = 100;  // Voided By
                dataGridView7.Columns[9].Width = 100;  // Cancelled By
                dataGridView7.Columns[10].Width = 200; // Reason

                // Set alignment for numeric columns
                dataGridView7.Columns[5].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight; // Price
                dataGridView7.Columns[6].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter; // Qty
                dataGridView7.Columns[7].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight; // Total
            }
        }

        private void pictureBox1_Click(object sender, EventArgs e)
        {
            this.Dispose();
        }

        public void LoadRecord()
        {
            dataGridView1.Rows.Clear();
            int i = 0;
            try
            {
                cn.Open();
                cm = new SqlCommand(@"
                    SELECT c.pcode, p.pdesc, ISNULL(SUM(c.qty), 0) AS qty, ISNULL(SUM(c.total), 0) AS total 
                    FROM tblCart c
                    INNER JOIN tblProduct p ON c.pcode = p.pcode
                    WHERE CAST(c.sdate AS DATE) BETWEEN @date1 AND @date2 
                    AND c.status = 'Sold'
                    GROUP BY c.pcode, p.pdesc
                    ORDER BY qty DESC", cn);
                cm.Parameters.AddWithValue("@date1", dateTimePicker1.Value.Date);
                cm.Parameters.AddWithValue("@date2", dateTimePicker2.Value.Date);
                dr = cm.ExecuteReader();
                while (dr.Read())
                {
                    i++;
                    dataGridView1.Rows.Add(i, dr["pcode"].ToString(), dr["pdesc"].ToString(), dr["qty"].ToString(), double.Parse(dr["total"].ToString()).ToString("#,##0.00"));
                }
                dr.Close();
                cn.Close();

                if (i == 0)
                {
                    MessageBox.Show("No records found for the selected date range.", "Information", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                if (cn.State == ConnectionState.Open)
                    cn.Close();
                MessageBox.Show("Error loading records: " + ex.Message, "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        // Main method for loading adjustment history
        public void LoadAdjustmentHistory()
        {
            int i = 0;
            dataGridView5.Rows.Clear();
            try
            {
                cn.Open();
                cm = new SqlCommand(@"
                    SELECT 
                        a.referenceno,
                        a.pcode,
                        p.pdesc,
                        a.qty,
                        a.action,
                        a.remarks,
                        a.sdate,
                        a.[user]
                    FROM tbladjustment a
                    INNER JOIN tblProduct p ON a.pcode = p.pcode
                    WHERE CAST(a.sdate AS DATE) BETWEEN @date1 AND @date2
                    ORDER BY a.sdate DESC", cn);
                cm.Parameters.AddWithValue("@date1", dateTimePicker3.Value.Date);
                cm.Parameters.AddWithValue("@date2", dateTimePicker4.Value.Date);
                dr = cm.ExecuteReader();
                while (dr.Read())
                {
                    i++;
                    dataGridView5.Rows.Add(
                        i,
                        dr["referenceno"].ToString(),
                        dr["pcode"].ToString(),
                        dr["pdesc"].ToString(),
                        dr["qty"].ToString(),
                        dr["action"].ToString(),
                        dr["remarks"].ToString(),
                        Convert.ToDateTime(dr["sdate"]).ToString("yyyy-MM-dd HH:mm"),
                        dr["user"].ToString()
                    );
                }
                dr.Close();
                cn.Close();

                if (i == 0)
                {
                    MessageBox.Show("No adjustment records found for the selected date range.", "Information", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                if (cn.State == ConnectionState.Open)
                    cn.Close();
                MessageBox.Show("Error loading adjustment history: " + ex.Message, "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        // Load Cancelled Orders
        public void LoadCancelledOrders()
        {
            try
            {
                int i = 0;
                double totalCancelled = 0;
                dataGridView7.Rows.Clear();

                cn.Open();
                cm = new SqlCommand(@"
                    SELECT 
                        c.transno,
                        c.sdate,
                        c.pcode,
                        p.pdesc,
                        c.price,
                        c.qty,
                        c.total,
                        c.voidby,
                        c.cancelledby,
                        c.reason
                    FROM tblCancel AS c
                    INNER JOIN tblProduct AS p ON c.pcode = p.pcode
                    WHERE CAST(c.sdate AS DATE) BETWEEN @date1 AND @date2
                    ORDER BY c.sdate DESC", cn);

                cm.Parameters.AddWithValue("@date1", DTPCANCELLED.Value.Date);
                cm.Parameters.AddWithValue("@date2", DTPCANCELED1.Value.Date);

                dr = cm.ExecuteReader();
                while (dr.Read())
                {
                    i++;
                    double itemTotal = dr["total"] != DBNull.Value ? double.Parse(dr["total"].ToString()) : 0;
                    totalCancelled += itemTotal;

                    dataGridView7.Rows.Add(
                        i,
                        dr["transno"].ToString(),
                        Convert.ToDateTime(dr["sdate"]).ToString("yyyy-MM-dd HH:mm"),
                        dr["pcode"].ToString(),
                        dr["pdesc"].ToString(),
                        dr["price"] != DBNull.Value ? double.Parse(dr["price"].ToString()).ToString("#,##0.00") : "0.00",
                        dr["qty"].ToString(),
                        itemTotal.ToString("#,##0.00"),
                        dr["voidby"].ToString(),
                        dr["cancelledby"].ToString(),
                        dr["reason"].ToString()
                    );
                }
                dr.Close();
                cn.Close();

                // Show message if no records found
                if (i == 0)
                {
                    MessageBox.Show("No cancelled orders found for the selected date range.", "Information", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                if (cn.State == ConnectionState.Open)
                    cn.Close();
                MessageBox.Show("Error loading cancelled orders: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        // Keep old method name for backwards compatibility with Form1.cs
        public void CancelledOrders()
        {
            // Just call the new method
            LoadAdjustmentHistory();
        }

        private void btnLoad_Click(object sender, EventArgs e)
        {
            LoadRecord();
        }

        private void dataGridView1_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {

        }

        private void button2_Click(object sender, EventArgs e)
        {
            try
            {
                dataGridView2.Rows.Clear();
                int i = 0;
                cn.Open();
                cm = new SqlCommand(@"
                    SELECT c.pcode, p.pdesc, ISNULL(p.costprice, 0) as costprice, c.price, 
                           sum(c.qty) as tot_qty, sum(c.disc) as tot_disc, sum(c.total) as total 
                    FROM tblcart as c 
                    INNER JOIN tblProduct as p ON c.pcode=p.pcode 
                    WHERE status = 'Sold' AND cast(sdate as date) between @date1 and @date2 
                    GROUP BY c.pcode, p.pdesc, c.price, p.costprice", cn);
                cm.Parameters.AddWithValue("@date1", dateTimePicker6.Value.Date);
                cm.Parameters.AddWithValue("@date2", dateTimePicker5.Value.Date);
                dr = cm.ExecuteReader();
                while (dr.Read())
                {
                    i++;
                    dataGridView2.Rows.Add(
                        i,
                        dr["pcode"].ToString(),
                        dr["pdesc"].ToString(),
                        dr["costprice"].ToString(),
                        Double.Parse(dr["price"].ToString()).ToString("#,##0.00"),
                        dr["tot_qty"].ToString(),
                        dr["tot_disc"].ToString(),
                        Double.Parse(dr["total"].ToString()).ToString("#,##0.00")
                    );
                }
                dr.Close();
                cn.Close();

                cn.Open();
                cm = new SqlCommand("select isnull(sum(total),0) from tblcart where status = 'Sold' and cast(sdate as date) between @date1 and @date2", cn);
                cm.Parameters.AddWithValue("@date1", dateTimePicker6.Value.Date);
                cm.Parameters.AddWithValue("@date2", dateTimePicker5.Value.Date);
                lblTotal.Text = Double.Parse(cm.ExecuteScalar().ToString()).ToString("#,##0.00");
                cn.Close();
            }
            catch (Exception ex)
            {
                if (cn.State == ConnectionState.Open)
                    cn.Close();
                MessageBox.Show(ex.Message, "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        public void LoadInventory()
        {
            int i = 0;
            dataGridView4.Rows.Clear();
            try
            {
                cn.Open();
                cm = new SqlCommand(@"
                    SELECT p.pcode, p.barcode, p.pdesc, b.brand, c.category, p.price, 
                           ISNULL(p.qty, 0) as qty, ISNULL(p.reorder, 0) as reorder 
                    FROM tblProduct AS p 
                    INNER JOIN tblbrand AS b ON p.bid = b.id 
                    INNER JOIN tblcategory AS c ON p.cid = c.id 
                    WHERE p.is_deleted = 'Available'", cn);
                dr = cm.ExecuteReader();
                while (dr.Read())
                {
                    i++;
                    dataGridView4.Rows.Add(
                        i,
                        dr["pcode"].ToString(),
                        dr["barcode"].ToString(),
                        dr["pdesc"].ToString(),
                        dr["brand"].ToString(),
                        dr["category"].ToString(),
                        dr["price"].ToString(),
                        dr["reorder"].ToString(),
                        dr["qty"].ToString()
                    );
                }
                dr.Close();
                cn.Close();
            }
            catch (Exception ex)
            {
                if (cn.State == ConnectionState.Open)
                    cn.Close();
                MessageBox.Show("Error loading inventory: " + ex.Message, "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        public void LoadCriticalItems()
        {
            dataGridView3.Rows.Clear();
            int i = 0;
            try
            {
                cn.Open();
                cm = new SqlCommand(@"
                    SELECT p.pcode, p.barcode, p.pdesc, b.brand, c.category, p.price, 
                           ISNULL(p.reorder, 0) as reorder, ISNULL(p.qty, 0) as qty, 
                           CASE WHEN ISNULL(p.qty, 0) <= ISNULL(p.reorder, 0) THEN 'REORDER' ELSE 'OK' END as status
                    FROM tblProduct p
                    INNER JOIN tblBrand b ON p.bid = b.id
                    INNER JOIN tblCategory c ON p.cid = c.id
                    WHERE p.is_deleted = 'Available' AND ISNULL(p.qty, 0) <= ISNULL(p.reorder, 0)
                    ORDER BY p.qty ASC", cn);
                dr = cm.ExecuteReader();
                while (dr.Read())
                {
                    i++;
                    dataGridView3.Rows.Add(
                        i,
                        dr["pcode"].ToString(),
                        dr["barcode"].ToString(),
                        dr["pdesc"].ToString(),
                        dr["brand"].ToString(),
                        dr["category"].ToString(),
                        dr["price"].ToString(),
                        dr["reorder"].ToString(),
                        dr["qty"].ToString(),
                        dr["status"].ToString()
                    );
                }
                dr.Close();
                cn.Close();
            }
            catch (Exception ex)
            {
                if (cn.State == ConnectionState.Open)
                    cn.Close();
                MessageBox.Show("Error loading critical items: " + ex.Message, "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void linkLabel1_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            frmInventoryReport frm = new frmInventoryReport();
            frm.LoadReport();
            frm.ShowDialog();
        }

        private void button3_Click(object sender, EventArgs e)
        {
            LoadAdjustmentHistory();
        }

        public void LoadStockInHistory()
        {
            int i = 0;
            dataGridView6.Rows.Clear();
            try
            {
                cn.Open();
                cm = new SqlCommand(@"
                    SELECT 
                        s.id,
                        s.refno,
                        s.pcode,
                        p.pdesc,
                        ISNULL(s.qty, 0) as qty,
                        s.sdate,
                        s.stockinby
                    FROM tblstockin s
                    INNER JOIN tblProduct p ON s.pcode = p.pcode
                    WHERE CAST(s.sdate AS DATE) BETWEEN @date1 AND @date2 
                    AND s.status = 'Done'
                    ORDER BY s.sdate DESC", cn);

                cm.Parameters.AddWithValue("@date1", date1.Value.Date);
                cm.Parameters.AddWithValue("@date2", date2.Value.Date);

                dr = cm.ExecuteReader();
                while (dr.Read())
                {
                    i++;
                    dataGridView6.Rows.Add(
                        i,
                        dr["id"].ToString(),
                        dr["refno"].ToString(),
                        dr["pcode"].ToString(),
                        dr["pdesc"].ToString(),
                        dr["qty"].ToString(),
                        Convert.ToDateTime(dr["sdate"]).ToString("yyyy-MM-dd"),
                        dr["stockinby"].ToString()
                    );
                }
                dr.Close();
                cn.Close();
            }
            catch (Exception ex)
            {
                if (cn.State == ConnectionState.Open)
                    cn.Close();
                MessageBox.Show("Error loading stock-in history: " + ex.Message, "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void button4_Click(object sender, EventArgs e)
        {
            LoadStockInHistory();
        }

        private void dataGridView4_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {

        }

        private void dataGridView5_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {

        }

        private void dataGridView2_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {

        }

        private void dataGridView3_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {

        }

        private void panel4_Paint(object sender, PaintEventArgs e)
        {

        }

        private void panel7_Paint(object sender, PaintEventArgs e)
        {

        }

        private void lblTotal_Click(object sender, EventArgs e)
        {

        }

        private void panel2_Paint(object sender, PaintEventArgs e)
        {

        }

        private void DTPCANCELLED_ValueChanged(object sender, EventArgs e)
        {

        }

        private void DTPCANCELED1_ValueChanged(object sender, EventArgs e)
        {

        }

        // LOAD CANCELLED ORDERS BUTTON CLICK
        private void CanceledordersBtn_Click(object sender, EventArgs e)
        {
            LoadCancelledOrders();
        }

        private void dataGridView7_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {

        }
    }
}
