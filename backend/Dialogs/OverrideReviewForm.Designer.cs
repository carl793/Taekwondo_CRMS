namespace NTA_CRMS.Dialogs;

partial class OverrideReviewForm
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
        lblInfo = new Label();
        lblReason = new Label();
        txtReason = new TextBox();
        lblError = new Label();
        btnApprove = new Button();
        btnReject = new Button();
        btnCancel = new Button();
        SuspendLayout();
        // 
        // lblInfo
        // 
        lblInfo.Location = new Point(20, 16);
        lblInfo.Name = "lblInfo";
        lblInfo.Size = new Size(420, 100);
        lblInfo.TabIndex = 0;
        lblInfo.Text = "";
        // 
        // lblReason
        // 
        lblReason.AutoSize = true;
        lblReason.Location = new Point(20, 122);
        lblReason.Name = "lblReason";
        lblReason.TabIndex = 1;
        lblReason.Text = "Your reason * (saved with your decision)";
        // 
        // txtReason
        // 
        txtReason.Multiline = true;
        txtReason.MaxLength = 500;
        txtReason.Location = new Point(20, 142);
        txtReason.Name = "txtReason";
        txtReason.Size = new Size(420, 64);
        txtReason.TabIndex = 2;
        // 
        // lblError
        // 
        lblError.Location = new Point(20, 210);
        lblError.Name = "lblError";
        lblError.Size = new Size(420, 36);
        lblError.TabIndex = 3;
        lblError.Text = "";
        // 
        // btnApprove
        // 
        btnApprove.Location = new Point(20, 252);
        btnApprove.Name = "btnApprove";
        btnApprove.Size = new Size(160, 32);
        btnApprove.TabIndex = 4;
        btnApprove.Text = "Approve: let in";
        btnApprove.Click += btnApprove_Click;
        // 
        // btnReject
        // 
        btnReject.Location = new Point(186, 252);
        btnReject.Name = "btnReject";
        btnReject.Size = new Size(130, 32);
        btnReject.TabIndex = 5;
        btnReject.Text = "Reject";
        btnReject.Click += btnReject_Click;
        // 
        // btnCancel
        // 
        btnCancel.DialogResult = DialogResult.Cancel;
        btnCancel.Location = new Point(340, 252);
        btnCancel.Name = "btnCancel";
        btnCancel.Size = new Size(100, 32);
        btnCancel.TabIndex = 6;
        btnCancel.Text = "Cancel";
        // 
        // OverrideReviewForm
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(460, 300);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        CancelButton = btnCancel;
        Text = "Review override request";
        Controls.Add(lblInfo);
        Controls.Add(lblReason);
        Controls.Add(txtReason);
        Controls.Add(lblError);
        Controls.Add(btnApprove);
        Controls.Add(btnReject);
        Controls.Add(btnCancel);
        Name = "OverrideReviewForm";
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Label lblInfo;
    private Label lblReason;
    private TextBox txtReason;
    private Label lblError;
    private Button btnApprove;
    private Button btnReject;
    private Button btnCancel;
}
