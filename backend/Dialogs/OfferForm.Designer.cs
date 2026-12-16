namespace NTA_CRMS.Dialogs;

partial class OfferForm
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
        lblKind = new Label();
        cboKind = new ComboBox();
        lblWho = new Label();
        cboWho = new ComboBox();
        lblType = new Label();
        cboType = new ComboBox();
        lblAmount = new Label();
        numAmount = new NumericUpDown();
        lblFrom = new Label();
        dtpFrom = new DateTimePicker();
        lblTo = new Label();
        dtpTo = new DateTimePicker();
        chkMembershipOnly = new CheckBox();
        chkOncePerPerson = new CheckBox();
        lblInShort = new Label();
        lblSummary = new Label();
        lblHint = new Label();
        chkActive = new CheckBox();
        lblError = new Label();
        btnCancel = new Button();
        btnSave = new Button();
        ((System.ComponentModel.ISupportInitialize)numAmount).BeginInit();
        SuspendLayout();
        // 
        // lblName
        // 
        lblName.AutoSize = true;
        lblName.Location = new Point(20, 16);
        lblName.Name = "lblName";
        lblName.TabIndex = 0;
        lblName.Text = "Offer name *";
        // 
        // txtName
        // 
        txtName.MaxLength = 100;
        txtName.Location = new Point(20, 36);
        txtName.Name = "txtName";
        txtName.Size = new Size(520, 23);
        txtName.TabIndex = 1;
        txtName.TextChanged += Changed;
        // 
        // lblKind
        // 
        lblKind.AutoSize = true;
        lblKind.Location = new Point(20, 72);
        lblKind.Name = "lblKind";
        lblKind.TabIndex = 2;
        lblKind.Text = "Kind of deal";
        // 
        // cboKind
        // 
        cboKind.DropDownStyle = ComboBoxStyle.DropDownList;
        cboKind.Location = new Point(20, 92);
        cboKind.Name = "cboKind";
        cboKind.Size = new Size(250, 23);
        cboKind.TabIndex = 3;
        cboKind.SelectedIndexChanged += Changed;
        // 
        // lblWho
        // 
        lblWho.AutoSize = true;
        lblWho.Location = new Point(290, 72);
        lblWho.Name = "lblWho";
        lblWho.TabIndex = 4;
        lblWho.Text = "Who can use it *";
        // 
        // cboWho
        // 
        cboWho.DropDownStyle = ComboBoxStyle.DropDownList;
        cboWho.Location = new Point(290, 92);
        cboWho.Name = "cboWho";
        cboWho.Size = new Size(250, 23);
        cboWho.TabIndex = 5;
        cboWho.SelectedIndexChanged += Changed;
        // 
        // lblType
        // 
        lblType.AutoSize = true;
        lblType.Location = new Point(20, 128);
        lblType.Name = "lblType";
        lblType.TabIndex = 6;
        lblType.Text = "Discount type *";
        // 
        // cboType
        // 
        cboType.DropDownStyle = ComboBoxStyle.DropDownList;
        cboType.Location = new Point(20, 148);
        cboType.Name = "cboType";
        cboType.Size = new Size(250, 23);
        cboType.TabIndex = 7;
        cboType.SelectedIndexChanged += cboType_SelectedIndexChanged;
        // 
        // lblAmount
        // 
        lblAmount.AutoSize = true;
        lblAmount.Location = new Point(290, 128);
        lblAmount.Name = "lblAmount";
        lblAmount.TabIndex = 8;
        lblAmount.Text = "Percent off *";
        // 
        // numAmount
        // 
        numAmount.Minimum = new decimal(new int[] { 0, 0, 0, 0 });
        numAmount.Maximum = new decimal(new int[] { 1000000, 0, 0, 0 });
        numAmount.Value = new decimal(new int[] { 0, 0, 0, 0 });
        numAmount.Location = new Point(290, 148);
        numAmount.Name = "numAmount";
        numAmount.Size = new Size(120, 23);
        numAmount.TabIndex = 9;
        numAmount.ValueChanged += Changed;
        // 
        // lblFrom
        // 
        lblFrom.AutoSize = true;
        lblFrom.Location = new Point(20, 184);
        lblFrom.Name = "lblFrom";
        lblFrom.TabIndex = 10;
        lblFrom.Text = "Valid from";
        // 
        // dtpFrom
        // 
        dtpFrom.Format = DateTimePickerFormat.Short;
        dtpFrom.ShowCheckBox = true;
        dtpFrom.Checked = false;
        dtpFrom.Location = new Point(20, 204);
        dtpFrom.Name = "dtpFrom";
        dtpFrom.Size = new Size(150, 23);
        dtpFrom.TabIndex = 11;
        dtpFrom.ValueChanged += Changed;
        // 
        // lblTo
        // 
        lblTo.AutoSize = true;
        lblTo.Location = new Point(290, 184);
        lblTo.Name = "lblTo";
        lblTo.TabIndex = 12;
        lblTo.Text = "Valid until";
        // 
        // dtpTo
        // 
        dtpTo.Format = DateTimePickerFormat.Short;
        dtpTo.ShowCheckBox = true;
        dtpTo.Checked = false;
        dtpTo.Location = new Point(290, 204);
        dtpTo.Name = "dtpTo";
        dtpTo.Size = new Size(150, 23);
        dtpTo.TabIndex = 13;
        dtpTo.ValueChanged += Changed;
        // 
        // chkMembershipOnly
        // 
        chkMembershipOnly.AutoSize = true;
        chkMembershipOnly.Location = new Point(20, 244);
        chkMembershipOnly.Name = "chkMembershipOnly";
        chkMembershipOnly.TabIndex = 14;
        chkMembershipOnly.Text = "Memberships only (enrolment and renewals; not fees or walk-ins)";
        chkMembershipOnly.CheckedChanged += Changed;
        // 
        // chkOncePerPerson
        // 
        chkOncePerPerson.AutoSize = true;
        chkOncePerPerson.Location = new Point(20, 270);
        chkOncePerPerson.Name = "chkOncePerPerson";
        chkOncePerPerson.TabIndex = 15;
        chkOncePerPerson.Text = "Once per person (each athlete can use it one time)";
        chkOncePerPerson.CheckedChanged += Changed;
        // 
        // lblInShort
        // 
        lblInShort.AutoSize = true;
        lblInShort.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        lblInShort.Location = new Point(20, 304);
        lblInShort.Name = "lblInShort";
        lblInShort.TabIndex = 16;
        lblInShort.Text = "In short";
        // 
        // lblSummary
        // 
        lblSummary.Location = new Point(20, 324);
        lblSummary.Name = "lblSummary";
        lblSummary.Size = new Size(520, 44);
        lblSummary.TabIndex = 17;
        lblSummary.Text = "";
        // 
        // lblHint
        // 
        lblHint.ForeColor = Color.FromArgb(98, 112, 120);
        lblHint.Location = new Point(20, 374);
        lblHint.Name = "lblHint";
        lblHint.Size = new Size(520, 76);
        lblHint.TabIndex = 18;
        lblHint.Text = "";
        // 
        // chkActive
        // 
        chkActive.AutoSize = true;
        chkActive.Location = new Point(20, 456);
        chkActive.Name = "chkActive";
        chkActive.TabIndex = 19;
        chkActive.Text = "Switched on (change it from the list)";
        // 
        // lblError
        // 
        lblError.Location = new Point(20, 484);
        lblError.Name = "lblError";
        lblError.Size = new Size(300, 52);
        lblError.TabIndex = 20;
        lblError.Text = "";
        // 
        // btnCancel
        // 
        btnCancel.DialogResult = DialogResult.Cancel;
        btnCancel.Location = new Point(330, 540);
        btnCancel.Name = "btnCancel";
        btnCancel.Size = new Size(90, 32);
        btnCancel.TabIndex = 21;
        btnCancel.Text = "Cancel";
        // 
        // btnSave
        // 
        btnSave.Location = new Point(426, 540);
        btnSave.Name = "btnSave";
        btnSave.Size = new Size(114, 32);
        btnSave.TabIndex = 22;
        btnSave.Text = "Save offer";
        btnSave.Click += btnSave_Click;
        // 
        // OfferForm
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(560, 588);
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Offer";
        BackColor = Color.White;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        CancelButton = btnCancel;
        Controls.Add(lblName);
        Controls.Add(txtName);
        Controls.Add(lblKind);
        Controls.Add(cboKind);
        Controls.Add(lblWho);
        Controls.Add(cboWho);
        Controls.Add(lblType);
        Controls.Add(cboType);
        Controls.Add(lblAmount);
        Controls.Add(numAmount);
        Controls.Add(lblFrom);
        Controls.Add(dtpFrom);
        Controls.Add(lblTo);
        Controls.Add(dtpTo);
        Controls.Add(chkMembershipOnly);
        Controls.Add(chkOncePerPerson);
        Controls.Add(lblInShort);
        Controls.Add(lblSummary);
        Controls.Add(lblHint);
        Controls.Add(chkActive);
        Controls.Add(lblError);
        Controls.Add(btnCancel);
        Controls.Add(btnSave);
        Name = "OfferForm";
        ((System.ComponentModel.ISupportInitialize)numAmount).EndInit();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Label lblName;
    private TextBox txtName;
    private Label lblKind;
    private ComboBox cboKind;
    private Label lblWho;
    private ComboBox cboWho;
    private Label lblType;
    private ComboBox cboType;
    private Label lblAmount;
    private NumericUpDown numAmount;
    private Label lblFrom;
    private DateTimePicker dtpFrom;
    private Label lblTo;
    private DateTimePicker dtpTo;
    private CheckBox chkMembershipOnly;
    private CheckBox chkOncePerPerson;
    private Label lblInShort;
    private Label lblSummary;
    private Label lblHint;
    private CheckBox chkActive;
    private Label lblError;
    private Button btnCancel;
    private Button btnSave;
}
