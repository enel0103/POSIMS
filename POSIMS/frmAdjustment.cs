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
    public partial class frmAdjustment : Form
    {
        SqlConnection cn = new SqlConnection();
        SqlCommand cm = new SqlCommand();
        DBConnection dbcon = new DBConnection();
        SqlDataReader dr;

        Form1 f;
        int _qty = 0;
        public frmAdjustment(Form1 f)
        {
            InitializeComponent();
            cn = new SqlConnection(dbcon.MyConnection());
            this.f = f;

            // FIXED: Make command dropdown read-only (selection only)
            cboCommand.DropDownStyle = ComboBoxStyle.DropDownList;

            LoadRecords();
            ReferenceNo(); // Generate reference number on form load
        }

        private void pictureBox1_Click(object sender, EventArgs e)
        {
            this.Dispose();
        }

        public void ReferenceNo()
        {
            Random rnd = new Random();
            txtReference.Text = rnd.Next().ToString();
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
                MessageBox.Show("Error loading products: " + ex.Message, "ERROR", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void txtSearch_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar == 13)
            {
                LoadRecords();
            }
        }

        private void dataGridView1_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            string colName = dataGridView1.Columns[e.ColumnIndex].Name;
            if (colName == "Select")
            {
                txtPcode.Text = dataGridView1.Rows[e.RowIndex].Cells[1].Value.ToString();
                txtDesc.Text = dataGridView1.Rows[e.RowIndex].Cells[4].Value.ToString() + " " + dataGridView1.Rows[e.RowIndex].Cells[5].Value.ToString();

                // FIXED: Safe parsing with error handling
                string qtyValue = dataGridView1.Rows[e.RowIndex].Cells[7].Value?.ToString() ?? "0";
                if (!int.TryParse(qtyValue, out _qty))
                {
                    MessageBox.Show("Invalid or missing stock quantity for this product.", "ERROR", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
            }
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            try
            {
                // Validation 1: Product selected
                if (string.IsNullOrWhiteSpace(txtPcode.Text))
                {
                    MessageBox.Show("Please select a product first.", "WARNING", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // Validation 2: Quantity entered
                if (string.IsNullOrWhiteSpace(txtQty.Text))
                {
                    MessageBox.Show("Please enter adjustment quantity.", "WARNING", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtQty.Focus();
                    return;
                }

                if (!int.TryParse(txtQty.Text, out int adjustmentQty) || adjustmentQty <= 0)
                {
                    MessageBox.Show("Please enter a valid quantity greater than 0.", "WARNING", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtQty.Focus();
                    return;
                }

                // Validation 3: Command selected
                if (string.IsNullOrWhiteSpace(cboCommand.Text))
                {
                    MessageBox.Show("Please select a command (ADD TO INVENTORY or REMOVE FROM INVENTORY).", "WARNING", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    cboCommand.Focus();
                    return;
                }

                // Validation 4: Valid command
                if (cboCommand.Text != "REMOVE FROM INVENTORY" && cboCommand.Text != "ADD TO INVENTORY")
                {
                    MessageBox.Show("Invalid command. Please select either 'ADD TO INVENTORY' or 'REMOVE FROM INVENTORY'.", "WARNING", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    cboCommand.Focus();
                    return;
                }

                // Validation 5: REQUIRED REMARKS (for audit trail)
                if (string.IsNullOrWhiteSpace(txtRemarks.Text) || txtRemarks.Text.Trim().Length < 5)
                {
                    MessageBox.Show("Please enter a detailed reason for this adjustment (minimum 5 characters).\n\nExamples:\n• Expired products removed\n• Physical inventory count correction\n• Damaged/broken items\n• Spoiled goods\n• Theft/loss\n• Data entry correction",
                        "Remarks Required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtRemarks.Focus();
                    return;
                }

                // Calculate new stock amount
                int newStock = (cboCommand.Text == "ADD TO INVENTORY") ? _qty + adjustmentQty : _qty - adjustmentQty;

                // Validation 6: Only check stock when REMOVING
                if (cboCommand.Text == "REMOVE FROM INVENTORY")
                {
                    if (adjustmentQty > _qty)
                    {
                        MessageBox.Show("Cannot remove " + adjustmentQty + " items. Current stock is only " + _qty + ".", "WARNING", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                }

                // Confirmation dialog with summary
                string confirmMessage = $"═══════════════════════════════════\n" +
                                       $"STOCK ADJUSTMENT CONFIRMATION\n" +
                                       $"═══════════════════════════════════\n\n" +
                                       $"Action: {cboCommand.Text}\n" +
                                       $"Product: {txtDesc.Text}\n" +
                                       $"Product Code: {txtPcode.Text}\n\n" +
                                       $"Current Stock: {_qty}\n" +
                                       $"Adjustment: {adjustmentQty}\n" +
                                       $"New Stock: {newStock}\n\n" +
                                       $"Reason: {txtRemarks.Text}\n" +
                                       $"Reference #: {txtReference.Text}\n" +
                                       $"User: {txtUser.Text}\n" +
                                       $"Date: {DateTime.Now.ToString("yyyy-MM-dd HH:mm")}\n\n" +
                                       $"═══════════════════════════════════\n" +
                                       $"This action will be logged and recorded.\n" +
                                       $"Do you want to proceed?";

                if (MessageBox.Show(confirmMessage, "Confirm Stock Adjustment", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                {
                    return;
                }

                // Execute adjustment
                if (cboCommand.Text == "REMOVE FROM INVENTORY")
                {
                    SqlStatement("update tblproduct set qty = (qty - " + adjustmentQty + ") where pcode = '" + txtPcode.Text + "'");
                }
                else if (cboCommand.Text == "ADD TO INVENTORY")
                {
                    SqlStatement("update tblproduct set qty = ISNULL(qty, 0) + " + adjustmentQty + " where pcode = '" + txtPcode.Text + "'");
                }

                // Log adjustment to tbladjustment
                SqlStatement("insert into tbladjustment(referenceno, pcode, qty, action, remarks, sdate, [user]) values('" +
                    txtReference.Text + "','" +
                    txtPcode.Text + "','" +
                    adjustmentQty + "','" +
                    cboCommand.Text + "','" +
                    txtRemarks.Text.Replace("'", "''") + "','" +  // Escape single quotes
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "','" +
                    txtUser.Text + "')");

                MessageBox.Show("Stock has been successfully adjusted!\n\nReference #: " + txtReference.Text + "\nNew Stock: " + newStock,
                    "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);

                LoadRecords();
                Clear();
            }
            catch (Exception ex)
            {
                if (cn.State == ConnectionState.Open)
                    cn.Close();
                MessageBox.Show("Error: " + ex.Message, "ERROR", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        public void Clear()
        {
            txtDesc.Clear();
            txtPcode.Clear();
            txtQty.Clear();
            txtReference.Clear();
            txtRemarks.Clear();
            cboCommand.SelectedIndex = -1;
            _qty = 0;
            ReferenceNo(); // Generate new reference number
        }

        public void SqlStatement(string _sql)
        {
            cn.Open();
            cm = new SqlCommand(_sql, cn);
            cm.ExecuteNonQuery();
            cn.Close();
        }
    }
}
