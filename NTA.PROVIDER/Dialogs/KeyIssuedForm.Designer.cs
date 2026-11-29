namespace NTA.PROVIDER.Dialogs;

partial class KeyIssuedForm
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
        txtKey = new TextBox();
        btnCopy = new Button();
        lblWarning = new Label();
        btnClose = new Button();
        SuspendLayout();
        // 
        // lblIntro
        // 
        lblIntro.Location = new Point(20, 14);
        lblIntro.Name = "lblIntro";
        lblIntro.Size = new Size(480, 56);
        lblIntro.TabIndex = 0;
        lblIntro.Text = "";
        // 
        // txtKey
        // 
        txtKey.ReadOnly = true;
        txtKey.BackColor = Color.White;
        txtKey.Font = new Font("Consolas", 10F);
        txtKey.Location = new Point(20, 78);
        txtKey.Name = "txtKey";
        txtKey.Size = new Size(480, 23);
        txtKey.TabIndex = 1;
        // 
        // btnCopy
        // 
        btnCopy.Location = new Point(20, 110);
        btnCopy.Name = "btnCopy";
        btnCopy.Size = new Size(120, 30);
        btnCopy.TabIndex = 2;
        btnCopy.Text = "Copy key";
        btnCopy.Click += btnCopy_Click;
        // 
        // lblWarning
        // 
        lblWarning.ForeColor = Color.FromArgb(98, 112, 120);
        lblWarning.Location = new Point(20, 150);
        lblWarning.Name = "lblWarning";
        lblWarning.Size = new Size(480, 36);
        lblWarning.TabIndex = 3;
        lblWarning.Text = "Shown only once: Master stores just a fingerprint (hash) of the key. If it is lost, issue a new key; the old one stops working.";
        // 
        // btnClose
        // 
        btnClose.DialogResult = DialogResult.OK;
        btnClose.Location = new Point(390, 188);
        btnClose.Name = "btnClose";
        btnClose.Size = new Size(110, 32);
        btnClose.TabIndex = 4;
        btnClose.Text = "Done";
        // 
        // KeyIssuedForm
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        AcceptButton = btnClose;
        BackColor = Color.White;
        CancelButton = btnClose;
        ClientSize = new Size(520, 232);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Branch key issued";
        Controls.Add(lblIntro);
        Controls.Add(txtKey);
        Controls.Add(btnCopy);
        Controls.Add(lblWarning);
        Controls.Add(btnClose);
        Name = "KeyIssuedForm";
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Label lblIntro;
    private TextBox txtKey;
    private Button btnCopy;
    private Label lblWarning;
    private Button btnClose;
}
