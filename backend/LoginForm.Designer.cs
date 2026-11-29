namespace NTA_CRMS;

partial class LoginForm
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
        lblMark = new Label();
        lblAppName = new Label();
        lblTagline = new Label();
        lblWorkstation = new Label();
        cboWorkstation = new ComboBox();
        lblClub = new Label();
        lblEmail = new Label();
        txtEmail = new TextBox();
        lblPassword = new Label();
        txtPassword = new TextBox();
        lblError = new Label();
        btnActivate = new Button();
        btnSignIn = new Button();
        btnCancel = new Button();
        lblHint = new Label();
        pnlBrand.SuspendLayout();
        SuspendLayout();
        //
        // pnlBrand
        //
        pnlBrand.Controls.Add(lblTagline);
        pnlBrand.Controls.Add(lblAppName);
        pnlBrand.Controls.Add(lblMark);
        pnlBrand.Dock = DockStyle.Top;
        pnlBrand.Location = new Point(0, 0);
        pnlBrand.Name = "pnlBrand";
        pnlBrand.Size = new Size(424, 92);
        pnlBrand.TabIndex = 0;
        //
        // lblMark
        //
        lblMark.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        lblMark.Location = new Point(24, 24);
        lblMark.Name = "lblMark";
        lblMark.Size = new Size(44, 44);
        lblMark.TabIndex = 0;
        lblMark.Text = "NTA";
        lblMark.TextAlign = ContentAlignment.MiddleCenter;
        //
        // lblAppName
        //
        lblAppName.AutoSize = true;
        lblAppName.Font = new Font("Segoe UI", 14F, FontStyle.Bold);
        lblAppName.ForeColor = Color.White;
        lblAppName.Location = new Point(80, 20);
        lblAppName.Name = "lblAppName";
        lblAppName.Size = new Size(186, 25);
        lblAppName.TabIndex = 1;
        lblAppName.Text = "NTA Athlete CRMS";
        //
        // lblTagline
        //
        lblTagline.AutoSize = true;
        lblTagline.ForeColor = Color.FromArgb(216, 227, 228);
        lblTagline.Location = new Point(82, 50);
        lblTagline.Name = "lblTagline";
        lblTagline.Size = new Size(160, 15);
        lblTagline.TabIndex = 2;
        lblTagline.Text = "Sign in with your staff account";
        //
        // lblWorkstation
        //
        lblWorkstation.AutoSize = true;
        lblWorkstation.Location = new Point(24, 106);
        lblWorkstation.Name = "lblWorkstation";
        lblWorkstation.Size = new Size(72, 15);
        lblWorkstation.TabIndex = 1;
        lblWorkstation.Text = "Workstation";
        //
        // cboWorkstation
        //
        cboWorkstation.DropDownStyle = ComboBoxStyle.DropDownList;
        cboWorkstation.Location = new Point(24, 126);
        cboWorkstation.Name = "cboWorkstation";
        cboWorkstation.Size = new Size(376, 23);
        cboWorkstation.TabIndex = 2;
        cboWorkstation.SelectedIndexChanged += cboWorkstation_SelectedIndexChanged;
        //
        // lblClub
        //
        lblClub.Location = new Point(24, 154);
        lblClub.Name = "lblClub";
        lblClub.Size = new Size(376, 34);
        lblClub.TabIndex = 3;
        lblClub.Text = "Club / branch / tier";
        //
        // lblEmail
        //
        lblEmail.AutoSize = true;
        lblEmail.Location = new Point(24, 194);
        lblEmail.Name = "lblEmail";
        lblEmail.Size = new Size(36, 15);
        lblEmail.TabIndex = 4;
        lblEmail.Text = "Email";
        //
        // txtEmail
        //
        txtEmail.Location = new Point(24, 214);
        txtEmail.Name = "txtEmail";
        txtEmail.Size = new Size(376, 23);
        txtEmail.TabIndex = 5;
        //
        // lblPassword
        //
        lblPassword.AutoSize = true;
        lblPassword.Location = new Point(24, 248);
        lblPassword.Name = "lblPassword";
        lblPassword.Size = new Size(57, 15);
        lblPassword.TabIndex = 6;
        lblPassword.Text = "Password";
        //
        // txtPassword
        //
        txtPassword.Location = new Point(24, 268);
        txtPassword.Name = "txtPassword";
        txtPassword.Size = new Size(376, 23);
        txtPassword.TabIndex = 7;
        txtPassword.UseSystemPasswordChar = true;
        //
        // lblError
        //
        lblError.Location = new Point(24, 298);
        lblError.Name = "lblError";
        lblError.Size = new Size(376, 34);
        lblError.TabIndex = 8;
        //
        // btnActivate
        //
        btnActivate.Location = new Point(24, 338);
        btnActivate.Name = "btnActivate";
        btnActivate.Size = new Size(140, 32);
        btnActivate.TabIndex = 11;
        btnActivate.Text = "Activate...";
        btnActivate.Click += btnActivate_Click;
        //
        // btnSignIn
        //
        btnSignIn.Location = new Point(290, 338);
        btnSignIn.Name = "btnSignIn";
        btnSignIn.Size = new Size(110, 32);
        btnSignIn.TabIndex = 9;
        btnSignIn.Text = "Sign in";
        btnSignIn.Click += btnSignIn_Click;
        //
        // btnCancel
        //
        btnCancel.DialogResult = DialogResult.Cancel;
        btnCancel.Location = new Point(174, 338);
        btnCancel.Name = "btnCancel";
        btnCancel.Size = new Size(110, 32);
        btnCancel.TabIndex = 10;
        btnCancel.Text = "Exit";
        //
        // lblHint
        //
        lblHint.Location = new Point(24, 380);
        lblHint.Name = "lblHint";
        lblHint.Size = new Size(376, 52);
        lblHint.TabIndex = 12;
        //
        // LoginForm
        //
        AcceptButton = btnSignIn;
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        BackColor = Color.White;
        CancelButton = btnCancel;
        ClientSize = new Size(424, 440);
        Controls.Add(lblHint);
        Controls.Add(btnActivate);
        Controls.Add(btnCancel);
        Controls.Add(btnSignIn);
        Controls.Add(lblError);
        Controls.Add(txtPassword);
        Controls.Add(lblPassword);
        Controls.Add(txtEmail);
        Controls.Add(lblEmail);
        Controls.Add(lblClub);
        Controls.Add(cboWorkstation);
        Controls.Add(lblWorkstation);
        Controls.Add(pnlBrand);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "LoginForm";
        StartPosition = FormStartPosition.CenterScreen;
        Text = "Sign in — NTA Athlete CRMS";
        pnlBrand.ResumeLayout(false);
        pnlBrand.PerformLayout();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Panel pnlBrand;
    private Label lblMark;
    private Label lblAppName;
    private Label lblTagline;
    private Label lblWorkstation;
    private ComboBox cboWorkstation;
    private Label lblClub;
    private Label lblEmail;
    private TextBox txtEmail;
    private Label lblPassword;
    private TextBox txtPassword;
    private Label lblError;
    private Button btnActivate;
    private Button btnSignIn;
    private Button btnCancel;
    private Label lblHint;
}
