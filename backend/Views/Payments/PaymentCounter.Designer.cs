namespace NTA_CRMS.Views.Payments;

partial class PaymentCounter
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

    #region Component Designer generated code

    private void InitializeComponent()
    {
        pnlHead = new Panel();
        lblHeading = new Label();
        btnNew = new Button();
        pnlFoot = new Panel();
        lblRecordedBy = new Label();
        flpActions = new FlowLayoutPanel();
        btnSave = new Button();
        btnCancel = new Button();
        pnlBody = new Panel();
        lblAutoFill = new Label();
        tblFields = new TableLayoutPanel();
        lblAthlete = new Label();
        lblCharge = new Label();
        cboAthlete = new ComboBox();
        cboCharge = new ComboBox();
        lblChargeType = new Label();
        lblPrice = new Label();
        cboChargeType = new ComboBox();
        numPrice = new NumericUpDown();
        lblDiscount = new Label();
        lblMethod = new Label();
        cboDiscount = new ComboBox();
        cboMethod = new ComboBox();
        lblTendered = new Label();
        lblPaymentDate = new Label();
        numTendered = new NumericUpDown();
        dtpPaymentDate = new DateTimePicker();
        pnlDue = new Panel();
        lblDueCaption = new Label();
        lblDueValue = new Label();
        pnlChange = new Panel();
        lblChangeCaption = new Label();
        lblChangeValue = new Label();
        lblValidation = new Label();
        pnlHead.SuspendLayout();
        pnlFoot.SuspendLayout();
        flpActions.SuspendLayout();
        pnlBody.SuspendLayout();
        tblFields.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)numPrice).BeginInit();
        ((System.ComponentModel.ISupportInitialize)numTendered).BeginInit();
        pnlDue.SuspendLayout();
        pnlChange.SuspendLayout();
        SuspendLayout();
        //
        // pnlHead
        //
        pnlHead.Controls.Add(lblHeading);
        pnlHead.Controls.Add(btnNew);
        pnlHead.Dock = DockStyle.Top;
        pnlHead.Location = new Point(0, 0);
        pnlHead.Name = "pnlHead";
        pnlHead.Size = new Size(400, 44);
        pnlHead.TabIndex = 0;
        //
        // lblHeading
        //
        lblHeading.AutoSize = true;
        lblHeading.Font = new Font("Segoe UI", 13F, FontStyle.Bold);
        lblHeading.Location = new Point(0, 7);
        lblHeading.Name = "lblHeading";
        lblHeading.Size = new Size(78, 23);
        lblHeading.TabIndex = 0;
        lblHeading.Text = "Counter";
        //
        // btnNew
        //
        btnNew.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnNew.Location = new Point(270, 2);
        btnNew.Name = "btnNew";
        btnNew.Size = new Size(130, 34);
        btnNew.TabIndex = 1;
        btnNew.Text = "New payment";
        btnNew.Click += btnNew_Click;
        //
        // pnlFoot
        //
        pnlFoot.Controls.Add(lblRecordedBy);
        pnlFoot.Controls.Add(flpActions);
        pnlFoot.Dock = DockStyle.Bottom;
        pnlFoot.Location = new Point(0, 460);
        pnlFoot.Name = "pnlFoot";
        pnlFoot.Size = new Size(400, 50);
        pnlFoot.TabIndex = 2;
        //
        // lblRecordedBy
        //
        lblRecordedBy.Dock = DockStyle.Fill;
        lblRecordedBy.ForeColor = Color.FromArgb(98, 112, 120);
        lblRecordedBy.Location = new Point(0, 0);
        lblRecordedBy.Name = "lblRecordedBy";
        lblRecordedBy.Padding = new Padding(0, 10, 0, 0);
        lblRecordedBy.Size = new Size(240, 50);
        lblRecordedBy.TabIndex = 0;
        lblRecordedBy.TextAlign = ContentAlignment.MiddleLeft;
        lblRecordedBy.UseMnemonic = false;
        //
        // flpActions
        //
        flpActions.AutoSize = true;
        flpActions.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        flpActions.Controls.Add(btnSave);
        flpActions.Controls.Add(btnCancel);
        flpActions.Dock = DockStyle.Right;
        flpActions.FlowDirection = FlowDirection.RightToLeft;
        flpActions.Location = new Point(240, 0);
        flpActions.Name = "flpActions";
        flpActions.Size = new Size(160, 50);
        flpActions.TabIndex = 1;
        flpActions.WrapContents = false;
        //
        // btnSave
        //
        btnSave.Location = new Point(0, 10);
        btnSave.Margin = new Padding(0, 10, 0, 0);
        btnSave.Name = "btnSave";
        btnSave.Size = new Size(160, 38);
        btnSave.TabIndex = 0;
        btnSave.Text = "Save payment";
        btnSave.Click += btnSave_Click;
        //
        // btnCancel
        //
        btnCancel.DialogResult = DialogResult.Cancel;
        btnCancel.Location = new Point(0, 10);
        btnCancel.Margin = new Padding(0, 10, 10, 0);
        btnCancel.Name = "btnCancel";
        btnCancel.Size = new Size(100, 38);
        btnCancel.TabIndex = 1;
        btnCancel.Text = "Cancel";
        btnCancel.Visible = false;
        //
        // pnlBody
        //
        pnlBody.AutoScroll = true;
        pnlBody.Controls.Add(lblAutoFill);
        pnlBody.Controls.Add(tblFields);
        pnlBody.Controls.Add(pnlDue);
        pnlBody.Controls.Add(pnlChange);
        pnlBody.Controls.Add(lblValidation);
        pnlBody.Dock = DockStyle.Fill;
        pnlBody.Location = new Point(0, 44);
        pnlBody.Name = "pnlBody";
        pnlBody.Size = new Size(400, 416);
        pnlBody.TabIndex = 1;
        //
        // lblAutoFill
        //
        lblAutoFill.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        lblAutoFill.Location = new Point(0, 0);
        lblAutoFill.Name = "lblAutoFill";
        lblAutoFill.Padding = new Padding(12, 0, 10, 0);
        lblAutoFill.Size = new Size(400, 38);
        lblAutoFill.TabIndex = 0;
        lblAutoFill.TextAlign = ContentAlignment.MiddleLeft;
        lblAutoFill.UseMnemonic = false;
        //
        // tblFields
        //
        tblFields.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        tblFields.ColumnCount = 2;
        tblFields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        tblFields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        tblFields.Controls.Add(lblAthlete, 0, 0);
        tblFields.Controls.Add(lblCharge, 1, 0);
        tblFields.Controls.Add(cboAthlete, 0, 1);
        tblFields.Controls.Add(cboCharge, 1, 1);
        tblFields.Controls.Add(lblChargeType, 0, 2);
        tblFields.Controls.Add(lblPrice, 1, 2);
        tblFields.Controls.Add(cboChargeType, 0, 3);
        tblFields.Controls.Add(numPrice, 1, 3);
        tblFields.Controls.Add(lblDiscount, 0, 4);
        tblFields.Controls.Add(lblMethod, 1, 4);
        tblFields.Controls.Add(cboDiscount, 0, 5);
        tblFields.Controls.Add(cboMethod, 1, 5);
        tblFields.Controls.Add(lblTendered, 0, 6);
        tblFields.Controls.Add(lblPaymentDate, 1, 6);
        tblFields.Controls.Add(numTendered, 0, 7);
        tblFields.Controls.Add(dtpPaymentDate, 1, 7);
        tblFields.Location = new Point(0, 46);
        tblFields.Name = "tblFields";
        tblFields.RowCount = 8;
        tblFields.RowStyles.Add(new RowStyle(SizeType.Absolute, 17F));
        tblFields.RowStyles.Add(new RowStyle(SizeType.Absolute, 33F));
        tblFields.RowStyles.Add(new RowStyle(SizeType.Absolute, 17F));
        tblFields.RowStyles.Add(new RowStyle(SizeType.Absolute, 33F));
        tblFields.RowStyles.Add(new RowStyle(SizeType.Absolute, 17F));
        tblFields.RowStyles.Add(new RowStyle(SizeType.Absolute, 33F));
        tblFields.RowStyles.Add(new RowStyle(SizeType.Absolute, 17F));
        tblFields.RowStyles.Add(new RowStyle(SizeType.Absolute, 33F));
        tblFields.Size = new Size(400, 200);
        tblFields.TabIndex = 1;
        //
        // lblAthlete
        //
        lblAthlete.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        lblAthlete.AutoSize = true;
        lblAthlete.Font = new Font("Segoe UI", 8.25F, FontStyle.Bold);
        lblAthlete.ForeColor = Color.FromArgb(13, 79, 70);
        lblAthlete.Margin = new Padding(0, 0, 0, 1);
        lblAthlete.Name = "lblAthlete";
        lblAthlete.TabIndex = 0;
        lblAthlete.Text = "Athlete payee";
        //
        // lblCharge
        //
        lblCharge.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        lblCharge.AutoSize = true;
        lblCharge.Font = new Font("Segoe UI", 8.25F, FontStyle.Bold);
        lblCharge.ForeColor = Color.FromArgb(13, 79, 70);
        lblCharge.Margin = new Padding(7, 0, 0, 1);
        lblCharge.Name = "lblCharge";
        lblCharge.TabIndex = 2;
        lblCharge.Text = "Pay for";
        //
        // cboAthlete
        //
        cboAthlete.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        cboAthlete.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        cboAthlete.Margin = new Padding(3, 3, 10, 3);
        cboAthlete.Name = "cboAthlete";
        cboAthlete.Size = new Size(187, 23);
        cboAthlete.TabIndex = 1;
        cboAthlete.SelectedIndexChanged += cboAthlete_SelectedIndexChanged;
        cboAthlete.Leave += cboAthlete_SelectedIndexChanged;
        //
        // cboCharge
        //
        cboCharge.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        cboCharge.DropDownStyle = ComboBoxStyle.DropDownList;
        cboCharge.Margin = new Padding(10, 3, 3, 3);
        cboCharge.Name = "cboCharge";
        cboCharge.Size = new Size(187, 23);
        cboCharge.TabIndex = 3;
        cboCharge.SelectedIndexChanged += cboCharge_SelectedIndexChanged;
        //
        // lblChargeType
        //
        lblChargeType.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        lblChargeType.AutoSize = true;
        lblChargeType.Font = new Font("Segoe UI", 8.25F, FontStyle.Bold);
        lblChargeType.ForeColor = Color.FromArgb(13, 79, 70);
        lblChargeType.Margin = new Padding(0, 0, 0, 1);
        lblChargeType.Name = "lblChargeType";
        lblChargeType.TabIndex = 4;
        lblChargeType.Text = "Charge type";
        //
        // lblPrice
        //
        lblPrice.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        lblPrice.AutoSize = true;
        lblPrice.Font = new Font("Segoe UI", 8.25F, FontStyle.Bold);
        lblPrice.ForeColor = Color.FromArgb(13, 79, 70);
        lblPrice.Margin = new Padding(7, 0, 0, 1);
        lblPrice.Name = "lblPrice";
        lblPrice.TabIndex = 6;
        lblPrice.Text = "Price";
        //
        // cboChargeType
        //
        cboChargeType.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        cboChargeType.DropDownStyle = ComboBoxStyle.DropDownList;
        cboChargeType.Margin = new Padding(3, 3, 10, 3);
        cboChargeType.Name = "cboChargeType";
        cboChargeType.Size = new Size(187, 23);
        cboChargeType.TabIndex = 5;
        cboChargeType.SelectedIndexChanged += cboChargeType_SelectedIndexChanged;
        //
        // numPrice
        //
        numPrice.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        numPrice.DecimalPlaces = 2;
        numPrice.Margin = new Padding(10, 3, 3, 3);
        numPrice.Maximum = new decimal(new int[] { 1000000, 0, 0, 0 });
        numPrice.Name = "numPrice";
        numPrice.Size = new Size(187, 23);
        numPrice.TabIndex = 7;
        numPrice.ThousandsSeparator = true;
        numPrice.ValueChanged += Amounts_Changed;
        numPrice.KeyUp += Amount_KeyUp;
        //
        // lblDiscount
        //
        lblDiscount.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        lblDiscount.AutoSize = true;
        lblDiscount.Font = new Font("Segoe UI", 8.25F, FontStyle.Bold);
        lblDiscount.ForeColor = Color.FromArgb(13, 79, 70);
        lblDiscount.Margin = new Padding(0, 0, 0, 1);
        lblDiscount.Name = "lblDiscount";
        lblDiscount.TabIndex = 8;
        lblDiscount.Text = "Discount";
        //
        // lblMethod
        //
        lblMethod.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        lblMethod.AutoSize = true;
        lblMethod.Font = new Font("Segoe UI", 8.25F, FontStyle.Bold);
        lblMethod.ForeColor = Color.FromArgb(13, 79, 70);
        lblMethod.Margin = new Padding(7, 0, 0, 1);
        lblMethod.Name = "lblMethod";
        lblMethod.TabIndex = 10;
        lblMethod.Text = "Payment type";
        //
        // cboDiscount
        //
        cboDiscount.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        cboDiscount.DropDownStyle = ComboBoxStyle.DropDownList;
        cboDiscount.Margin = new Padding(3, 3, 10, 3);
        cboDiscount.Name = "cboDiscount";
        cboDiscount.Size = new Size(187, 23);
        cboDiscount.TabIndex = 9;
        cboDiscount.SelectedIndexChanged += Amounts_Changed;
        //
        // cboMethod
        //
        cboMethod.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        cboMethod.DropDownStyle = ComboBoxStyle.DropDownList;
        cboMethod.Margin = new Padding(10, 3, 3, 3);
        cboMethod.Name = "cboMethod";
        cboMethod.Size = new Size(187, 23);
        cboMethod.TabIndex = 11;
        //
        // lblTendered
        //
        lblTendered.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        lblTendered.AutoSize = true;
        lblTendered.Font = new Font("Segoe UI", 8.25F, FontStyle.Bold);
        lblTendered.ForeColor = Color.FromArgb(13, 79, 70);
        lblTendered.Margin = new Padding(0, 0, 0, 1);
        lblTendered.Name = "lblTendered";
        lblTendered.TabIndex = 12;
        lblTendered.Text = "Amount tendered";
        //
        // lblPaymentDate
        //
        lblPaymentDate.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        lblPaymentDate.AutoSize = true;
        lblPaymentDate.Font = new Font("Segoe UI", 8.25F, FontStyle.Bold);
        lblPaymentDate.ForeColor = Color.FromArgb(13, 79, 70);
        lblPaymentDate.Margin = new Padding(7, 0, 0, 1);
        lblPaymentDate.Name = "lblPaymentDate";
        lblPaymentDate.TabIndex = 14;
        lblPaymentDate.Text = "Received at";
        //
        // numTendered
        //
        numTendered.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        numTendered.DecimalPlaces = 2;
        numTendered.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        numTendered.Margin = new Padding(3, 3, 10, 3);
        numTendered.Maximum = new decimal(new int[] { 1000000, 0, 0, 0 });
        numTendered.Name = "numTendered";
        numTendered.Size = new Size(187, 23);
        numTendered.TabIndex = 13;
        numTendered.ThousandsSeparator = true;
        numTendered.ValueChanged += Amounts_Changed;
        numTendered.KeyUp += Amount_KeyUp;
        numTendered.KeyDown += numTendered_KeyDown;
        //
        // dtpPaymentDate
        //
        dtpPaymentDate.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        dtpPaymentDate.CustomFormat = "MMM d, yyyy";
        dtpPaymentDate.Format = DateTimePickerFormat.Custom;
        dtpPaymentDate.Margin = new Padding(10, 3, 3, 3);
        dtpPaymentDate.Name = "dtpPaymentDate";
        dtpPaymentDate.Size = new Size(187, 23);
        dtpPaymentDate.TabIndex = 15;
        //
        // pnlDue
        //
        pnlDue.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        pnlDue.Controls.Add(lblDueCaption);
        pnlDue.Controls.Add(lblDueValue);
        pnlDue.Location = new Point(0, 254);
        pnlDue.Name = "pnlDue";
        pnlDue.Size = new Size(400, 50);
        pnlDue.TabIndex = 2;
        //
        // lblDueCaption
        //
        lblDueCaption.AutoSize = true;
        lblDueCaption.Font = new Font("Segoe UI", 7.5F, FontStyle.Bold);
        lblDueCaption.Location = new Point(16, 19);
        lblDueCaption.Name = "lblDueCaption";
        lblDueCaption.Size = new Size(69, 12);
        lblDueCaption.TabIndex = 0;
        lblDueCaption.Text = "Amount due";
        //
        // lblDueValue
        //
        lblDueValue.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        lblDueValue.Font = new Font("Segoe UI", 19F, FontStyle.Bold);
        lblDueValue.Location = new Point(150, 5);
        lblDueValue.Name = "lblDueValue";
        lblDueValue.Size = new Size(234, 40);
        lblDueValue.TabIndex = 1;
        lblDueValue.Text = "₱0.00";
        lblDueValue.TextAlign = ContentAlignment.MiddleRight;
        //
        // pnlChange
        //
        pnlChange.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        pnlChange.BorderStyle = BorderStyle.FixedSingle;
        pnlChange.Controls.Add(lblChangeCaption);
        pnlChange.Controls.Add(lblChangeValue);
        pnlChange.Location = new Point(0, 312);
        pnlChange.Name = "pnlChange";
        pnlChange.Size = new Size(400, 50);
        pnlChange.TabIndex = 3;
        //
        // lblChangeCaption
        //
        lblChangeCaption.AutoSize = true;
        lblChangeCaption.Font = new Font("Segoe UI", 7.5F, FontStyle.Bold);
        lblChangeCaption.Location = new Point(16, 19);
        lblChangeCaption.Name = "lblChangeCaption";
        lblChangeCaption.Size = new Size(45, 12);
        lblChangeCaption.TabIndex = 0;
        lblChangeCaption.Text = "Change";
        //
        // lblChangeValue
        //
        lblChangeValue.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        lblChangeValue.Font = new Font("Segoe UI", 19F, FontStyle.Bold);
        lblChangeValue.Location = new Point(150, 5);
        lblChangeValue.Name = "lblChangeValue";
        lblChangeValue.Size = new Size(234, 40);
        lblChangeValue.TabIndex = 1;
        lblChangeValue.Text = "₱0.00";
        lblChangeValue.TextAlign = ContentAlignment.MiddleRight;
        //
        // lblValidation
        //
        lblValidation.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        lblValidation.ForeColor = Color.FromArgb(181, 59, 67);
        lblValidation.Location = new Point(0, 366);
        lblValidation.Name = "lblValidation";
        lblValidation.Size = new Size(400, 28);
        lblValidation.TabIndex = 4;
        lblValidation.UseMnemonic = false;
        //
        // PaymentCounter
        //
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        Controls.Add(pnlBody);
        Controls.Add(pnlFoot);
        Controls.Add(pnlHead);
        Name = "PaymentCounter";
        Size = new Size(400, 510);
        pnlHead.ResumeLayout(false);
        pnlHead.PerformLayout();
        pnlFoot.ResumeLayout(false);
        pnlFoot.PerformLayout();
        flpActions.ResumeLayout(false);
        pnlBody.ResumeLayout(false);
        tblFields.ResumeLayout(false);
        tblFields.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)numPrice).EndInit();
        ((System.ComponentModel.ISupportInitialize)numTendered).EndInit();
        pnlDue.ResumeLayout(false);
        pnlDue.PerformLayout();
        pnlChange.ResumeLayout(false);
        pnlChange.PerformLayout();
        ResumeLayout(false);
    }

    #endregion

    private Panel pnlHead;
    private Label lblHeading;
    private Button btnNew;
    private Panel pnlFoot;
    private Label lblRecordedBy;
    private FlowLayoutPanel flpActions;
    private Button btnSave;
    private Button btnCancel;
    private Panel pnlBody;
    private Label lblAutoFill;
    private TableLayoutPanel tblFields;
    private Label lblAthlete;
    private Label lblCharge;
    private ComboBox cboAthlete;
    private ComboBox cboCharge;
    private Label lblChargeType;
    private Label lblPrice;
    private ComboBox cboChargeType;
    private NumericUpDown numPrice;
    private Label lblDiscount;
    private Label lblMethod;
    private ComboBox cboDiscount;
    private ComboBox cboMethod;
    private Label lblTendered;
    private Label lblPaymentDate;
    private NumericUpDown numTendered;
    private DateTimePicker dtpPaymentDate;
    private Panel pnlDue;
    private Label lblDueCaption;
    private Label lblDueValue;
    private Panel pnlChange;
    private Label lblChangeCaption;
    private Label lblChangeValue;
    private Label lblValidation;
}
