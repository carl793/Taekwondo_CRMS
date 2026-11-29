namespace NTA_CRMS.Dialogs;

partial class MoneyReasonForm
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
        lblPrompt = new Label();
        chkRefund = new CheckBox();
        lblMethod = new Label();
        cboMethod = new ComboBox();
        lblReason = new Label();
        txtReason = new TextBox();
        lblError = new Label();
        btnCancel = new Button();
        btnOk = new Button();
        SuspendLayout();
        // 
        // lblPrompt
        // 
        lblPrompt.Location = new Point(16, 14);
        lblPrompt.Name = "lblPrompt";
        lblPrompt.Size = new Size(448, 56);
        lblPrompt.TabIndex = 0;
        lblPrompt.Text = "";
        // 
        // chkRefund
        // 
        chkRefund.AutoSize = true;
        chkRefund.Location = new Point(16, 76);
        chkRefund.Name = "chkRefund";
        chkRefund.TabIndex = 1;
        chkRefund.Text = "Refund now";
        chkRefund.CheckedChanged += chkRefund_CheckedChanged;
        // 
        // lblMethod
        // 
        lblMethod.AutoSize = true;
        lblMethod.Location = new Point(250, 78);
        lblMethod.Name = "lblMethod";
        lblMethod.TabIndex = 2;
        lblMethod.Text = "Given back as";
        // 
        // cboMethod
        // 
        cboMethod.DropDownStyle = ComboBoxStyle.DropDownList;
        cboMethod.Location = new Point(340, 74);
        cboMethod.Name = "cboMethod";
        cboMethod.Size = new Size(124, 23);
        cboMethod.TabIndex = 3;
        // 
        // lblReason
        // 
        lblReason.AutoSize = true;
        lblReason.Location = new Point(16, 108);
        lblReason.Name = "lblReason";
        lblReason.TabIndex = 4;
        lblReason.Text = "Reason *";
        // 
        // txtReason
        // 
        txtReason.Multiline = true;
        txtReason.ScrollBars = ScrollBars.Vertical;
        txtReason.MaxLength = 500;
        txtReason.Location = new Point(16, 128);
        txtReason.Name = "txtReason";
        txtReason.Size = new Size(448, 90);
        txtReason.TabIndex = 5;
        // 
        // lblError
        // 
        lblError.Location = new Point(16, 224);
        lblError.Name = "lblError";
        lblError.Size = new Size(230, 40);
        lblError.TabIndex = 6;
        lblError.Text = "";
        // 
        // btnCancel
        // 
        btnCancel.DialogResult = DialogResult.Cancel;
        btnCancel.Location = new Point(252, 232);
        btnCancel.Name = "btnCancel";
        btnCancel.Size = new Size(90, 32);
        btnCancel.TabIndex = 7;
        btnCancel.Text = "Cancel";
        // 
        // btnOk
        // 
        btnOk.Location = new Point(348, 232);
        btnOk.Name = "btnOk";
        btnOk.Size = new Size(116, 32);
        btnOk.TabIndex = 8;
        btnOk.Text = "Confirm";
        btnOk.Click += btnOk_Click;
        // 
        // MoneyReasonForm
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(480, 278);
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Reason";
        BackColor = Color.White;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        CancelButton = btnCancel;
        Controls.Add(lblPrompt);
        Controls.Add(chkRefund);
        Controls.Add(lblMethod);
        Controls.Add(cboMethod);
        Controls.Add(lblReason);
        Controls.Add(txtReason);
        Controls.Add(lblError);
        Controls.Add(btnCancel);
        Controls.Add(btnOk);
        Name = "MoneyReasonForm";
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Label lblPrompt;
    private CheckBox chkRefund;
    private Label lblMethod;
    private ComboBox cboMethod;
    private Label lblReason;
    private TextBox txtReason;
    private Label lblError;
    private Button btnCancel;
    private Button btnOk;
}
