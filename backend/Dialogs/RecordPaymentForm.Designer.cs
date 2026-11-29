namespace NTA_CRMS.Dialogs;

partial class RecordPaymentForm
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
        lblAthlete = new Label();
        cboAthlete = new ComboBox();
        lblCharge = new Label();
        cboCharge = new ComboBox();
        lblChargeType = new Label();
        cboChargeType = new ComboBox();
        lblPrice = new Label();
        numPrice = new NumericUpDown();
        lblDiscount = new Label();
        cboDiscount = new ComboBox();
        lblAmountDue = new Label();
        txtAmountDue = new TextBox();
        lblTendered = new Label();
        numTendered = new NumericUpDown();
        lblChange = new Label();
        txtChange = new TextBox();
        lblMethod = new Label();
        cboMethod = new ComboBox();
        lblPaymentDate = new Label();
        dtpPaymentDate = new DateTimePicker();
        lblAutoFill = new Label();
        lblValidation = new Label();
        lblRecordedBy = new Label();
        btnCancel = new Button();
        btnSave = new Button();
        ((System.ComponentModel.ISupportInitialize)numPrice).BeginInit();
        ((System.ComponentModel.ISupportInitialize)numTendered).BeginInit();
        SuspendLayout();
        // 
        // lblAthlete
        // 
        lblAthlete.AutoSize = true;
        lblAthlete.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        lblAthlete.Location = new Point(16, 14);
        lblAthlete.Name = "lblAthlete";
        lblAthlete.TabIndex = 0;
        lblAthlete.Text = "Athlete payee *";
        // 
        // cboAthlete
        // 
        cboAthlete.Location = new Point(16, 34);
        cboAthlete.Name = "cboAthlete";
        cboAthlete.Size = new Size(334, 23);
        cboAthlete.TabIndex = 1;
        cboAthlete.SelectedIndexChanged += cboAthlete_SelectedIndexChanged;
        cboAthlete.Leave += cboAthlete_SelectedIndexChanged;
        // 
        // lblCharge
        // 
        lblCharge.AutoSize = true;
        lblCharge.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        lblCharge.Location = new Point(370, 14);
        lblCharge.Name = "lblCharge";
        lblCharge.TabIndex = 2;
        lblCharge.Text = "Pay for *";
        // 
        // cboCharge
        // 
        cboCharge.DropDownStyle = ComboBoxStyle.DropDownList;
        cboCharge.Location = new Point(370, 34);
        cboCharge.Name = "cboCharge";
        cboCharge.Size = new Size(334, 23);
        cboCharge.TabIndex = 3;
        cboCharge.SelectedIndexChanged += cboCharge_SelectedIndexChanged;
        // 
        // lblChargeType
        // 
        lblChargeType.AutoSize = true;
        lblChargeType.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        lblChargeType.Location = new Point(16, 70);
        lblChargeType.Name = "lblChargeType";
        lblChargeType.TabIndex = 4;
        lblChargeType.Text = "Charge type *";
        // 
        // cboChargeType
        // 
        cboChargeType.DropDownStyle = ComboBoxStyle.DropDownList;
        cboChargeType.Location = new Point(16, 90);
        cboChargeType.Name = "cboChargeType";
        cboChargeType.Size = new Size(334, 23);
        cboChargeType.TabIndex = 5;
        cboChargeType.SelectedIndexChanged += cboChargeType_SelectedIndexChanged;
        // 
        // lblPrice
        // 
        lblPrice.AutoSize = true;
        lblPrice.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        lblPrice.Location = new Point(370, 70);
        lblPrice.Name = "lblPrice";
        lblPrice.TabIndex = 6;
        lblPrice.Text = "Price (pre-filled, editable)";
        // 
        // numPrice
        // 
        numPrice.DecimalPlaces = 2;
        numPrice.ThousandsSeparator = true;
        numPrice.Maximum = new decimal(new int[] { 1000000, 0, 0, 0 });
        numPrice.Location = new Point(370, 90);
        numPrice.Name = "numPrice";
        numPrice.Size = new Size(334, 23);
        numPrice.TabIndex = 7;
        numPrice.ValueChanged += Amounts_Changed;
        numPrice.KeyUp += Amount_KeyUp;
        // 
        // lblDiscount
        // 
        lblDiscount.AutoSize = true;
        lblDiscount.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        lblDiscount.Location = new Point(16, 126);
        lblDiscount.Name = "lblDiscount";
        lblDiscount.TabIndex = 8;
        lblDiscount.Text = "Discount";
        // 
        // cboDiscount
        // 
        cboDiscount.DropDownStyle = ComboBoxStyle.DropDownList;
        cboDiscount.Location = new Point(16, 146);
        cboDiscount.Name = "cboDiscount";
        cboDiscount.Size = new Size(334, 23);
        cboDiscount.TabIndex = 9;
        cboDiscount.SelectedIndexChanged += Amounts_Changed;
        // 
        // lblAmountDue
        // 
        lblAmountDue.AutoSize = true;
        lblAmountDue.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        lblAmountDue.Location = new Point(370, 126);
        lblAmountDue.Name = "lblAmountDue";
        lblAmountDue.TabIndex = 10;
        lblAmountDue.Text = "Amount due";
        // 
        // txtAmountDue
        // 
        txtAmountDue.ReadOnly = true;
        txtAmountDue.TabStop = false;
        txtAmountDue.BackColor = Color.FromArgb(244, 246, 246);
        txtAmountDue.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        txtAmountDue.Location = new Point(370, 146);
        txtAmountDue.Name = "txtAmountDue";
        txtAmountDue.Size = new Size(334, 23);
        txtAmountDue.TabIndex = 11;
        // 
        // lblTendered
        // 
        lblTendered.AutoSize = true;
        lblTendered.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        lblTendered.Location = new Point(16, 182);
        lblTendered.Name = "lblTendered";
        lblTendered.TabIndex = 12;
        lblTendered.Text = "Amount tendered *";
        // 
        // numTendered
        // 
        numTendered.DecimalPlaces = 2;
        numTendered.ThousandsSeparator = true;
        numTendered.Maximum = new decimal(new int[] { 1000000, 0, 0, 0 });
        numTendered.Location = new Point(16, 202);
        numTendered.Name = "numTendered";
        numTendered.Size = new Size(334, 23);
        numTendered.TabIndex = 13;
        numTendered.ValueChanged += Amounts_Changed;
        numTendered.KeyUp += Amount_KeyUp;
        // 
        // lblChange
        // 
        lblChange.AutoSize = true;
        lblChange.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        lblChange.Location = new Point(370, 182);
        lblChange.Name = "lblChange";
        lblChange.TabIndex = 14;
        lblChange.Text = "Computed change";
        // 
        // txtChange
        // 
        txtChange.ReadOnly = true;
        txtChange.TabStop = false;
        txtChange.BackColor = Color.FromArgb(244, 246, 246);
        txtChange.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        txtChange.Location = new Point(370, 202);
        txtChange.Name = "txtChange";
        txtChange.Size = new Size(334, 23);
        txtChange.TabIndex = 15;
        // 
        // lblMethod
        // 
        lblMethod.AutoSize = true;
        lblMethod.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        lblMethod.Location = new Point(16, 238);
        lblMethod.Name = "lblMethod";
        lblMethod.TabIndex = 16;
        lblMethod.Text = "Payment type *";
        // 
        // cboMethod
        // 
        cboMethod.DropDownStyle = ComboBoxStyle.DropDownList;
        cboMethod.Location = new Point(16, 258);
        cboMethod.Name = "cboMethod";
        cboMethod.Size = new Size(334, 23);
        cboMethod.TabIndex = 17;
        // 
        // lblPaymentDate
        // 
        lblPaymentDate.AutoSize = true;
        lblPaymentDate.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        lblPaymentDate.Location = new Point(370, 238);
        lblPaymentDate.Name = "lblPaymentDate";
        lblPaymentDate.TabIndex = 18;
        lblPaymentDate.Text = "Received at *";
        // 
        // dtpPaymentDate
        // 
        dtpPaymentDate.Format = DateTimePickerFormat.Short;
        dtpPaymentDate.Location = new Point(370, 258);
        dtpPaymentDate.Name = "dtpPaymentDate";
        dtpPaymentDate.Size = new Size(334, 23);
        dtpPaymentDate.TabIndex = 19;
        // 
        // lblAutoFill
        // 
        lblAutoFill.ForeColor = Color.FromArgb(98, 112, 120);
        lblAutoFill.Location = new Point(16, 292);
        lblAutoFill.Name = "lblAutoFill";
        lblAutoFill.Size = new Size(688, 20);
        lblAutoFill.TabIndex = 20;
        lblAutoFill.Text = "";
        // 
        // lblValidation
        // 
        lblValidation.Location = new Point(16, 314);
        lblValidation.Name = "lblValidation";
        lblValidation.Size = new Size(688, 36);
        lblValidation.TabIndex = 21;
        lblValidation.Text = "";
        // 
        // lblRecordedBy
        // 
        lblRecordedBy.ForeColor = Color.FromArgb(98, 112, 120);
        lblRecordedBy.Location = new Point(16, 354);
        lblRecordedBy.Name = "lblRecordedBy";
        lblRecordedBy.Size = new Size(688, 20);
        lblRecordedBy.TabIndex = 22;
        lblRecordedBy.Text = "";
        // 
        // btnCancel
        // 
        btnCancel.DialogResult = DialogResult.Cancel;
        btnCancel.Location = new Point(500, 394);
        btnCancel.Name = "btnCancel";
        btnCancel.Size = new Size(96, 32);
        btnCancel.TabIndex = 23;
        btnCancel.Text = "Cancel";
        // 
        // btnSave
        // 
        btnSave.Location = new Point(602, 394);
        btnSave.Name = "btnSave";
        btnSave.Size = new Size(102, 32);
        btnSave.TabIndex = 24;
        btnSave.Text = "Save payment";
        btnSave.Click += btnSave_Click;
        // 
        // RecordPaymentForm
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(720, 440);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Record payment";
        BackColor = Color.White;
        AcceptButton = btnSave;
        CancelButton = btnCancel;
        Controls.Add(lblAthlete);
        Controls.Add(cboAthlete);
        Controls.Add(lblCharge);
        Controls.Add(cboCharge);
        Controls.Add(lblChargeType);
        Controls.Add(cboChargeType);
        Controls.Add(lblPrice);
        Controls.Add(numPrice);
        Controls.Add(lblDiscount);
        Controls.Add(cboDiscount);
        Controls.Add(lblAmountDue);
        Controls.Add(txtAmountDue);
        Controls.Add(lblTendered);
        Controls.Add(numTendered);
        Controls.Add(lblChange);
        Controls.Add(txtChange);
        Controls.Add(lblMethod);
        Controls.Add(cboMethod);
        Controls.Add(lblPaymentDate);
        Controls.Add(dtpPaymentDate);
        Controls.Add(lblAutoFill);
        Controls.Add(lblValidation);
        Controls.Add(lblRecordedBy);
        Controls.Add(btnCancel);
        Controls.Add(btnSave);
        Name = "RecordPaymentForm";
        ((System.ComponentModel.ISupportInitialize)numPrice).EndInit();
        ((System.ComponentModel.ISupportInitialize)numTendered).EndInit();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Label lblAthlete;
    private ComboBox cboAthlete;
    private Label lblCharge;
    private ComboBox cboCharge;
    private Label lblChargeType;
    private ComboBox cboChargeType;
    private Label lblPrice;
    private NumericUpDown numPrice;
    private Label lblDiscount;
    private ComboBox cboDiscount;
    private Label lblAmountDue;
    private TextBox txtAmountDue;
    private Label lblTendered;
    private NumericUpDown numTendered;
    private Label lblChange;
    private TextBox txtChange;
    private Label lblMethod;
    private ComboBox cboMethod;
    private Label lblPaymentDate;
    private DateTimePicker dtpPaymentDate;
    private Label lblAutoFill;
    private Label lblValidation;
    private Label lblRecordedBy;
    private Button btnCancel;
    private Button btnSave;
}
