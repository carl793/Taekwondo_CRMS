namespace NTA_CRMS.Dialogs;

partial class PasswordResetForm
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
        lblIntro = new Label();
        lblPassword = new Label();
        txtPassword = new TextBox();
        lblConfirm = new Label();
        txtConfirm = new TextBox();
        lblError = new Label();
        btnSave = new Button();
        btnCancel = new Button();
        SuspendLayout();
        // 
        // lblIntro
        // 
        lblIntro.Location = new Point(20, 16);
        lblIntro.Name = "lblIntro";
        lblIntro.Size = new Size(380, 40);
        lblIntro.TabIndex = 0;
        lblIntro.Text = "";
        // 
        // lblPassword
        // 
        lblPassword.AutoSize = true;
        lblPassword.Location = new Point(20, 62);
        lblPassword.Name = "lblPassword";
        lblPassword.TabIndex = 1;
        lblPassword.Text = "New password * (at least 8 characters)";
        // 
        // txtPassword
        // 
        txtPassword.UseSystemPasswordChar = true;
        txtPassword.Location = new Point(20, 82);
        txtPassword.Name = "txtPassword";
        txtPassword.Size = new Size(380, 23);
        txtPassword.TabIndex = 2;
        // 
        // lblConfirm
        // 
        lblConfirm.AutoSize = true;
        lblConfirm.Location = new Point(20, 116);
        lblConfirm.Name = "lblConfirm";
        lblConfirm.TabIndex = 3;
        lblConfirm.Text = "Confirm new password *";
        // 
        // txtConfirm
        // 
        txtConfirm.UseSystemPasswordChar = true;
        txtConfirm.Location = new Point(20, 136);
        txtConfirm.Name = "txtConfirm";
        txtConfirm.Size = new Size(380, 23);
        txtConfirm.TabIndex = 4;
        // 
        // lblError
        // 
        lblError.Location = new Point(20, 168);
        lblError.Name = "lblError";
        lblError.Size = new Size(380, 36);
        lblError.TabIndex = 5;
        lblError.Text = "";
        // 
        // btnSave
        // 
        btnSave.Location = new Point(196, 208);
        btnSave.Name = "btnSave";
        btnSave.Size = new Size(110, 32);
        btnSave.TabIndex = 6;
        btnSave.Text = "Set password";
        btnSave.Click += btnSave_Click;
        // 
        // btnCancel
        // 
        btnCancel.DialogResult = DialogResult.Cancel;
        btnCancel.Location = new Point(312, 208);
        btnCancel.Name = "btnCancel";
        btnCancel.Size = new Size(88, 32);
        btnCancel.TabIndex = 7;
        btnCancel.Text = "Cancel";
        // 
        // PasswordResetForm
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(420, 256);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        AcceptButton = btnSave;
        CancelButton = btnCancel;
        Text = "Reset password";
        Controls.Add(lblIntro);
        Controls.Add(lblPassword);
        Controls.Add(txtPassword);
        Controls.Add(lblConfirm);
        Controls.Add(txtConfirm);
        Controls.Add(lblError);
        Controls.Add(btnSave);
        Controls.Add(btnCancel);
        Name = "PasswordResetForm";
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Label lblIntro;
    private Label lblPassword;
    private TextBox txtPassword;
    private Label lblConfirm;
    private TextBox txtConfirm;
    private Label lblError;
    private Button btnSave;
    private Button btnCancel;
}
