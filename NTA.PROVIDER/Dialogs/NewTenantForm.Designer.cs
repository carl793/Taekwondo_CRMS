namespace NTA.PROVIDER.Dialogs;

partial class NewTenantForm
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
        lblCode = new Label();
        txtCode = new TextBox();
        lblName = new Label();
        txtName = new TextBox();
        lblEmail = new Label();
        txtEmail = new TextBox();
        lblTier = new Label();
        cboTier = new ComboBox();
        lblPaidUntil = new Label();
        dtpPaidUntil = new DateTimePicker();
        lblBranch = new Label();
        txtBranch = new TextBox();
        lblAddress = new Label();
        txtAddress = new TextBox();
        lblCloud = new Label();
        cboCloud = new ComboBox();
        lblError = new Label();
        btnCancel = new Button();
        btnCreate = new Button();
        SuspendLayout();
        // 
        // lblCode
        // 
        lblCode.AutoSize = true;
        lblCode.Location = new Point(20, 16);
        lblCode.Name = "lblCode";
        lblCode.TabIndex = 0;
        lblCode.Text = "Code (e.g. TENANT-A)";
        // 
        // txtCode
        // 
        txtCode.CharacterCasing = CharacterCasing.Upper;
        txtCode.Location = new Point(20, 36);
        txtCode.Name = "txtCode";
        txtCode.Size = new Size(200, 23);
        txtCode.TabIndex = 1;
        // 
        // lblName
        // 
        lblName.AutoSize = true;
        lblName.Location = new Point(20, 68);
        lblName.Name = "lblName";
        lblName.TabIndex = 2;
        lblName.Text = "Club name";
        // 
        // txtName
        // 
        txtName.Location = new Point(20, 88);
        txtName.Name = "txtName";
        txtName.Size = new Size(440, 23);
        txtName.TabIndex = 3;
        // 
        // lblEmail
        // 
        lblEmail.AutoSize = true;
        lblEmail.Location = new Point(20, 120);
        lblEmail.Name = "lblEmail";
        lblEmail.TabIndex = 4;
        lblEmail.Text = "Contact email";
        // 
        // txtEmail
        // 
        txtEmail.Location = new Point(20, 140);
        txtEmail.Name = "txtEmail";
        txtEmail.Size = new Size(440, 23);
        txtEmail.TabIndex = 5;
        // 
        // lblTier
        // 
        lblTier.AutoSize = true;
        lblTier.Location = new Point(20, 172);
        lblTier.Name = "lblTier";
        lblTier.TabIndex = 6;
        lblTier.Text = "Plan";
        // 
        // cboTier
        // 
        cboTier.DropDownStyle = ComboBoxStyle.DropDownList;
        cboTier.Location = new Point(20, 192);
        cboTier.Name = "cboTier";
        cboTier.Size = new Size(200, 23);
        cboTier.TabIndex = 7;
        cboTier.SelectedIndexChanged += cboTier_SelectedIndexChanged;
        // 
        // lblPaidUntil
        // 
        lblPaidUntil.AutoSize = true;
        lblPaidUntil.Location = new Point(240, 172);
        lblPaidUntil.Name = "lblPaidUntil";
        lblPaidUntil.TabIndex = 8;
        lblPaidUntil.Text = "Paid until";
        // 
        // dtpPaidUntil
        // 
        dtpPaidUntil.Format = DateTimePickerFormat.Short;
        dtpPaidUntil.Location = new Point(240, 192);
        dtpPaidUntil.Name = "dtpPaidUntil";
        dtpPaidUntil.Size = new Size(220, 23);
        dtpPaidUntil.TabIndex = 9;
        // 
        // lblBranch
        // 
        lblBranch.AutoSize = true;
        lblBranch.Location = new Point(20, 224);
        lblBranch.Name = "lblBranch";
        lblBranch.TabIndex = 10;
        lblBranch.Text = "Main branch name";
        // 
        // txtBranch
        // 
        txtBranch.Location = new Point(20, 244);
        txtBranch.Name = "txtBranch";
        txtBranch.Size = new Size(200, 23);
        txtBranch.TabIndex = 11;
        // 
        // lblAddress
        // 
        lblAddress.AutoSize = true;
        lblAddress.Location = new Point(240, 224);
        lblAddress.Name = "lblAddress";
        lblAddress.TabIndex = 12;
        lblAddress.Text = "Main branch address";
        // 
        // txtAddress
        // 
        txtAddress.Location = new Point(240, 244);
        txtAddress.Name = "txtAddress";
        txtAddress.Size = new Size(220, 23);
        txtAddress.TabIndex = 13;
        // 
        // lblCloud
        // 
        lblCloud.AutoSize = true;
        lblCloud.Location = new Point(20, 276);
        lblCloud.Name = "lblCloud";
        lblCloud.TabIndex = 14;
        lblCloud.Text = "Cloud database (connection-string name)";
        // 
        // cboCloud
        // 
        cboCloud.Location = new Point(20, 296);
        cboCloud.Name = "cboCloud";
        cboCloud.Size = new Size(440, 23);
        cboCloud.TabIndex = 15;
        // 
        // lblError
        // 
        lblError.ForeColor = Color.FromArgb(176, 42, 42);
        lblError.Location = new Point(20, 328);
        lblError.Name = "lblError";
        lblError.Size = new Size(440, 48);
        lblError.TabIndex = 16;
        lblError.Text = "";
        // 
        // btnCancel
        // 
        btnCancel.DialogResult = DialogResult.Cancel;
        btnCancel.Location = new Point(234, 384);
        btnCancel.Name = "btnCancel";
        btnCancel.Size = new Size(110, 32);
        btnCancel.TabIndex = 17;
        btnCancel.Text = "Cancel";
        // 
        // btnCreate
        // 
        btnCreate.Location = new Point(350, 384);
        btnCreate.Name = "btnCreate";
        btnCreate.Size = new Size(110, 32);
        btnCreate.TabIndex = 18;
        btnCreate.Text = "Create tenant";
        btnCreate.Click += btnCreate_Click;
        // 
        // NewTenantForm
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        AcceptButton = btnCreate;
        BackColor = Color.White;
        CancelButton = btnCancel;
        ClientSize = new Size(480, 430);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "New tenant";
        Controls.Add(lblCode);
        Controls.Add(txtCode);
        Controls.Add(lblName);
        Controls.Add(txtName);
        Controls.Add(lblEmail);
        Controls.Add(txtEmail);
        Controls.Add(lblTier);
        Controls.Add(cboTier);
        Controls.Add(lblPaidUntil);
        Controls.Add(dtpPaidUntil);
        Controls.Add(lblBranch);
        Controls.Add(txtBranch);
        Controls.Add(lblAddress);
        Controls.Add(txtAddress);
        Controls.Add(lblCloud);
        Controls.Add(cboCloud);
        Controls.Add(lblError);
        Controls.Add(btnCancel);
        Controls.Add(btnCreate);
        Name = "NewTenantForm";
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Label lblCode;
    private TextBox txtCode;
    private Label lblName;
    private TextBox txtName;
    private Label lblEmail;
    private TextBox txtEmail;
    private Label lblTier;
    private ComboBox cboTier;
    private Label lblPaidUntil;
    private DateTimePicker dtpPaidUntil;
    private Label lblBranch;
    private TextBox txtBranch;
    private Label lblAddress;
    private TextBox txtAddress;
    private Label lblCloud;
    private ComboBox cboCloud;
    private Label lblError;
    private Button btnCancel;
    private Button btnCreate;
}
