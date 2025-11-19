using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace POSIMS
{
    public partial class frmCancelDetails : Form
    {
        frmSoldItems f;
        public frmCancelDetails(frmSoldItems frm)
        {
            InitializeComponent();
            f = frm;
        }

        private void pictureBox1_Click(object sender, EventArgs e)
        {
            this.Dispose();
        }

        private void cboAction_KeyPress(object sender, KeyPressEventArgs e)
        {
            e.Handled = true;
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            try
            {
                // Validate required fields
                if (string.IsNullOrEmpty(cboAction.Text))
                {
                    MessageBox.Show("Please select 'Add to Inventory' option.", "Required Field", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    cboAction.Focus();
                    return;
                }

                if (string.IsNullOrEmpty(txtCancelQty.Text) || txtCancelQty.Text == "0")
                {
                    MessageBox.Show("Please enter cancelled quantity.", "Required Field", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtCancelQty.Focus();
                    return;
                }

                if (string.IsNullOrEmpty(txtReason.Text))
                {
                    MessageBox.Show("Please enter reason for cancellation.", "Required Field", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtReason.Focus();
                    return;
                }

                // Validate quantity
                if (int.Parse(txtCancelQty.Text) > int.Parse(txtQty.Text))
                {
                    MessageBox.Show("Cancelled quantity cannot exceed original quantity (" + txtQty.Text + ").", "Invalid Quantity", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtCancelQty.Focus();
                    return;
                }

                // Open void confirmation form
                frmVoid voidForm = new frmVoid(this);
                voidForm.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        public void RefreshList()
        {
            f.LoadRecords();
        }

        private void cboAction_SelectedIndexChanged(object sender, EventArgs e)
        {

        }

        private void frmCancelDetails_Load(object sender, EventArgs e)
        {

        }
    }
}
