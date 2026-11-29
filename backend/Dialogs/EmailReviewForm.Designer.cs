namespace NTA_CRMS.Dialogs;

partial class EmailReviewForm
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
        lblRecipient = new Label();
        lblMeta = new Label();
        lblFrom = new Label();
        lblSubject = new Label();
        txtSubject = new TextBox();
        lblBody = new Label();
        txtBody = new TextBox();
        btnDiscard = new Button();
        btnClose = new Button();
        btnMarkSent = new Button();
        btnApprove = new Button();
        btnSend = new Button();
        lblWarning = new Label();
        lblNote = new Label();
        SuspendLayout();
        // 
        // lblRecipient
        // 
        lblRecipient.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
        lblRecipient.Location = new Point(16, 12);
        lblRecipient.Name = "lblRecipient";
        lblRecipient.Size = new Size(588, 22);
        lblRecipient.TabIndex = 0;
        lblRecipient.Text = "";
        // 
        // lblMeta
        // 
        lblMeta.ForeColor = Color.FromArgb(98, 112, 120);
        lblMeta.Location = new Point(16, 36);
        lblMeta.Name = "lblMeta";
        lblMeta.Size = new Size(588, 20);
        lblMeta.TabIndex = 1;
        lblMeta.Text = "";
        // 
        // lblFrom
        // 
        lblFrom.AutoEllipsis = true;
        lblFrom.ForeColor = Color.FromArgb(98, 112, 120);
        lblFrom.Location = new Point(16, 56);
        lblFrom.Name = "lblFrom";
        lblFrom.Size = new Size(588, 20);
        lblFrom.TabIndex = 13;
        lblFrom.Text = "";
        // 
        // lblSubject
        // 
        lblSubject.AutoSize = true;
        lblSubject.Location = new Point(16, 80);
        lblSubject.Name = "lblSubject";
        lblSubject.TabIndex = 2;
        lblSubject.Text = "Subject";
        // 
        // txtSubject
        // 
        txtSubject.Location = new Point(16, 100);
        txtSubject.Name = "txtSubject";
        txtSubject.Size = new Size(588, 23);
        txtSubject.TabIndex = 3;
        // 
        // lblBody
        // 
        lblBody.AutoSize = true;
        lblBody.Location = new Point(16, 132);
        lblBody.Name = "lblBody";
        lblBody.TabIndex = 4;
        lblBody.Text = "Body";
        // 
        // txtBody
        // 
        txtBody.Multiline = true;
        txtBody.ScrollBars = ScrollBars.Vertical;
        txtBody.Location = new Point(16, 152);
        txtBody.Name = "txtBody";
        txtBody.Size = new Size(588, 232);
        txtBody.TabIndex = 5;
        // 
        // btnDiscard
        // 
        btnDiscard.Location = new Point(16, 398);
        btnDiscard.Name = "btnDiscard";
        btnDiscard.Size = new Size(90, 32);
        btnDiscard.TabIndex = 6;
        btnDiscard.Text = "Discard";
        btnDiscard.Click += btnDiscard_Click;
        // 
        // btnClose
        // 
        btnClose.DialogResult = DialogResult.Cancel;
        btnClose.Location = new Point(112, 398);
        btnClose.Name = "btnClose";
        btnClose.Size = new Size(90, 32);
        btnClose.TabIndex = 7;
        btnClose.Text = "Close";
        // 
        // btnMarkSent
        // 
        btnMarkSent.Location = new Point(270, 398);
        btnMarkSent.Name = "btnMarkSent";
        btnMarkSent.Size = new Size(106, 32);
        btnMarkSent.TabIndex = 8;
        btnMarkSent.Text = "Mark as Sent";
        btnMarkSent.Click += btnMarkSent_Click;
        // 
        // btnApprove
        // 
        btnApprove.Location = new Point(382, 398);
        btnApprove.Name = "btnApprove";
        btnApprove.Size = new Size(86, 32);
        btnApprove.TabIndex = 9;
        btnApprove.Text = "Approve";
        btnApprove.Click += btnApprove_Click;
        // 
        // btnSend
        // 
        btnSend.Location = new Point(474, 398);
        btnSend.Name = "btnSend";
        btnSend.Size = new Size(130, 32);
        btnSend.TabIndex = 11;
        btnSend.Text = "Send now";
        btnSend.Click += btnSend_Click;
        // 
        // lblWarning
        // 
        lblWarning.Location = new Point(16, 438);
        lblWarning.Name = "lblWarning";
        lblWarning.Size = new Size(588, 36);
        lblWarning.TabIndex = 12;
        lblWarning.Text = "";
        // 
        // lblNote
        // 
        lblNote.ForeColor = Color.FromArgb(98, 112, 120);
        lblNote.Location = new Point(16, 476);
        lblNote.Name = "lblNote";
        lblNote.Size = new Size(588, 36);
        lblNote.TabIndex = 10;
        lblNote.Text = "This app does not send email by itself: approve the text, send it, then use Mark as Sent so the record stays accurate.";
        // 
        // EmailReviewForm
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(620, 520);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Review Email";
        BackColor = Color.White;
        CancelButton = btnClose;
        Controls.Add(lblRecipient);
        Controls.Add(lblMeta);
        Controls.Add(lblFrom);
        Controls.Add(lblSubject);
        Controls.Add(txtSubject);
        Controls.Add(lblBody);
        Controls.Add(txtBody);
        Controls.Add(btnDiscard);
        Controls.Add(btnClose);
        Controls.Add(btnMarkSent);
        Controls.Add(btnApprove);
        Controls.Add(btnSend);
        Controls.Add(lblWarning);
        Controls.Add(lblNote);
        Name = "EmailReviewForm";
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Label lblRecipient;
    private Label lblMeta;
    private Label lblFrom;
    private Label lblSubject;
    private TextBox txtSubject;
    private Label lblBody;
    private TextBox txtBody;
    private Button btnDiscard;
    private Button btnClose;
    private Button btnMarkSent;
    private Button btnApprove;
    private Button btnSend;
    private Label lblWarning;
    private Label lblNote;
}
