namespace NTA_CRMS.Dialogs;

partial class InventoryItemForm
{
    private System.ComponentModel.IContainer components = null;

    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
        {
            components.Dispose();
        }
        base.Dispose(disposing);
    }

    #region Windows Form Designer generated code

    private void InitializeComponent()
    {
        lblName = new Label();
        txtName = new TextBox();
        lblCategory = new Label();
        cboCategory = new ComboBox();
        lblThreshold = new Label();
        numThreshold = new NumericUpDown();
        lblOpening = new Label();
        numOpening = new NumericUpDown();
        lblError = new Label();
        btnCancel = new Button();
        btnSave = new Button();
        ((System.ComponentModel.ISupportInitialize)numThreshold).BeginInit();
        ((System.ComponentModel.ISupportInitialize)numOpening).BeginInit();
        SuspendLayout();
        // 
        // lblName
        // 
        lblName.AutoSize = true;
        lblName.Location = new Point(16, 14);
        lblName.Name = "lblName";
        lblName.TabIndex = 0;
        lblName.Text = "Item name *";
        // 
        // txtName
        // 
        txtName.MaxLength = 200;
        txtName.Location = new Point(16, 34);
        txtName.Name = "txtName";
        txtName.Size = new Size(368, 23);
        txtName.TabIndex = 1;
        // 
        // lblCategory
        // 
        lblCategory.AutoSize = true;
        lblCategory.Location = new Point(16, 66);
        lblCategory.Name = "lblCategory";
        lblCategory.TabIndex = 2;
        lblCategory.Text = "Category";
        // 
        // cboCategory
        // 
        cboCategory.Location = new Point(16, 86);
        cboCategory.Name = "cboCategory";
        cboCategory.Size = new Size(368, 23);
        cboCategory.TabIndex = 3;
        // 
        // lblThreshold
        // 
        lblThreshold.AutoSize = true;
        lblThreshold.Location = new Point(16, 118);
        lblThreshold.Name = "lblThreshold";
        lblThreshold.TabIndex = 4;
        lblThreshold.Text = "Reorder when stock is at or below *";
        // 
        // numThreshold
        // 
        numThreshold.Maximum = new decimal(100000);
        numThreshold.Location = new Point(16, 138);
        numThreshold.Name = "numThreshold";
        numThreshold.Size = new Size(170, 23);
        numThreshold.TabIndex = 5;
        // 
        // lblOpening
        // 
        lblOpening.AutoSize = true;
        lblOpening.Location = new Point(214, 118);
        lblOpening.Name = "lblOpening";
        lblOpening.TabIndex = 6;
        lblOpening.Text = "Opening stock";
        // 
        // numOpening
        // 
        numOpening.Maximum = new decimal(100000);
        numOpening.Location = new Point(214, 138);
        numOpening.Name = "numOpening";
        numOpening.Size = new Size(170, 23);
        numOpening.TabIndex = 7;
        // 
        // lblError
        // 
        lblError.Location = new Point(16, 170);
        lblError.Name = "lblError";
        lblError.Size = new Size(368, 40);
        lblError.TabIndex = 8;
        lblError.Text = "";
        // 
        // btnCancel
        // 
        btnCancel.DialogResult = DialogResult.Cancel;
        btnCancel.Location = new Point(196, 214);
        btnCancel.Name = "btnCancel";
        btnCancel.Size = new Size(90, 32);
        btnCancel.TabIndex = 9;
        btnCancel.Text = "Cancel";
        // 
        // btnSave
        // 
        btnSave.Location = new Point(292, 214);
        btnSave.Name = "btnSave";
        btnSave.Size = new Size(92, 32);
        btnSave.TabIndex = 10;
        btnSave.Text = "Save";
        btnSave.Click += btnSave_Click;
        // 
        // InventoryItemForm
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(400, 260);
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Inventory item";
        BackColor = Color.White;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        CancelButton = btnCancel;
        Controls.Add(lblName);
        Controls.Add(txtName);
        Controls.Add(lblCategory);
        Controls.Add(cboCategory);
        Controls.Add(lblThreshold);
        Controls.Add(numThreshold);
        Controls.Add(lblOpening);
        Controls.Add(numOpening);
        Controls.Add(lblError);
        Controls.Add(btnCancel);
        Controls.Add(btnSave);
        Name = "InventoryItemForm";
        ((System.ComponentModel.ISupportInitialize)numThreshold).EndInit();
        ((System.ComponentModel.ISupportInitialize)numOpening).EndInit();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Label lblName;
    private TextBox txtName;
    private Label lblCategory;
    private ComboBox cboCategory;
    private Label lblThreshold;
    private NumericUpDown numThreshold;
    private Label lblOpening;
    private NumericUpDown numOpening;
    private Label lblError;
    private Button btnCancel;
    private Button btnSave;
}
