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
    public partial class frmProduct : Form
    {
        SqlConnection cn = new SqlConnection();
        SqlCommand cm = new SqlCommand();
        DBConnection dbcon = new DBConnection();
        SqlDataReader dr;
        frmProductList flist;

        public frmProduct(frmProductList frm)
        {
            InitializeComponent();
            cn = new SqlConnection(dbcon.MyConnection());
            flist = frm;
            LoadCategory();
            LoadBrand();
        }

        private void pictureBox1_Click(object sender, EventArgs e)
        {
            this.Dispose();
        }

        public void LoadCategory()
        {
            cboCategory.Items.Clear();
            cn.Open();
            cm = new SqlCommand("select category from tblcategory", cn);
            dr = cm.ExecuteReader();
            while (dr.Read())
            {
                cboCategory.Items.Add(dr[0].ToString());
            }
            dr.Close();
            cn.Close();
        }

        public void LoadBrand()
        {
            cboBrand.Items.Clear();
            cn.Open();
            cm = new SqlCommand("select brand from tblbrand", cn);
            dr = cm.ExecuteReader();
            while (dr.Read())
            {
                cboBrand.Items.Add(dr[0].ToString());
            }
            dr.Close();
            cn.Close();
        }

        public void SetProductDetails(string productCode)
        {
            try
            {
                cn.Open();
                cm = new SqlCommand("SELECT pcode, barcode, pdesc, bid, cid, costprice, price, wholesale_price, reorder FROM tblProduct WHERE pcode = @pcode", cn);
                cm.Parameters.AddWithValue("@pcode", productCode);
                dr = cm.ExecuteReader();
                if (dr.Read())
                {
                    // Basic info
                    txtPcode.Text = dr["pcode"].ToString();
                    txtBarcode.Text = dr["barcode"].ToString();
                    txtPdesc.Text = dr["pdesc"].ToString();

                    // Cost Price (what you paid to supplier)
                    txtCostPrice.Text = dr["costprice"] != DBNull.Value ? dr["costprice"].ToString() : "0";

                    // SRP (selling price to customers)
                    txtPrice.Text = dr["price"] != DBNull.Value ? dr["price"].ToString() : "0";

                    // Wholesale Price (selling price to wholesale customers)
                    txtWholesale.Text = dr["wholesale_price"] != DBNull.Value ? dr["wholesale_price"].ToString() : "0";

                    // Re-Order Level (integer only)
                    txtReorder.Text = dr["reorder"] != DBNull.Value ? Convert.ToInt32(dr["reorder"]).ToString() : "0";

                    // Load brand and category names
                    cboBrand.SelectedItem = GetBrandNameById(dr["bid"].ToString());
                    cboCategory.SelectedItem = GetCategoryNameById(dr["cid"].ToString());
                }
                dr.Close();
                cn.Close();
            }
            catch (Exception ex)
            {
                if (cn.State == ConnectionState.Open)
                    cn.Close();
                MessageBox.Show("Error loading product: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private string GetBrandNameById(string brandId)
        {
            string brandName = "";
            cn.Open();
            cm = new SqlCommand("SELECT brand FROM tblBrand WHERE id = @id", cn);
            cm.Parameters.AddWithValue("@id", brandId);
            dr = cm.ExecuteReader();
            if (dr.Read())
            {
                brandName = dr["brand"].ToString();
            }
            dr.Close();
            cn.Close();
            return brandName;
        }

        private string GetCategoryNameById(string categoryId)
        {
            string categoryName = "";
            cn.Open();
            cm = new SqlCommand("SELECT category FROM tblCategory WHERE id = @id", cn);
            cm.Parameters.AddWithValue("@id", categoryId);
            dr = cm.ExecuteReader();
            if (dr.Read())
            {
                categoryName = dr["category"].ToString();
            }
            dr.Close();
            cn.Close();
            return categoryName;
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            try
            {
                // Validate all required fields
                if (string.IsNullOrEmpty(txtPcode.Text) || string.IsNullOrEmpty(txtBarcode.Text) ||
                    string.IsNullOrEmpty(txtPdesc.Text) || string.IsNullOrEmpty(cboBrand.Text) ||
                    string.IsNullOrEmpty(cboCategory.Text) || string.IsNullOrEmpty(txtCostPrice.Text) ||
                    string.IsNullOrEmpty(txtPrice.Text) || string.IsNullOrEmpty(txtReorder.Text))
                {
                    MessageBox.Show("Please fill in all required fields.", "Required Fields", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (MessageBox.Show("Are you sure you want to save this Product?", "Save Product", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    string bid = ""; string cid = "";
                    cn.Open();
                    cm = new SqlCommand("Select id from tblBrand where brand = @brand", cn);
                    cm.Parameters.AddWithValue("@brand", cboBrand.Text);
                    dr = cm.ExecuteReader();
                    dr.Read();
                    if (dr.HasRows)
                    {
                        bid = dr[0].ToString();
                    }
                    dr.Close();
                    cn.Close();

                    cn.Open();
                    cm = new SqlCommand("Select id from tblCategory where category = @category", cn);
                    cm.Parameters.AddWithValue("@category", cboCategory.Text);
                    dr = cm.ExecuteReader();
                    dr.Read();
                    if (dr.HasRows)
                    {
                        cid = dr[0].ToString();
                    }
                    dr.Close();
                    cn.Close();

                    // Parse wholesale price (0 if empty or invalid)
                    double wholesalePrice = 0;
                    if (!string.IsNullOrWhiteSpace(txtWholesale.Text))
                    {
                        double.TryParse(txtWholesale.Text, out wholesalePrice);
                    }

                    cn.Open();
                    cm = new SqlCommand("INSERT INTO tblProduct (pcode, barcode, pdesc, bid, cid, costprice, price, wholesale_price, reorder) VALUES(@pcode, @barcode, @pdesc, @bid, @cid, @costprice, @price, @wholesale_price, @reorder)", cn);
                    cm.Parameters.AddWithValue("@pcode", txtPcode.Text);
                    cm.Parameters.AddWithValue("@barcode", txtBarcode.Text);
                    cm.Parameters.AddWithValue("@pdesc", txtPdesc.Text);
                    cm.Parameters.AddWithValue("@bid", bid);
                    cm.Parameters.AddWithValue("@cid", cid);
                    cm.Parameters.AddWithValue("@costprice", double.Parse(txtCostPrice.Text));
                    cm.Parameters.AddWithValue("@price", double.Parse(txtPrice.Text));
                    cm.Parameters.AddWithValue("@wholesale_price", wholesalePrice);
                    cm.Parameters.AddWithValue("@reorder", int.Parse(txtReorder.Text));
                    cm.ExecuteNonQuery();
                    cn.Close();
                    MessageBox.Show("Product has been successfully saved.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    Clear();
                    flist.LoadRecords();
                }
            }
            catch (Exception ex)
            {
                if (cn.State == ConnectionState.Open)
                    cn.Close();
                MessageBox.Show(ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnUpdate_Click(object sender, EventArgs e)
        {
            try
            {
                // Validate all required fields
                if (string.IsNullOrEmpty(txtPcode.Text))
                {
                    MessageBox.Show("Product Code is required.", "Required Field", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtPcode.Focus();
                    return;
                }

                if (string.IsNullOrEmpty(txtBarcode.Text))
                {
                    MessageBox.Show("Barcode is required.", "Required Field", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtBarcode.Focus();
                    return;
                }

                if (string.IsNullOrEmpty(txtPdesc.Text))
                {
                    MessageBox.Show("Description is required.", "Required Field", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtPdesc.Focus();
                    return;
                }

                if (string.IsNullOrEmpty(cboBrand.Text))
                {
                    MessageBox.Show("Brand is required.", "Required Field", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    cboBrand.Focus();
                    return;
                }

                if (string.IsNullOrEmpty(cboCategory.Text))
                {
                    MessageBox.Show("Category is required.", "Required Field", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    cboCategory.Focus();
                    return;
                }

                if (string.IsNullOrEmpty(txtCostPrice.Text))
                {
                    MessageBox.Show("Cost Price is required.", "Required Field", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtCostPrice.Focus();
                    return;
                }

                if (string.IsNullOrEmpty(txtPrice.Text))
                {
                    MessageBox.Show("SRP is required.", "Required Field", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtPrice.Focus();
                    return;
                }

                if (string.IsNullOrEmpty(txtReorder.Text))
                {
                    MessageBox.Show("Re-Order Level is required.", "Required Field", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtReorder.Focus();
                    return;
                }

                // Parse numeric values with error handling
                double costPrice;
                if (!double.TryParse(txtCostPrice.Text, out costPrice))
                {
                    MessageBox.Show("Cost Price must be a valid number.", "Invalid Format", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    txtCostPrice.Focus();
                    return;
                }

                double srp;
                if (!double.TryParse(txtPrice.Text, out srp))
                {
                    MessageBox.Show("SRP must be a valid number.", "Invalid Format", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    txtPrice.Focus();
                    return;
                }

                // Parse wholesale price (0 if empty or invalid)
                double wholesalePrice = 0;
                if (!string.IsNullOrWhiteSpace(txtWholesale.Text))
                {
                    if (!double.TryParse(txtWholesale.Text, out wholesalePrice))
                    {
                        MessageBox.Show("Wholesale Price must be a valid number.", "Invalid Format", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        txtWholesale.Focus();
                        return;
                    }
                }

                int reorder;
                if (!int.TryParse(txtReorder.Text, out reorder))
                {
                    MessageBox.Show("Re-Order Level must be a valid whole number.", "Invalid Format", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    txtReorder.Focus();
                    return;
                }

                if (MessageBox.Show("Are you sure you want to update this Product?", "Update Product", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    string bid = ""; string cid = "";
                    cn.Open();
                    cm = new SqlCommand("Select id from tblBrand where brand = @brand", cn);
                    cm.Parameters.AddWithValue("@brand", cboBrand.Text);
                    dr = cm.ExecuteReader();
                    dr.Read();
                    if (dr.HasRows)
                    {
                        bid = dr[0].ToString();
                    }
                    dr.Close();
                    cn.Close();

                    cn.Open();
                    cm = new SqlCommand("Select id from tblCategory where category = @category", cn);
                    cm.Parameters.AddWithValue("@category", cboCategory.Text);
                    dr = cm.ExecuteReader();
                    dr.Read();
                    if (dr.HasRows)
                    {
                        cid = dr[0].ToString();
                    }
                    dr.Close();
                    cn.Close();

                    cn.Open();
                    cm = new SqlCommand("UPDATE tblProduct SET barcode = @barcode, pdesc = @pdesc, bid = @bid, cid = @cid, costprice = @costprice, price = @price, wholesale_price = @wholesale_price, reorder = @reorder WHERE pcode = @pcode", cn);
                    cm.Parameters.AddWithValue("@pcode", txtPcode.Text);
                    cm.Parameters.AddWithValue("@barcode", txtBarcode.Text);
                    cm.Parameters.AddWithValue("@pdesc", txtPdesc.Text);
                    cm.Parameters.AddWithValue("@bid", bid);
                    cm.Parameters.AddWithValue("@cid", cid);
                    cm.Parameters.AddWithValue("@costprice", costPrice);
                    cm.Parameters.AddWithValue("@price", srp);
                    cm.Parameters.AddWithValue("@wholesale_price", wholesalePrice);
                    cm.Parameters.AddWithValue("@reorder", reorder);
                    cm.ExecuteNonQuery();
                    cn.Close();
                    MessageBox.Show("Product has been successfully updated.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    Clear();
                    flist.LoadRecords();
                    this.Dispose();
                }
            }
            catch (Exception ex)
            {
                if (cn.State == ConnectionState.Open)
                    cn.Close();
                MessageBox.Show("Error: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        public void Clear()
        {
            txtCostPrice.Clear();
            txtPrice.Clear();
            txtWholesale.Clear(); // Clear wholesale price
            txtPdesc.Clear();
            txtPcode.Clear();
            txtBarcode.Clear();
            txtReorder.Clear();
            cboBrand.Text = "";
            cboCategory.Text = "";
            txtPcode.Focus();
            btnSave.Enabled = true;
            btnUpdate.Enabled = false;
        }

        private void button1_Click(object sender, EventArgs e)
        {
            Clear();
        }

        private void txtPrice_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar == 46)
            {
                //accept . character
            }
            else if (e.KeyChar == 8)
            {
                // accept backspace
            }
            else if ((e.KeyChar < 48) || (e.KeyChar > 57)) //ascii code 48-57 between 0-9
            {
                e.Handled = true;
            }
        }

        private void txtPcode_TextChanged(object sender, EventArgs e)
        {

        }

        private void frmProduct_Load(object sender, EventArgs e)
        {

        }
    }
}
