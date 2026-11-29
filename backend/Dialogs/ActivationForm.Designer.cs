namespace NTA_CRMS.Dialogs;

partial class ActivationForm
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
        lblKey = new Label();
        txtKey = new TextBox();
        lblStatus = new Label();
        btnActivate = new Button();
        btnCancel = new Button();
        SuspendLayout();
        //
        // lblIntro
        //
        lblIntro.Location = new Point(20, 16);
        lblIntro.Name = "lblIntro";
        lblIntro.Size = new Size(440, 64);
        lblIntro.TabIndex = 0;
        lblIntro.Text = "Enter the branch key issued by the provider for this workstation. The key is checked with the provider (internet needed once), then this PC is set up for that club and branch and works offline from then on.";
        //
        // lblKey
        //
        lblKey.AutoSize = true;
        lblKey.Location = new Point(20, 88);
        lblKey.Name = "lblKey";
        lblKey.Size = new Size(66, 15);
        lblKey.TabIndex = 1;
        lblKey.Text = "Branch key";
        //
        // txtKey
        //
        txtKey.Location = new Point(20, 108);
        txtKey.Name = "txtKey";
        txtKey.Size = new Size(440, 23);
        txtKey.TabIndex = 2;
        //
        // lblStatus
        //
        lblStatus.Location = new Point(20, 140);
        lblStatus.Name = "lblStatus";
        lblStatus.Size = new Size(440, 48);
        lblStatus.TabIndex = 3;
        //
        // btnActivate
        //
        btnActivate.Location = new Point(350, 196);
        btnActivate.Name = "btnActivate";
        btnActivate.Size = new Size(110, 32);
        btnActivate.TabIndex = 4;
        btnActivate.Text = "Activate";
        btnActivate.Click += btnActivate_Click;
        //
        // btnCancel
        //
        btnCancel.DialogResult = DialogResult.Cancel;
        btnCancel.Location = new Point(234, 196);
        btnCancel.Name = "btnCancel";
        btnCancel.Size = new Size(110, 32);
        btnCancel.TabIndex = 5;
        btnCancel.Text = "Cancel";
        //
        // ActivationForm
        //
        AcceptButton = btnActivate;
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        BackColor = Color.White;
        CancelButton = btnCancel;
        ClientSize = new Size(480, 244);
        Controls.Add(btnCancel);
        Controls.Add(btnActivate);
        Controls.Add(lblStatus);
        Controls.Add(txtKey);
        Controls.Add(lblKey);
        Controls.Add(lblIntro);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "ActivationForm";
        StartPosition = FormStartPosition.CenterParent;
        Text = "Activate workstation";
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Label lblIntro;
    private Label lblKey;
    private TextBox txtKey;
    private Label lblStatus;
    private Button btnActivate;
    private Button btnCancel;
}
