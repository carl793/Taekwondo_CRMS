namespace NTA_CRMS.Dialogs;

partial class OnboardingForm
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
        lblStep = new Label();
        lblTitle = new Label();
        pnlReceived = new Panel();
        lblIntro = new Label();
        lblReceived = new Label();
        lblBuiltIn = new Label();
        pnlAdmin = new Panel();
        lblAdminIntro = new Label();
        lblName = new Label();
        txtName = new TextBox();
        lblEmail = new Label();
        txtEmail = new TextBox();
        lblPassword = new Label();
        txtPassword = new TextBox();
        lblConfirm = new Label();
        txtConfirm = new TextBox();
        lblAdminNote = new Label();
        lblStatus = new Label();
        btnBack = new Button();
        btnCancel = new Button();
        btnNext = new Button();
        pnlReceived.SuspendLayout();
        pnlAdmin.SuspendLayout();
        SuspendLayout();
        //
        // lblStep
        //
        lblStep.Location = new Point(20, 14);
        lblStep.Name = "lblStep";
        lblStep.Size = new Size(520, 18);
        lblStep.TabIndex = 0;
        lblStep.Text = "Step 1 of 2 · What this branch received from Main";
        //
        // lblTitle
        //
        lblTitle.Font = new Font("Segoe UI", 13F, FontStyle.Bold);
        lblTitle.Location = new Point(20, 34);
        lblTitle.Name = "lblTitle";
        lblTitle.Size = new Size(520, 30);
        lblTitle.TabIndex = 1;
        lblTitle.Text = "Set up the branch";
        //
        // pnlReceived
        //
        pnlReceived.Controls.Add(lblIntro);
        pnlReceived.Controls.Add(lblReceived);
        pnlReceived.Controls.Add(lblBuiltIn);
        pnlReceived.Location = new Point(20, 72);
        pnlReceived.Name = "pnlReceived";
        pnlReceived.Size = new Size(520, 328);
        pnlReceived.TabIndex = 2;
        //
        // lblIntro
        //
        lblIntro.Location = new Point(0, 0);
        lblIntro.Name = "lblIntro";
        lblIntro.Size = new Size(520, 54);
        lblIntro.TabIndex = 0;
        lblIntro.Text = "The club's catalogs and settings are decided at the Main branch, so they arrived with the key. Nothing here needs typing again.";
        //
        // lblReceived
        //
        lblReceived.Location = new Point(0, 58);
        lblReceived.Name = "lblReceived";
        lblReceived.Size = new Size(520, 200);
        lblReceived.TabIndex = 1;
        lblReceived.Text = "Membership plans: 0";
        //
        // lblBuiltIn
        //
        lblBuiltIn.Location = new Point(0, 262);
        lblBuiltIn.Name = "lblBuiltIn";
        lblBuiltIn.Size = new Size(520, 64);
        lblBuiltIn.TabIndex = 2;
        lblBuiltIn.Text = "Built into the app: payment methods and disciplines.";
        //
        // pnlAdmin
        //
        pnlAdmin.Controls.Add(lblAdminIntro);
        pnlAdmin.Controls.Add(lblName);
        pnlAdmin.Controls.Add(txtName);
        pnlAdmin.Controls.Add(lblEmail);
        pnlAdmin.Controls.Add(txtEmail);
        pnlAdmin.Controls.Add(lblPassword);
        pnlAdmin.Controls.Add(txtPassword);
        pnlAdmin.Controls.Add(lblConfirm);
        pnlAdmin.Controls.Add(txtConfirm);
        pnlAdmin.Controls.Add(lblAdminNote);
        pnlAdmin.Location = new Point(20, 72);
        pnlAdmin.Name = "pnlAdmin";
        pnlAdmin.Size = new Size(520, 328);
        pnlAdmin.TabIndex = 3;
        pnlAdmin.Visible = false;
        //
        // lblAdminIntro
        //
        lblAdminIntro.Location = new Point(0, 0);
        lblAdminIntro.Name = "lblAdminIntro";
        lblAdminIntro.Size = new Size(520, 40);
        lblAdminIntro.TabIndex = 0;
        lblAdminIntro.Text = "Create the branch's Admin account. It is the first account that can sign in here.";
        //
        // lblName
        //
        lblName.AutoSize = true;
        lblName.Location = new Point(0, 48);
        lblName.Name = "lblName";
        lblName.Size = new Size(61, 15);
        lblName.TabIndex = 1;
        lblName.Text = "Full name";
        //
        // txtName
        //
        txtName.Location = new Point(0, 68);
        txtName.MaxLength = 150;
        txtName.Name = "txtName";
        txtName.Size = new Size(520, 23);
        txtName.TabIndex = 2;
        //
        // lblEmail
        //
        lblEmail.AutoSize = true;
        lblEmail.Location = new Point(0, 102);
        lblEmail.Name = "lblEmail";
        lblEmail.Size = new Size(166, 15);
        lblEmail.TabIndex = 3;
        lblEmail.Text = "Email (the sign-in name)";
        //
        // txtEmail
        //
        txtEmail.Location = new Point(0, 122);
        txtEmail.MaxLength = 200;
        txtEmail.Name = "txtEmail";
        txtEmail.Size = new Size(520, 23);
        txtEmail.TabIndex = 4;
        //
        // lblPassword
        //
        lblPassword.AutoSize = true;
        lblPassword.Location = new Point(0, 156);
        lblPassword.Name = "lblPassword";
        lblPassword.Size = new Size(152, 15);
        lblPassword.TabIndex = 5;
        lblPassword.Text = "Password (8 characters or more)";
        //
        // txtPassword
        //
        txtPassword.Location = new Point(0, 176);
        txtPassword.Name = "txtPassword";
        txtPassword.Size = new Size(254, 23);
        txtPassword.TabIndex = 6;
        txtPassword.UseSystemPasswordChar = true;
        //
        // lblConfirm
        //
        lblConfirm.AutoSize = true;
        lblConfirm.Location = new Point(266, 156);
        lblConfirm.Name = "lblConfirm";
        lblConfirm.Size = new Size(112, 15);
        lblConfirm.TabIndex = 7;
        lblConfirm.Text = "Password again";
        //
        // txtConfirm
        //
        txtConfirm.Location = new Point(266, 176);
        txtConfirm.Name = "txtConfirm";
        txtConfirm.Size = new Size(254, 23);
        txtConfirm.TabIndex = 8;
        txtConfirm.UseSystemPasswordChar = true;
        //
        // lblAdminNote
        //
        lblAdminNote.Location = new Point(0, 214);
        lblAdminNote.Name = "lblAdminNote";
        lblAdminNote.Size = new Size(520, 84);
        lblAdminNote.TabIndex = 9;
        lblAdminNote.Text = "This account signs in at this branch only.";
        //
        // lblStatus
        //
        lblStatus.Location = new Point(20, 406);
        lblStatus.Name = "lblStatus";
        lblStatus.Size = new Size(520, 40);
        lblStatus.TabIndex = 4;
        //
        // btnBack
        //
        btnBack.Location = new Point(20, 454);
        btnBack.Name = "btnBack";
        btnBack.Size = new Size(100, 32);
        btnBack.TabIndex = 7;
        btnBack.Text = "Back";
        btnBack.Visible = false;
        btnBack.Click += btnBack_Click;
        //
        // btnCancel
        //
        btnCancel.DialogResult = DialogResult.Cancel;
        btnCancel.Location = new Point(300, 454);
        btnCancel.Name = "btnCancel";
        btnCancel.Size = new Size(110, 32);
        btnCancel.TabIndex = 6;
        btnCancel.Text = "Cancel";
        //
        // btnNext
        //
        btnNext.Location = new Point(416, 454);
        btnNext.Name = "btnNext";
        btnNext.Size = new Size(124, 32);
        btnNext.TabIndex = 5;
        btnNext.Text = "Next";
        btnNext.Click += btnNext_Click;
        //
        // OnboardingForm
        //
        AcceptButton = btnNext;
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        BackColor = Color.White;
        CancelButton = btnCancel;
        ClientSize = new Size(560, 504);
        Controls.Add(lblStep);
        Controls.Add(lblTitle);
        Controls.Add(pnlReceived);
        Controls.Add(pnlAdmin);
        Controls.Add(lblStatus);
        Controls.Add(btnBack);
        Controls.Add(btnCancel);
        Controls.Add(btnNext);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "OnboardingForm";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Set up the branch";
        pnlReceived.ResumeLayout(false);
        pnlAdmin.ResumeLayout(false);
        pnlAdmin.PerformLayout();
        ResumeLayout(false);
    }

    #endregion

    private Label lblStep;
    private Label lblTitle;
    private Panel pnlReceived;
    private Label lblIntro;
    private Label lblReceived;
    private Label lblBuiltIn;
    private Panel pnlAdmin;
    private Label lblAdminIntro;
    private Label lblName;
    private TextBox txtName;
    private Label lblEmail;
    private TextBox txtEmail;
    private Label lblPassword;
    private TextBox txtPassword;
    private Label lblConfirm;
    private TextBox txtConfirm;
    private Label lblAdminNote;
    private Label lblStatus;
    private Button btnBack;
    private Button btnCancel;
    private Button btnNext;
}
