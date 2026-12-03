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
        pnlCard = new Panel();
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
        btnSignIn = new Button();
        btnCancel = new Button();
        btnActivate = new Button();
        lblHint = new Label();
        pnlCard.SuspendLayout();
        SuspendLayout();
        //
        // pnlCard
        //
        pnlCard.BorderStyle = BorderStyle.FixedSingle;
        pnlCard.Controls.Add(lblHint);
        pnlCard.Controls.Add(btnActivate);
        pnlCard.Controls.Add(btnCancel);
        pnlCard.Controls.Add(btnSignIn);
        pnlCard.Controls.Add(lblError);
        pnlCard.Controls.Add(txtPassword);
        pnlCard.Controls.Add(lblPassword);
        pnlCard.Controls.Add(txtEmail);
        pnlCard.Controls.Add(lblEmail);
        pnlCard.Controls.Add(lblClub);
        pnlCard.Controls.Add(cboWorkstation);
        pnlCard.Controls.Add(lblWorkstation);
        pnlCard.Controls.Add(lblTagline);
        pnlCard.Controls.Add(lblAppName);
        pnlCard.Controls.Add(lblMark);
        pnlCard.Location = new Point(30, 26);
        pnlCard.Name = "pnlCard";
        pnlCard.Size = new Size(400, 574);
        pnlCard.TabIndex = 0;
        //
        // lblMark
        //
        lblMark.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        lblMark.Location = new Point(161, 28);
        lblMark.Name = "lblMark";
        lblMark.Size = new Size(76, 56);
        lblMark.TabIndex = 0;
        lblMark.Text = "NTA";
        lblMark.TextAlign = ContentAlignment.MiddleCenter;
        //
        // lblAppName
        //
        lblAppName.Font = new Font("Segoe UI", 15F, FontStyle.Bold);
        lblAppName.Location = new Point(20, 96);
        lblAppName.Name = "lblAppName";
        lblAppName.Size = new Size(358, 34);
        lblAppName.TabIndex = 1;
        lblAppName.Text = "NTA Athlete CRMS";
        lblAppName.TextAlign = ContentAlignment.MiddleCenter;
        //
        // lblTagline
        //
        lblTagline.ForeColor = Color.FromArgb(98, 112, 120);
        lblTagline.Location = new Point(20, 130);
        lblTagline.Name = "lblTagline";
        lblTagline.Size = new Size(358, 20);
        lblTagline.TabIndex = 2;
        lblTagline.Text = "Sign in with your staff account";
        lblTagline.TextAlign = ContentAlignment.MiddleCenter;
        //
        // lblWorkstation
        //
        lblWorkstation.AutoSize = true;
        lblWorkstation.Location = new Point(30, 170);
        lblWorkstation.Name = "lblWorkstation";
        lblWorkstation.Size = new Size(72, 15);
        lblWorkstation.TabIndex = 3;
        lblWorkstation.Text = "Workstation";
        //
        // cboWorkstation
        //
        cboWorkstation.DropDownStyle = ComboBoxStyle.DropDownList;
        cboWorkstation.Location = new Point(30, 190);
        cboWorkstation.Name = "cboWorkstation";
        cboWorkstation.Size = new Size(338, 23);
        cboWorkstation.TabIndex = 4;
        cboWorkstation.SelectedIndexChanged += cboWorkstation_SelectedIndexChanged;
        //
        // lblClub
        //
        lblClub.Location = new Point(30, 222);
        lblClub.Name = "lblClub";
        lblClub.Size = new Size(338, 38);
        lblClub.TabIndex = 5;
        lblClub.Text = "Club / branch / tier";
        //
        // lblEmail
        //
        lblEmail.AutoSize = true;
        lblEmail.Location = new Point(30, 268);
        lblEmail.Name = "lblEmail";
        lblEmail.Size = new Size(36, 15);
        lblEmail.TabIndex = 6;
        lblEmail.Text = "Email";
        //
        // txtEmail
        //
        txtEmail.Location = new Point(30, 288);
        txtEmail.Name = "txtEmail";
        txtEmail.Size = new Size(338, 23);
        txtEmail.TabIndex = 7;
        //
        // lblPassword
        //
        lblPassword.AutoSize = true;
        lblPassword.Location = new Point(30, 322);
        lblPassword.Name = "lblPassword";
        lblPassword.Size = new Size(57, 15);
        lblPassword.TabIndex = 8;
        lblPassword.Text = "Password";
        //
        // txtPassword
        //
        txtPassword.Location = new Point(30, 342);
        txtPassword.Name = "txtPassword";
        txtPassword.Size = new Size(338, 23);
        txtPassword.TabIndex = 9;
        txtPassword.UseSystemPasswordChar = true;
        //
        // lblError
        //
        lblError.Location = new Point(30, 372);
        lblError.Name = "lblError";
        lblError.Size = new Size(338, 36);
        lblError.TabIndex = 10;
        //
        // btnSignIn
        //
        btnSignIn.Location = new Point(30, 414);
        btnSignIn.Name = "btnSignIn";
        btnSignIn.Size = new Size(338, 42);
        btnSignIn.TabIndex = 11;
        btnSignIn.Text = "Sign in";
        btnSignIn.Click += btnSignIn_Click;
        //
        // btnCancel
        //
        btnCancel.DialogResult = DialogResult.Cancel;
        btnCancel.Location = new Point(30, 470);
        btnCancel.Name = "btnCancel";
        btnCancel.Size = new Size(120, 34);
        btnCancel.TabIndex = 12;
        btnCancel.Text = "Exit";
        //
        // btnActivate
        //
        btnActivate.Location = new Point(208, 470);
        btnActivate.Name = "btnActivate";
        btnActivate.Size = new Size(160, 34);
        btnActivate.TabIndex = 13;
        btnActivate.Text = "Activate...";
        btnActivate.Click += btnActivate_Click;
        //
        // lblHint
        //
        lblHint.Location = new Point(30, 514);
        lblHint.Name = "lblHint";
        lblHint.Size = new Size(338, 46);
        lblHint.TabIndex = 14;
        //
        // LoginForm
        //
        AcceptButton = btnSignIn;
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        BackColor = Color.White;
        CancelButton = btnCancel;
        ClientSize = new Size(460, 626);
        Controls.Add(pnlCard);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "LoginForm";
        StartPosition = FormStartPosition.CenterScreen;
        Text = "Sign in — NTA Athlete CRMS";
        pnlCard.ResumeLayout(false);
        pnlCard.PerformLayout();
        ResumeLayout(false);
    }

    #endregion

    private Panel pnlCard;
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
    private Button btnSignIn;
    private Button btnCancel;
    private Button btnActivate;
    private Label lblHint;
}
