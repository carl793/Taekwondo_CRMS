namespace NTA_CRMS.Dialogs;

partial class BranchRequestForm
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
        lblName = new Label();
        txtName = new TextBox();
        lblContact = new Label();
        txtContact = new TextBox();
        lblAddress = new Label();
        txtAddress = new TextBox();
        lblReason = new Label();
        txtReason = new TextBox();
        lblError = new Label();
        btnCancel = new Button();
        btnSend = new Button();
        SuspendLayout();
        //
        // lblIntro
        //
        lblIntro.Location = new Point(16, 12);
        lblIntro.Name = "lblIntro";
        lblIntro.Size = new Size(508, 66);
        lblIntro.TabIndex = 0;
        lblIntro.Text = "The provider reviews the request. Once approved, the new branch is created with its own key, and it gets every module of the club's plan except the catalogs, configuration and staff accounts, which Main keeps.";
        //
        // lblName
        //
        lblName.AutoSize = true;
        lblName.Location = new Point(16, 86);
        lblName.Name = "lblName";
        lblName.TabIndex = 1;
        lblName.Text = "Branch name *";
        //
        // txtName
        //
        txtName.Location = new Point(16, 106);
        txtName.MaxLength = 150;
        txtName.Name = "txtName";
        txtName.Size = new Size(300, 23);
        txtName.TabIndex = 2;
        //
        // lblContact
        //
        lblContact.AutoSize = true;
        lblContact.Location = new Point(332, 86);
        lblContact.Name = "lblContact";
        lblContact.TabIndex = 3;
        lblContact.Text = "Contact number";
        //
        // txtContact
        //
        txtContact.Location = new Point(332, 106);
        txtContact.MaxLength = 50;
        txtContact.Name = "txtContact";
        txtContact.Size = new Size(192, 23);
        txtContact.TabIndex = 4;
        //
        // lblAddress
        //
        lblAddress.AutoSize = true;
        lblAddress.Location = new Point(16, 138);
        lblAddress.Name = "lblAddress";
        lblAddress.TabIndex = 5;
        lblAddress.Text = "Address";
        //
        // txtAddress
        //
        txtAddress.Location = new Point(16, 158);
        txtAddress.MaxLength = 300;
        txtAddress.Name = "txtAddress";
        txtAddress.Size = new Size(508, 23);
        txtAddress.TabIndex = 6;
        //
        // lblReason
        //
        lblReason.AutoSize = true;
        lblReason.Location = new Point(16, 190);
        lblReason.Name = "lblReason";
        lblReason.TabIndex = 7;
        lblReason.Text = "Why the club needs this branch * (the provider reads it)";
        //
        // txtReason
        //
        txtReason.AcceptsReturn = true;
        txtReason.Location = new Point(16, 210);
        txtReason.MaxLength = 1000;
        txtReason.Multiline = true;
        txtReason.Name = "txtReason";
        txtReason.ScrollBars = ScrollBars.Vertical;
        txtReason.Size = new Size(508, 96);
        txtReason.TabIndex = 8;
        //
        // lblError
        //
        lblError.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        lblError.Location = new Point(16, 316);
        lblError.Name = "lblError";
        lblError.Size = new Size(300, 44);
        lblError.TabIndex = 9;
        lblError.Text = "";
        //
        // btnCancel
        //
        btnCancel.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
        btnCancel.DialogResult = DialogResult.Cancel;
        btnCancel.Location = new Point(326, 324);
        btnCancel.Name = "btnCancel";
        btnCancel.Size = new Size(90, 32);
        btnCancel.TabIndex = 10;
        btnCancel.Text = "Cancel";
        //
        // btnSend
        //
        btnSend.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
        btnSend.Location = new Point(424, 324);
        btnSend.Name = "btnSend";
        btnSend.Size = new Size(100, 32);
        btnSend.TabIndex = 11;
        btnSend.Text = "Send request";
        btnSend.Click += btnSend_Click;
        //
        // BranchRequestForm
        //
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        BackColor = Color.White;
        CancelButton = btnCancel;
        ClientSize = new Size(540, 370);
        Controls.Add(lblIntro);
        Controls.Add(lblName);
        Controls.Add(txtName);
        Controls.Add(lblContact);
        Controls.Add(txtContact);
        Controls.Add(lblAddress);
        Controls.Add(txtAddress);
        Controls.Add(lblReason);
        Controls.Add(txtReason);
        Controls.Add(lblError);
        Controls.Add(btnCancel);
        Controls.Add(btnSend);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "BranchRequestForm";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Request a branch";
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Label lblIntro;
    private Label lblName;
    private TextBox txtName;
    private Label lblContact;
    private TextBox txtContact;
    private Label lblAddress;
    private TextBox txtAddress;
    private Label lblReason;
    private TextBox txtReason;
    private Label lblError;
    private Button btnCancel;
    private Button btnSend;
}
