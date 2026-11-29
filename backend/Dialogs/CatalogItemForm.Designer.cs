namespace NTA_CRMS.Dialogs;

partial class CatalogItemForm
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
        lblCode = new Label();
        cboCode = new ComboBox();
        lblAmount = new Label();
        numAmount = new NumericUpDown();
        lblAmount2 = new Label();
        numAmount2 = new NumericUpDown();
        lblNumber1 = new Label();
        numNumber1 = new NumericUpDown();
        lblNumber2 = new Label();
        numNumber2 = new NumericUpDown();
        chkNumber2None = new CheckBox();
        lblDate1 = new Label();
        dtpDate1 = new DateTimePicker();
        lblDate2 = new Label();
        dtpDate2 = new DateTimePicker();
        chkActive = new CheckBox();
        lblHint = new Label();
        lblError = new Label();
        btnSave = new Button();
        btnCancel = new Button();
        ((System.ComponentModel.ISupportInitialize)numAmount).BeginInit();
        ((System.ComponentModel.ISupportInitialize)numAmount2).BeginInit();
        ((System.ComponentModel.ISupportInitialize)numNumber1).BeginInit();
        ((System.ComponentModel.ISupportInitialize)numNumber2).BeginInit();
        SuspendLayout();
        // 
        // lblName
        // 
        lblName.AutoSize = true;
        lblName.Location = new Point(20, 16);
        lblName.Name = "lblName";
        lblName.TabIndex = 0;
        lblName.Text = "Name *";
        // 
        // txtName
        // 
        txtName.MaxLength = 100;
        txtName.Location = new Point(20, 36);
        txtName.Name = "txtName";
        txtName.Size = new Size(400, 23);
        txtName.TabIndex = 1;
        // 
        // lblCode
        // 
        lblCode.AutoSize = true;
        lblCode.Location = new Point(20, 70);
        lblCode.Name = "lblCode";
        lblCode.TabIndex = 2;
        lblCode.Text = "Type *";
        // 
        // cboCode
        // 
        cboCode.DropDownStyle = ComboBoxStyle.DropDownList;
        cboCode.Location = new Point(20, 90);
        cboCode.Name = "cboCode";
        cboCode.Size = new Size(200, 23);
        cboCode.TabIndex = 3;
        // 
        // lblAmount
        // 
        lblAmount.AutoSize = true;
        lblAmount.Location = new Point(20, 124);
        lblAmount.Name = "lblAmount";
        lblAmount.TabIndex = 4;
        lblAmount.Text = "Amount *";
        // 
        // numAmount
        // 
        numAmount.DecimalPlaces = 0;
        numAmount.Maximum = new decimal(new int[] { 1000000, 0, 0, 0 });
        numAmount.ThousandsSeparator = true;
        numAmount.Location = new Point(20, 144);
        numAmount.Name = "numAmount";
        numAmount.Size = new Size(190, 23);
        numAmount.TabIndex = 5;
        // 
        // lblAmount2
        // 
        lblAmount2.AutoSize = true;
        lblAmount2.Location = new Point(230, 124);
        lblAmount2.Name = "lblAmount2";
        lblAmount2.TabIndex = 6;
        lblAmount2.Text = "To *";
        // 
        // numAmount2
        // 
        numAmount2.DecimalPlaces = 0;
        numAmount2.Maximum = new decimal(new int[] { 1000000, 0, 0, 0 });
        numAmount2.ThousandsSeparator = true;
        numAmount2.Location = new Point(230, 144);
        numAmount2.Name = "numAmount2";
        numAmount2.Size = new Size(190, 23);
        numAmount2.TabIndex = 7;
        // 
        // lblNumber1
        // 
        lblNumber1.AutoSize = true;
        lblNumber1.Location = new Point(20, 178);
        lblNumber1.Name = "lblNumber1";
        lblNumber1.TabIndex = 8;
        lblNumber1.Text = "Number *";
        // 
        // numNumber1
        // 
        numNumber1.Maximum = new decimal(new int[] { 999, 0, 0, 0 });
        numNumber1.Location = new Point(20, 198);
        numNumber1.Name = "numNumber1";
        numNumber1.Size = new Size(190, 23);
        numNumber1.TabIndex = 9;
        // 
        // lblNumber2
        // 
        lblNumber2.AutoSize = true;
        lblNumber2.Location = new Point(230, 178);
        lblNumber2.Name = "lblNumber2";
        lblNumber2.TabIndex = 10;
        lblNumber2.Text = "Number *";
        // 
        // numNumber2
        // 
        numNumber2.Maximum = new decimal(new int[] { 999, 0, 0, 0 });
        numNumber2.Location = new Point(230, 198);
        numNumber2.Name = "numNumber2";
        numNumber2.Size = new Size(190, 23);
        numNumber2.TabIndex = 11;
        // 
        // chkNumber2None
        // 
        chkNumber2None.Location = new Point(230, 226);
        chkNumber2None.Name = "chkNumber2None";
        chkNumber2None.Size = new Size(200, 22);
        chkNumber2None.TabIndex = 12;
        chkNumber2None.Text = "Top rank (no next test)";
        chkNumber2None.CheckedChanged += chkNumber2None_CheckedChanged;
        // 
        // lblDate1
        // 
        lblDate1.AutoSize = true;
        lblDate1.Location = new Point(20, 254);
        lblDate1.Name = "lblDate1";
        lblDate1.TabIndex = 13;
        lblDate1.Text = "Valid from";
        // 
        // dtpDate1
        // 
        dtpDate1.Format = DateTimePickerFormat.Short;
        dtpDate1.ShowCheckBox = true;
        dtpDate1.Checked = false;
        dtpDate1.Location = new Point(20, 274);
        dtpDate1.Name = "dtpDate1";
        dtpDate1.Size = new Size(190, 23);
        dtpDate1.TabIndex = 14;
        // 
        // lblDate2
        // 
        lblDate2.AutoSize = true;
        lblDate2.Location = new Point(230, 254);
        lblDate2.Name = "lblDate2";
        lblDate2.TabIndex = 15;
        lblDate2.Text = "Valid until";
        // 
        // dtpDate2
        // 
        dtpDate2.Format = DateTimePickerFormat.Short;
        dtpDate2.ShowCheckBox = true;
        dtpDate2.Checked = false;
        dtpDate2.Location = new Point(230, 274);
        dtpDate2.Name = "dtpDate2";
        dtpDate2.Size = new Size(190, 23);
        dtpDate2.TabIndex = 16;
        // 
        // chkActive
        // 
        chkActive.Location = new Point(20, 308);
        chkActive.Name = "chkActive";
        chkActive.Size = new Size(300, 24);
        chkActive.TabIndex = 17;
        chkActive.Text = "Active (offered to staff)";
        // 
        // lblHint
        // 
        lblHint.ForeColor = Color.FromArgb(98, 112, 120);
        lblHint.Location = new Point(20, 338);
        lblHint.Name = "lblHint";
        lblHint.Size = new Size(400, 48);
        lblHint.TabIndex = 18;
        lblHint.Text = "";
        // 
        // lblError
        // 
        lblError.Location = new Point(20, 388);
        lblError.Name = "lblError";
        lblError.Size = new Size(400, 48);
        lblError.TabIndex = 19;
        lblError.Text = "";
        // 
        // btnSave
        // 
        btnSave.Location = new Point(226, 442);
        btnSave.Name = "btnSave";
        btnSave.Size = new Size(100, 32);
        btnSave.TabIndex = 20;
        btnSave.Text = "Save";
        btnSave.Click += btnSave_Click;
        // 
        // btnCancel
        // 
        btnCancel.DialogResult = DialogResult.Cancel;
        btnCancel.Location = new Point(332, 442);
        btnCancel.Name = "btnCancel";
        btnCancel.Size = new Size(88, 32);
        btnCancel.TabIndex = 21;
        btnCancel.Text = "Cancel";
        // 
        // CatalogItemForm
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(440, 490);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        AcceptButton = btnSave;
        CancelButton = btnCancel;
        Text = "Catalog entry";
        Controls.Add(lblName);
        Controls.Add(txtName);
        Controls.Add(lblCode);
        Controls.Add(cboCode);
        Controls.Add(lblAmount);
        Controls.Add(numAmount);
        Controls.Add(lblAmount2);
        Controls.Add(numAmount2);
        Controls.Add(lblNumber1);
        Controls.Add(numNumber1);
        Controls.Add(lblNumber2);
        Controls.Add(numNumber2);
        Controls.Add(chkNumber2None);
        Controls.Add(lblDate1);
        Controls.Add(dtpDate1);
        Controls.Add(lblDate2);
        Controls.Add(dtpDate2);
        Controls.Add(chkActive);
        Controls.Add(lblHint);
        Controls.Add(lblError);
        Controls.Add(btnSave);
        Controls.Add(btnCancel);
        Name = "CatalogItemForm";
        ((System.ComponentModel.ISupportInitialize)numAmount).EndInit();
        ((System.ComponentModel.ISupportInitialize)numAmount2).EndInit();
        ((System.ComponentModel.ISupportInitialize)numNumber1).EndInit();
        ((System.ComponentModel.ISupportInitialize)numNumber2).EndInit();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Label lblName;
    private TextBox txtName;
    private Label lblCode;
    private ComboBox cboCode;
    private Label lblAmount;
    private NumericUpDown numAmount;
    private Label lblAmount2;
    private NumericUpDown numAmount2;
    private Label lblNumber1;
    private NumericUpDown numNumber1;
    private Label lblNumber2;
    private NumericUpDown numNumber2;
    private CheckBox chkNumber2None;
    private Label lblDate1;
    private DateTimePicker dtpDate1;
    private Label lblDate2;
    private DateTimePicker dtpDate2;
    private CheckBox chkActive;
    private Label lblHint;
    private Label lblError;
    private Button btnSave;
    private Button btnCancel;
}
