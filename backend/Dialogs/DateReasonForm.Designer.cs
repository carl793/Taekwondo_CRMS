namespace NTA_CRMS.Dialogs;

partial class DateReasonForm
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
        lblDate = new Label();
        dtpDate = new DateTimePicker();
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
        lblPrompt.Size = new Size(428, 56);
        lblPrompt.TabIndex = 0;
        lblPrompt.Text = "";
        // 
        // lblDate
        // 
        lblDate.AutoSize = true;
        lblDate.Location = new Point(16, 76);
        lblDate.Name = "lblDate";
        lblDate.TabIndex = 1;
        lblDate.Text = "Date *";
        // 
        // dtpDate
        // 
        dtpDate.Format = DateTimePickerFormat.Short;
        dtpDate.Location = new Point(16, 96);
        dtpDate.Name = "dtpDate";
        dtpDate.Size = new Size(200, 23);
        dtpDate.TabIndex = 2;
        // 
        // lblReason
        // 
        lblReason.AutoSize = true;
        lblReason.Location = new Point(16, 128);
        lblReason.Name = "lblReason";
        lblReason.TabIndex = 3;
        lblReason.Text = "Reason *";
        // 
        // txtReason
        // 
        txtReason.Multiline = true;
        txtReason.ScrollBars = ScrollBars.Vertical;
        txtReason.MaxLength = 500;
        txtReason.Location = new Point(16, 148);
        txtReason.Name = "txtReason";
        txtReason.Size = new Size(428, 90);
        txtReason.TabIndex = 4;
        // 
        // lblError
        // 
        lblError.Location = new Point(16, 244);
        lblError.Name = "lblError";
        lblError.Size = new Size(210, 40);
        lblError.TabIndex = 5;
        lblError.Text = "";
        // 
        // btnCancel
        // 
        btnCancel.DialogResult = DialogResult.Cancel;
        btnCancel.Location = new Point(232, 252);
        btnCancel.Name = "btnCancel";
        btnCancel.Size = new Size(90, 32);
        btnCancel.TabIndex = 6;
        btnCancel.Text = "Cancel";
        // 
        // btnOk
        // 
        btnOk.Location = new Point(328, 252);
        btnOk.Name = "btnOk";
        btnOk.Size = new Size(116, 32);
        btnOk.TabIndex = 7;
        btnOk.Text = "Save";
        btnOk.Click += btnOk_Click;
        // 
        // DateReasonForm
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(460, 298);
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Date";
        BackColor = Color.White;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        CancelButton = btnCancel;
        Controls.Add(lblPrompt);
        Controls.Add(lblDate);
        Controls.Add(dtpDate);
        Controls.Add(lblReason);
        Controls.Add(txtReason);
        Controls.Add(lblError);
        Controls.Add(btnCancel);
        Controls.Add(btnOk);
        Name = "DateReasonForm";
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Label lblPrompt;
    private Label lblDate;
    private DateTimePicker dtpDate;
    private Label lblReason;
    private TextBox txtReason;
    private Label lblError;
    private Button btnCancel;
    private Button btnOk;
}
