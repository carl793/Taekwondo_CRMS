namespace NTA_CRMS.Dialogs;

partial class StaffEditForm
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
        lblEmail = new Label();
        txtEmail = new TextBox();
        lblRole = new Label();
        cboRole = new ComboBox();
        lblBranch = new Label();
        cboBranch = new ComboBox();
        chkActive = new CheckBox();
        lblPassword = new Label();
        txtPassword = new TextBox();
        lblConfirm = new Label();
        txtConfirm = new TextBox();
        btnResetPassword = new Button();
        lblRoleHelp = new Label();
        lblError = new Label();
        btnSave = new Button();
        btnCancel = new Button();
        SuspendLayout();
        // 
        // lblName
        // 
        lblName.AutoSize = true;
        lblName.Location = new Point(20, 18);
        lblName.Name = "lblName";
        lblName.TabIndex = 0;
        lblName.Text = "Full name *";
        // 
        // txtName
        // 
        txtName.MaxLength = 150;
        txtName.Location = new Point(20, 38);
        txtName.Name = "txtName";
        txtName.Size = new Size(420, 23);
        txtName.TabIndex = 1;
        // 
        // lblEmail
        // 
        lblEmail.AutoSize = true;
        lblEmail.Location = new Point(20, 72);
        lblEmail.Name = "lblEmail";
        lblEmail.TabIndex = 2;
        lblEmail.Text = "Email (sign-in name) *";
        // 
        // txtEmail
        // 
        txtEmail.MaxLength = 200;
        txtEmail.Location = new Point(20, 92);
        txtEmail.Name = "txtEmail";
        txtEmail.Size = new Size(420, 23);
        txtEmail.TabIndex = 3;
        // 
        // lblRole
        // 
        lblRole.AutoSize = true;
        lblRole.Location = new Point(20, 126);
        lblRole.Name = "lblRole";
        lblRole.TabIndex = 4;
        lblRole.Text = "Role *";
        // 
        // cboRole
        // 
        cboRole.DropDownStyle = ComboBoxStyle.DropDownList;
        cboRole.Location = new Point(20, 146);
        cboRole.Name = "cboRole";
        cboRole.Size = new Size(200, 23);
        cboRole.TabIndex = 5;
        // 
        // lblBranch
        // 
        lblBranch.AutoSize = true;
        lblBranch.Location = new Point(240, 126);
        lblBranch.Name = "lblBranch";
        lblBranch.TabIndex = 6;
        lblBranch.Text = "Signs in at";
        // 
        // cboBranch
        // 
        cboBranch.DropDownStyle = ComboBoxStyle.DropDownList;
        cboBranch.Location = new Point(240, 146);
        cboBranch.Name = "cboBranch";
        cboBranch.Size = new Size(200, 23);
        cboBranch.TabIndex = 7;
        // 
        // chkActive
        // 
        chkActive.Location = new Point(20, 182);
        chkActive.Name = "chkActive";
        chkActive.Size = new Size(300, 24);
        chkActive.TabIndex = 8;
        chkActive.Text = "Account is active (can sign in)";
        // 
        // lblPassword
        // 
        lblPassword.AutoSize = true;
        lblPassword.Location = new Point(20, 216);
        lblPassword.Name = "lblPassword";
        lblPassword.TabIndex = 9;
        lblPassword.Text = "Password * (at least 8 characters)";
        // 
        // txtPassword
        // 
        txtPassword.UseSystemPasswordChar = true;
        txtPassword.Location = new Point(20, 236);
        txtPassword.Name = "txtPassword";
        txtPassword.Size = new Size(200, 23);
        txtPassword.TabIndex = 10;
        // 
        // lblConfirm
        // 
        lblConfirm.AutoSize = true;
        lblConfirm.Location = new Point(240, 216);
        lblConfirm.Name = "lblConfirm";
        lblConfirm.TabIndex = 11;
        lblConfirm.Text = "Confirm password *";
        // 
        // txtConfirm
        // 
        txtConfirm.UseSystemPasswordChar = true;
        txtConfirm.Location = new Point(240, 236);
        txtConfirm.Name = "txtConfirm";
        txtConfirm.Size = new Size(200, 23);
        txtConfirm.TabIndex = 12;
        // 
        // btnResetPassword
        // 
        btnResetPassword.Location = new Point(20, 232);
        btnResetPassword.Name = "btnResetPassword";
        btnResetPassword.Size = new Size(170, 30);
        btnResetPassword.TabIndex = 13;
        btnResetPassword.Text = "Reset password...";
        btnResetPassword.Click += btnResetPassword_Click;
        // 
        // lblRoleHelp
        // 
        lblRoleHelp.ForeColor = Color.FromArgb(98, 112, 120);
        lblRoleHelp.Location = new Point(20, 272);
        lblRoleHelp.Name = "lblRoleHelp";
        lblRoleHelp.Size = new Size(420, 52);
        lblRoleHelp.TabIndex = 14;
        lblRoleHelp.Text = "";
        // 
        // lblError
        // 
        lblError.Location = new Point(20, 326);
        lblError.Name = "lblError";
        lblError.Size = new Size(420, 44);
        lblError.TabIndex = 15;
        lblError.Text = "";
        // 
        // btnSave
        // 
        btnSave.Location = new Point(240, 376);
        btnSave.Name = "btnSave";
        btnSave.Size = new Size(100, 32);
        btnSave.TabIndex = 16;
        btnSave.Text = "Save";
        btnSave.Click += btnSave_Click;
        // 
        // btnCancel
        // 
        btnCancel.DialogResult = DialogResult.Cancel;
        btnCancel.Location = new Point(346, 376);
        btnCancel.Name = "btnCancel";
        btnCancel.Size = new Size(94, 32);
        btnCancel.TabIndex = 17;
        btnCancel.Text = "Cancel";
        // 
        // StaffEditForm
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(460, 424);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        AcceptButton = btnSave;
        CancelButton = btnCancel;
        Text = "Staff account";
        Controls.Add(lblName);
        Controls.Add(txtName);
        Controls.Add(lblEmail);
        Controls.Add(txtEmail);
        Controls.Add(lblRole);
        Controls.Add(cboRole);
        Controls.Add(lblBranch);
        Controls.Add(cboBranch);
        Controls.Add(chkActive);
        Controls.Add(lblPassword);
        Controls.Add(txtPassword);
        Controls.Add(lblConfirm);
        Controls.Add(txtConfirm);
        Controls.Add(btnResetPassword);
        Controls.Add(lblRoleHelp);
        Controls.Add(lblError);
        Controls.Add(btnSave);
        Controls.Add(btnCancel);
        Name = "StaffEditForm";
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Label lblName;
    private TextBox txtName;
    private Label lblEmail;
    private TextBox txtEmail;
    private Label lblRole;
    private ComboBox cboRole;
    private Label lblBranch;
    private ComboBox cboBranch;
    private CheckBox chkActive;
    private Label lblPassword;
    private TextBox txtPassword;
    private Label lblConfirm;
    private TextBox txtConfirm;
    private Button btnResetPassword;
    private Label lblRoleHelp;
    private Label lblError;
    private Button btnSave;
    private Button btnCancel;
}
