namespace NTA.PROVIDER.Dialogs;

partial class ContactEmailForm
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
        lblTenant = new Label();
        lblHelp = new Label();
        lblEmail = new Label();
        txtEmail = new TextBox();
        lblError = new Label();
        btnCancel = new Button();
        btnSave = new Button();
        SuspendLayout();
        // 
        // lblTenant
        // 
        lblTenant.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        lblTenant.Location = new Point(20, 14);
        lblTenant.Name = "lblTenant";
        lblTenant.Size = new Size(400, 20);
        lblTenant.TabIndex = 0;
        lblTenant.Text = "";
        // 
        // lblHelp
        // 
        lblHelp.ForeColor = Color.FromArgb(98, 112, 120);
        lblHelp.Location = new Point(20, 40);
        lblHelp.Name = "lblHelp";
        lblHelp.Size = new Size(400, 80);
        lblHelp.TabIndex = 1;
        lblHelp.Text = "The club's own mailbox. Every email the club sends from the CRMS shows the club's name and says \"reply to\" this address, so members' answers arrive here. The CRMS only sends; staff answer replies from this mailbox. Clubs get the change after Sync Master to cloud.";
        // 
        // lblEmail
        // 
        lblEmail.AutoSize = true;
        lblEmail.Location = new Point(20, 126);
        lblEmail.Name = "lblEmail";
        lblEmail.TabIndex = 2;
        lblEmail.Text = "Contact email";
        // 
        // txtEmail
        // 
        txtEmail.Location = new Point(20, 146);
        txtEmail.MaxLength = 200;
        txtEmail.Name = "txtEmail";
        txtEmail.Size = new Size(400, 23);
        txtEmail.TabIndex = 3;
        // 
        // lblError
        // 
        lblError.ForeColor = Color.FromArgb(176, 42, 42);
        lblError.Location = new Point(20, 174);
        lblError.Name = "lblError";
        lblError.Size = new Size(400, 36);
        lblError.TabIndex = 4;
        lblError.Text = "";
        // 
        // btnCancel
        // 
        btnCancel.DialogResult = DialogResult.Cancel;
        btnCancel.Location = new Point(194, 214);
        btnCancel.Name = "btnCancel";
        btnCancel.Size = new Size(110, 32);
        btnCancel.TabIndex = 5;
        btnCancel.Text = "Cancel";
        // 
        // btnSave
        // 
        btnSave.Location = new Point(310, 214);
        btnSave.Name = "btnSave";
        btnSave.Size = new Size(110, 32);
        btnSave.TabIndex = 6;
        btnSave.Text = "Save";
        btnSave.Click += btnSave_Click;
        // 
        // ContactEmailForm
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        AcceptButton = btnSave;
        BackColor = Color.White;
        CancelButton = btnCancel;
        ClientSize = new Size(440, 260);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Contact email";
        Controls.Add(lblTenant);
        Controls.Add(lblHelp);
        Controls.Add(lblEmail);
        Controls.Add(txtEmail);
        Controls.Add(lblError);
        Controls.Add(btnCancel);
        Controls.Add(btnSave);
        Name = "ContactEmailForm";
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Label lblTenant;
    private Label lblHelp;
    private Label lblEmail;
    private TextBox txtEmail;
    private Label lblError;
    private Button btnCancel;
    private Button btnSave;
}
