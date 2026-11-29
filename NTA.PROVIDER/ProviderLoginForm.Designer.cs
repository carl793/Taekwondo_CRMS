namespace NTA.PROVIDER;

partial class ProviderLoginForm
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
        pnlBrand = new Panel();
        lblTitle = new Label();
        lblSub = new Label();
        lblEmail = new Label();
        txtEmail = new TextBox();
        lblPassword = new Label();
        txtPassword = new TextBox();
        lblConfirm = new Label();
        txtConfirm = new TextBox();
        lblError = new Label();
        btnExit = new Button();
        btnSignIn = new Button();
        pnlBrand.SuspendLayout();
        SuspendLayout();
        // 
        // pnlBrand
        // 
        pnlBrand.Controls.Add(lblTitle);
        pnlBrand.Controls.Add(lblSub);
        pnlBrand.Dock = DockStyle.Top;
        pnlBrand.BackColor = Color.FromArgb(22, 50, 56);
        pnlBrand.Location = new Point(0, 0);
        pnlBrand.Name = "pnlBrand";
        pnlBrand.Size = new Size(400, 70);
        pnlBrand.TabIndex = 0;
        // 
        // lblTitle
        // 
        lblTitle.AutoSize = true;
        lblTitle.Font = new Font("Segoe UI", 13F, FontStyle.Bold);
        lblTitle.ForeColor = Color.White;
        lblTitle.Location = new Point(20, 14);
        lblTitle.Name = "lblTitle";
        lblTitle.TabIndex = 0;
        lblTitle.Text = "NTA CRMS — Provider Console";
        // 
        // lblSub
        // 
        lblSub.AutoSize = true;
        lblSub.ForeColor = Color.FromArgb(214, 225, 226);
        lblSub.Location = new Point(22, 44);
        lblSub.Name = "lblSub";
        lblSub.TabIndex = 1;
        lblSub.Text = "Developer / super-admin access";
        // 
        // lblEmail
        // 
        lblEmail.AutoSize = true;
        lblEmail.Location = new Point(24, 88);
        lblEmail.Name = "lblEmail";
        lblEmail.TabIndex = 1;
        lblEmail.Text = "Email";
        // 
        // txtEmail
        // 
        txtEmail.Location = new Point(24, 108);
        txtEmail.Name = "txtEmail";
        txtEmail.Size = new Size(352, 23);
        txtEmail.TabIndex = 2;
        // 
        // lblPassword
        // 
        lblPassword.AutoSize = true;
        lblPassword.Location = new Point(24, 142);
        lblPassword.Name = "lblPassword";
        lblPassword.TabIndex = 3;
        lblPassword.Text = "Password";
        // 
        // txtPassword
        // 
        txtPassword.UseSystemPasswordChar = true;
        txtPassword.Location = new Point(24, 162);
        txtPassword.Name = "txtPassword";
        txtPassword.Size = new Size(352, 23);
        txtPassword.TabIndex = 4;
        // 
        // lblConfirm
        // 
        lblConfirm.AutoSize = true;
        lblConfirm.Location = new Point(24, 196);
        lblConfirm.Name = "lblConfirm";
        lblConfirm.TabIndex = 5;
        lblConfirm.Text = "Confirm password";
        // 
        // txtConfirm
        // 
        txtConfirm.UseSystemPasswordChar = true;
        txtConfirm.Location = new Point(24, 216);
        txtConfirm.Name = "txtConfirm";
        txtConfirm.Size = new Size(352, 23);
        txtConfirm.TabIndex = 6;
        // 
        // lblError
        // 
        lblError.ForeColor = Color.FromArgb(176, 42, 42);
        lblError.Location = new Point(24, 246);
        lblError.Name = "lblError";
        lblError.Size = new Size(352, 34);
        lblError.TabIndex = 7;
        lblError.Text = "";
        // 
        // btnExit
        // 
        btnExit.DialogResult = DialogResult.Cancel;
        btnExit.Location = new Point(150, 284);
        btnExit.Name = "btnExit";
        btnExit.Size = new Size(110, 32);
        btnExit.TabIndex = 8;
        btnExit.Text = "Exit";
        // 
        // btnSignIn
        // 
        btnSignIn.Location = new Point(266, 284);
        btnSignIn.Name = "btnSignIn";
        btnSignIn.Size = new Size(110, 32);
        btnSignIn.TabIndex = 9;
        btnSignIn.Text = "Sign in";
        btnSignIn.Click += btnSignIn_Click;
        // 
        // ProviderLoginForm
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        AcceptButton = btnSignIn;
        BackColor = Color.White;
        CancelButton = btnExit;
        ClientSize = new Size(400, 330);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        Text = "Provider Console — sign in";
        Controls.Add(pnlBrand);
        Controls.Add(lblEmail);
        Controls.Add(txtEmail);
        Controls.Add(lblPassword);
        Controls.Add(txtPassword);
        Controls.Add(lblConfirm);
        Controls.Add(txtConfirm);
        Controls.Add(lblError);
        Controls.Add(btnExit);
        Controls.Add(btnSignIn);
        Name = "ProviderLoginForm";
        pnlBrand.ResumeLayout(false);
        pnlBrand.PerformLayout();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Panel pnlBrand;
    private Label lblTitle;
    private Label lblSub;
    private Label lblEmail;
    private TextBox txtEmail;
    private Label lblPassword;
    private TextBox txtPassword;
    private Label lblConfirm;
    private TextBox txtConfirm;
    private Label lblError;
    private Button btnExit;
    private Button btnSignIn;
}
