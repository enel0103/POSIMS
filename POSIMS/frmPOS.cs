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
using Tulpep.NotificationWindow;

namespace POSIMS
{
    public partial class frmPOS : Form
    {
        String id;
        String price;
        SqlConnection cn = new SqlConnection();
        SqlCommand cm = new SqlCommand();
        DBConnection dbcon = new DBConnection();
        SqlDataReader dr;
        string stitle = "Simple POS System";
        int qty;
        frmSecurity f;

        // WHOLESALE MODE VARIABLE
        public bool isWholesaleMode = false;

        public frmPOS(frmSecurity frm)
        {
            InitializeComponent();
            lblDate.Text = DateTime.Now.ToLongDateString();
            cn = new SqlConnection(dbcon.MyConnection());
            this.KeyPreview = true;
            f = frm;

            // INCREASE CART DATAGRID FONT SIZE FOR BETTER READABILITY
            dataGridView1.DefaultCellStyle.Font = new Font("Segoe UI", 14F, FontStyle.Regular);
            dataGridView1.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 14F, FontStyle.Bold);
            dataGridView1.RowTemplate.Height = 35;

            // INITIALIZE WHOLESALE LABEL
            UpdateWholesaleLabel();

            NotifyCriticalItems();
        }

        public void NotifyCriticalItems()
        {
            string critical = "";
            cn.Open();
            cm = new SqlCommand("select count(*) from vwCriticalItems", cn);
            string count = cm.ExecuteScalar().ToString();
            cn.Close();

            int i = 0;
            cn.Open();
            cm = new SqlCommand("select * from vwCriticalItems", cn);
            dr = cm.ExecuteReader();
            while (dr.Read())
            {
                i++;
                critical += i + ". " + dr["pdesc"].ToString() + Environment.NewLine;
            }
            dr.Close();
            cn.Close();

            if (i > 0)
            {
                PopupNotifier popup = new PopupNotifier();
                popup.Image = Properties.Resources.error;
                popup.TitleText = count + " CRITICAL ITEM(S)";
                popup.ContentText = critical;
                popup.Popup();
            }
        }

        // UPDATE WHOLESALE LABEL TO SHOW CURRENT MODE
        private void UpdateWholesaleLabel()
        {
            if (isWholesaleMode)
            {
                lblWholesale.Text = "WHOLESALE";
                lblWholesale.ForeColor = Color.Orange;
            }
            else
            {
                lblWholesale.Text = "RETAIL";
                lblWholesale.ForeColor = Color.White;
            }
        }

        public void GetTransNo()
        {
            try
            {
                string sdate = DateTime.Now.ToString("yyyyMMdd");
                string transno;
                int count;
                cn.Open();
                cm = new SqlCommand("select top 1 transno from tblcart where transno like '" + sdate + "%' order by id desc", cn);
                dr = cm.ExecuteReader();
                dr.Read();
                if (dr.HasRows)
                {
                    transno = dr[0].ToString();
                    count = int.Parse(transno.Substring(8, 4));
                    lblTransno.Text = sdate + (count + 1);
                }
                else
                {
                    transno = sdate + "1001";
                    lblTransno.Text = transno;
                }
                dr.Close();
                cn.Close();
            }
            catch (Exception ex)
            {
                cn.Close();
                MessageBox.Show(ex.Message, stitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void btnNew_Click(object sender, EventArgs e)
        {
            if (dataGridView1.Rows.Count > 0)
            {
                return;
            }
            GetTransNo();
            txtSearch.Enabled = true;
            txtSearch.Focus();
        }

        private void txtSearch_Click(object sender, EventArgs e)
        {

        }

        private void button12_Click(object sender, EventArgs e)
        {

        }

        private void button16_Click(object sender, EventArgs e)
        {

        }

        private void txtSearch_TextChanged(object sender, EventArgs e)
        {
            try
            {
                if (txtSearch.Text == String.Empty) { return; }
                else
                {
                    String _pcode;
                    double _price;
                    int _qty;
                    cn.Open();

                    cm = new SqlCommand("select * from tblproduct where barcode like @barcode", cn);
                    cm.Parameters.AddWithValue("@barcode", txtSearch.Text);
                    dr = cm.ExecuteReader();
                    dr.Read();
                    if (dr.HasRows)
                    {
                        qty = dr["qty"] != DBNull.Value ? int.Parse(dr["qty"].ToString()) : 0;
                        _pcode = dr["pcode"].ToString();

                        // DEBUG: Show wholesale mode status
                        string debugInfo = $"Wholesale Mode: {isWholesaleMode}\n";
                        debugInfo += $"Product: {dr["pdesc"].ToString()}\n";
                        debugInfo += $"SRP: {dr["price"].ToString()}\n";
                        debugInfo += $"Wholesale: {(dr["wholesale_price"] != DBNull.Value ? dr["wholesale_price"].ToString() : "NULL")}\n";

                        // CHECK WHOLESALE MODE AND USE APPROPRIATE PRICE
                        if (isWholesaleMode)
                        {
                            // Use wholesale price if available and greater than 0
                            double wholesalePrice = dr["wholesale_price"] != DBNull.Value
                                ? double.Parse(dr["wholesale_price"].ToString())
                                : 0;

                            debugInfo += $"Wholesale Price Value: {wholesalePrice}\n";

                            if (wholesalePrice > 0)
                            {
                                _price = wholesalePrice;
                                debugInfo += $"Using WHOLESALE price: {_price}";
                            }
                            else
                            {
                                // No wholesale price set, use retail price
                                _price = double.Parse(dr["price"].ToString());
                                debugInfo += $"Wholesale price is 0, using RETAIL: {_price}";
                            }
                        }
                        else
                        {
                            // Use regular retail price
                            _price = double.Parse(dr["price"].ToString());
                            debugInfo += $"Using RETAIL price: {_price}";
                        }

                        // SHOW DEBUG MESSAGE
                        MessageBox.Show(debugInfo, "DEBUG - Price Selection", MessageBoxButtons.OK, MessageBoxIcon.Information);

                        _qty = int.Parse(txtQty.Text);

                        dr.Close();
                        cn.Close();

                        AddToCart(_pcode, _price, _qty);

                        // CLEAR THE BARCODE TEXTBOX AFTER ADDING
                        txtSearch.Clear();
                        txtSearch.Focus();
                    }
                    else
                    {
                        dr.Close();
                        cn.Close();
                    }
                }
            }
            catch (Exception ex)
            {
                cn.Close();
                MessageBox.Show(ex.Message, stitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }


        private void AddToCart(String _pcode, double _price, int _qty)
        {
            String id = "";
            bool found = false;
            int cart_qty = 0;
            cn.Open();
            cm = new SqlCommand("Select * from tblcart where transno = @transno and pcode = @pcode", cn);
            cm.Parameters.AddWithValue("@transno", lblTransno.Text);
            cm.Parameters.AddWithValue("@pcode", _pcode);
            dr = cm.ExecuteReader();
            dr.Read();
            if (dr.HasRows)
            {
                found = true;
                id = (dr["id"].ToString());
                cart_qty = int.Parse(dr["qty"].ToString());
            }
            else { found = false; }
            dr.Close();
            cn.Close();

            if (found == true)
            {
                if (qty < (int.Parse(txtQty.Text) + cart_qty))
                {
                    MessageBox.Show("Unable to proceed. Remaining qty on hand is " + qty, "Insufficient Stock", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                cn.Open();
                cm = new SqlCommand("update tblcart set qty = (qty + " + _qty + "), total = (price * (qty + " + _qty + ")) where id = '" + id + "'", cn);
                cm.ExecuteNonQuery();
                cn.Close();

                LoadCart();
            }
            else
            {
                if (qty < int.Parse(txtQty.Text))
                {
                    MessageBox.Show("Unable to proceed. Remaining qty on hand is " + qty, "Insufficient Stock", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                cn.Open();
                cm = new SqlCommand("insert into tblcart (transno, pcode, price, qty, sdate, cashier, status, disc, total)values(@transno, @pcode, @price, @qty, @sdate, @cashier, @status, @disc, @total)", cn);
                cm.Parameters.AddWithValue("@transno", lblTransno.Text);
                cm.Parameters.AddWithValue("@pcode", _pcode);
                cm.Parameters.AddWithValue("@price", _price);
                cm.Parameters.AddWithValue("@qty", _qty);
                cm.Parameters.AddWithValue("@sdate", DateTime.Now);
                cm.Parameters.AddWithValue("@cashier", lblUser.Text);
                cm.Parameters.AddWithValue("@status", "Pending");
                cm.Parameters.AddWithValue("@disc", 0);
                cm.Parameters.AddWithValue("@total", _price * _qty);
                cm.ExecuteNonQuery();
                cn.Close();

                LoadCart();
            }
        }

        public void LoadCart()
        {
            try
            {
                Boolean hasrecord = false;
                dataGridView1.Rows.Clear();
                int i = 0;
                double total = 0;
                double discount = 0;
                cn.Open();
                cm = new SqlCommand("SELECT c.id, c.pcode, p.pdesc, c.price, c.qty, c.disc, c.total FROM tblcart AS c INNER JOIN tblproduct AS p ON c.pcode = p.pcode WHERE transno = @transno AND status = @status AND p.is_deleted = 'Available'", cn);

                cm.Parameters.AddWithValue("@transno", lblTransno.Text);
                cm.Parameters.AddWithValue("@status", "Pending");
                dr = cm.ExecuteReader();
                while (dr.Read())
                {
                    i++;
                    double itemTotal, itemDiscount;
                    if (double.TryParse(dr["total"].ToString(), out itemTotal))
                    {
                        total += itemTotal;
                    }
                    if (double.TryParse(dr["disc"].ToString(), out itemDiscount))
                    {
                        discount += itemDiscount;
                    }
                    dataGridView1.Rows.Add(i, dr["id"].ToString(), dr["pcode"].ToString(), dr["pdesc"].ToString(), dr["price"].ToString(), dr["qty"].ToString(), dr["disc"].ToString(), itemTotal.ToString("#,##0.00"), "ADD 1 QTY", "REMOVE 1 QTY");

                    hasrecord = true;
                }
                dr.Close();
                cn.Close();

                lblTotal.Text = total.ToString("#,##0.00");
                lblDiscount.Text = discount.ToString("#,##0.00");

                // UPDATE WHOLESALE LABEL
                UpdateWholesaleLabel();

                GetCartTotal();
                if (hasrecord == true) { btnSettle.Enabled = true; btnDiscount.Enabled = true; btnCancel.Enabled = true; } else { btnSettle.Enabled = false; btnDiscount.Enabled = false; btnCancel.Enabled = false; }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, stitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                cn.Close();
            }
        }

        public void GetCartTotal()
        {
            double discount, sales;
            if (double.TryParse(lblDiscount.Text, out discount) && double.TryParse(lblTotal.Text, out sales))
            {
                // Calculate the sales AFTER discount
                double salesAfterDiscount = sales - discount;

                // Calculate VAT on the discounted amount
                double vat = salesAfterDiscount * dbcon.GetVal();
                double vatable = salesAfterDiscount - vat;

                lblVat.Text = vat.ToString("#,##0.00");
                lblVatable.Text = vatable.ToString("#,##0.00");
                lblDisplayTotal.Text = salesAfterDiscount.ToString("#,##0.00");
            }
        }

        private void btnSearch_Click(object sender, EventArgs e)
        {
            if (lblTransno.Text == "00000000000000") { return; }
            frmLookUp frm = new frmLookUp(this);
            frm.LoadRecords();
            frm.ShowDialog();
        }

        private void dataGridView1_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            string colName = dataGridView1.Columns[e.ColumnIndex].Name;
            if (colName == "Delete")
            {
                if (MessageBox.Show("Remove this item?", stitle, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    cn.Open();
                    cm = new SqlCommand("delete from tblcart where id like '" + dataGridView1.Rows[e.RowIndex].Cells[1].Value.ToString() + "'", cn);
                    cm.ExecuteNonQuery();
                    cn.Close();
                    MessageBox.Show("Item has successfully removed", stitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    LoadCart();
                }
            }
            else if (colName == "colAdd")
            {
                int i = 0;
                cn.Open();
                cm = new SqlCommand("select sum(qty) as qty from tblproduct where pcode like '" + dataGridView1.Rows[e.RowIndex].Cells[2].Value.ToString() + "' group by pcode", cn);
                i = int.Parse(cm.ExecuteScalar().ToString());

                cn.Close();

                if (int.Parse(dataGridView1.Rows[e.RowIndex].Cells[5].Value.ToString()) < i)
                {
                    cn.Open();
                    cm = new SqlCommand("update tblcart set qty = qty +" + int.Parse(txtQty.Text) + ", total = price * (qty + " + int.Parse(txtQty.Text) + ") where transno like '" + lblTransno.Text + "' and pcode like '" + dataGridView1.Rows[e.RowIndex].Cells[2].Value.ToString() + "'", cn);
                    cm.ExecuteNonQuery();
                    cn.Close();

                    LoadCart();
                }
                else
                {
                    MessageBox.Show("Remaining qty on hand is " + i + "!", "Out of Stock", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }
            else if (colName == "colRemove")
            {
                int i = 0;
                cn.Open();
                cm = new SqlCommand("select sum(qty) as qty from tblcart where pcode like '" + dataGridView1.Rows[e.RowIndex].Cells[2].Value.ToString() + "'and transno like '" + lblTransno.Text + "' group by transno, pcode", cn);
                i = int.Parse(cm.ExecuteScalar().ToString());

                cn.Close();

                if (i > 1)
                {
                    cn.Open();
                    cm = new SqlCommand("update tblcart set qty = qty -" + int.Parse(txtQty.Text) + ", total = price * (qty - " + int.Parse(txtQty.Text) + ") where transno like '" + lblTransno.Text + "' and pcode like '" + dataGridView1.Rows[e.RowIndex].Cells[2].Value.ToString() + "'", cn);
                    cm.ExecuteNonQuery();
                    cn.Close();

                    LoadCart();
                }
                else
                {
                    MessageBox.Show("Remaining qty on cart is " + i + "!", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }
        }

        private void btnDiscount_Click(object sender, EventArgs e)
        {
            frmDiscount frm = new frmDiscount(this);
            frm.lblID.Text = id;
            frm.txtPrice.Text = price;
            frm.ShowDialog();
        }

        private void dataGridView1_SelectionChanged(object sender, EventArgs e)
        {
            int i = dataGridView1.CurrentRow.Index;
            id = dataGridView1[1, i].Value.ToString();
            price = dataGridView1[7, i].Value.ToString();
        }

        private void timer1_Tick(object sender, EventArgs e)
        {
            lblTime.Text = DateTime.Now.ToString("hh:mm:ss tt");
            lblDate1.Text = DateTime.Now.ToLongDateString();
        }

        private void lblTime_Click(object sender, EventArgs e)
        {

        }

        private void btnSettle_Click(object sender, EventArgs e)
        {
            frmSettle frm = new frmSettle(this);
            frm.txtSale.Text = lblDisplayTotal.Text;
            frm.ShowDialog();
        }

        private void button7_Click(object sender, EventArgs e)
        {
            if (dataGridView1.Rows.Count > 0)
            {
                MessageBox.Show("Unable to logout. Please cancel the transaction.", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (MessageBox.Show("Are you sure you want to Logout?", "Logout", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                this.Hide();
                frmSecurity frm = new frmSecurity();
                frm.ShowDialog();
            }
        }

        private void btnSales_Click(object sender, EventArgs e)
        {
            frmSoldItems frm = new frmSoldItems();
            frm.dt1.Enabled = false;
            frm.dt2.Enabled = false;
            frm.suser = lblUser.Text;
            frm.cboCashier.Enabled = false;
            frm.cboCashier.Text = lblUser.Text;
            frm.ShowDialog();
        }

        private void lblTransno_Click(object sender, EventArgs e)
        {

        }

        private void frmPOS_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.F1)
            {
                btnNew_Click(sender, e);
            }
            else if (e.KeyCode == Keys.F2)
            {
                btnSearch_Click(sender, e);
            }
            else if (e.KeyCode == Keys.F3)
            {
                btnDiscount_Click(sender, e);
            }
            else if (e.KeyCode == Keys.F4)
            {
                btnSettle_Click(sender, e);
            }
            else if (e.KeyCode == Keys.F5)
            {
                btnCancel_Click(sender, e);
            }
            else if (e.KeyCode == Keys.F6)
            {
                btnSales_Click(sender, e);
            }
            else if (e.KeyCode == Keys.F7)
            {
                btnChangePass_Click(sender, e);
            }
            else if (e.KeyCode == Keys.F8)
            {
                txtSearch.SelectionStart = 0;
                txtSearch.SelectionLength = txtSearch.Text.Length;
            }
            else if (e.KeyCode == Keys.F9)
            {
                // TOGGLE WHOLESALE MODE WITH F9 KEY
                btnWholesale_Click(sender, e);
            }
            else if (e.KeyCode == Keys.F10)
            {
                button7_Click(sender, e);
            }
        }

        private void label3_Click(object sender, EventArgs e)
        {

        }

        private void btnChangePass_Click(object sender, EventArgs e)
        {
            frmChangePassword frm = new frmChangePassword(this);
            frm.ShowDialog();
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            if (MessageBox.Show("Remove all items from cart?", "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                cn.Open();
                cm = new SqlCommand("delete from tblcart where transno like '" + lblTransno.Text + "'", cn);
                cm.ExecuteNonQuery();
                cn.Close();
                MessageBox.Show("All items has been successfully removed!", "Remove Item", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadCart();
            }
        }

        private void dataGridView2_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {

        }

        private void lblDisplayTotal_Click(object sender, EventArgs e)
        {

        }

        // WHOLESALE MODE TOGGLE BUTTON
        private void btnWholesale_Click(object sender, EventArgs e)
        {
            if (dataGridView1.Rows.Count > 0)
            {
                MessageBox.Show("Cannot change pricing mode with items in cart.\n\nPlease settle or clear the current transaction first.", "Cart Not Empty", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            isWholesaleMode = !isWholesaleMode;

            if (isWholesaleMode)
            {
                // Change button appearance to show wholesale mode is ON
                btnWholesale.BackColor = Color.Orange;
                btnWholesale.ForeColor = Color.Black;
                btnWholesale.Text = "[F9] ✓ WHOLESALE ON";

                MessageBox.Show("🏢 WHOLESALE MODE ACTIVATED\n\nWholesale prices will be used for all items.", "Wholesale Mode", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                // Reset button appearance
                btnWholesale.BackColor = Color.FromArgb(128, 0, 128); // Purple to match your theme
                btnWholesale.ForeColor = Color.White;
                btnWholesale.Text = "[F9] Wholesale Mode";

                MessageBox.Show("🛒 RETAIL MODE ACTIVATED\n\nRegular retail prices will be used.", "Retail Mode", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }

            // Update the wholesale label
            UpdateWholesaleLabel();
        }

        private void label12_Click(object sender, EventArgs e)
        {

        }

        private void label4_Click(object sender, EventArgs e)
        {

        }

        private void lblVatable_Click(object sender, EventArgs e)
        {

        }

        private void lblVat_Click(object sender, EventArgs e)
        {

        }

        private void panel6_Paint(object sender, PaintEventArgs e)
        {

        }
    }
}
