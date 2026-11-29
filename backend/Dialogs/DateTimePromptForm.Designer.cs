namespace NTA_CRMS.Dialogs;

partial class DateTimePromptForm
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
        lblTime = new Label();
        dtpTime = new DateTimePicker();
        btnCancel = new Button();
        btnOk = new Button();
        SuspendLayout();
        // 
        // lblPrompt
        // 
        lblPrompt.Location = new Point(16, 14);
        lblPrompt.Name = "lblPrompt";
        lblPrompt.Size = new Size(348, 22);
        lblPrompt.TabIndex = 0;
        lblPrompt.Text = "New date and time";
        // 
        // lblDate
        // 
        lblDate.AutoSize = true;
        lblDate.Location = new Point(16, 44);
        lblDate.Name = "lblDate";
        lblDate.TabIndex = 1;
        lblDate.Text = "Date";
        // 
        // dtpDate
        // 
        dtpDate.Format = DateTimePickerFormat.Short;
        dtpDate.Location = new Point(16, 62);
        dtpDate.Name = "dtpDate";
        dtpDate.Size = new Size(160, 23);
        dtpDate.TabIndex = 2;
        // 
        // lblTime
        // 
        lblTime.AutoSize = true;
        lblTime.Location = new Point(190, 44);
        lblTime.Name = "lblTime";
        lblTime.TabIndex = 3;
        lblTime.Text = "Time";
        // 
        // dtpTime
        // 
        dtpTime.Format = DateTimePickerFormat.Custom;
        dtpTime.CustomFormat = "h:mm tt";
        dtpTime.ShowUpDown = true;
        dtpTime.Location = new Point(190, 62);
        dtpTime.Name = "dtpTime";
        dtpTime.Size = new Size(120, 23);
        dtpTime.TabIndex = 4;
        // 
        // btnCancel
        // 
        btnCancel.DialogResult = DialogResult.Cancel;
        btnCancel.Location = new Point(170, 128);
        btnCancel.Name = "btnCancel";
        btnCancel.Size = new Size(90, 32);
        btnCancel.TabIndex = 5;
        btnCancel.Text = "Cancel";
        // 
        // btnOk
        // 
        btnOk.Location = new Point(266, 128);
        btnOk.Name = "btnOk";
        btnOk.Size = new Size(98, 32);
        btnOk.TabIndex = 6;
        btnOk.Text = "Confirm";
        btnOk.Click += btnOk_Click;
        // 
        // DateTimePromptForm
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(380, 176);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Pick date and time";
        BackColor = Color.White;
        AcceptButton = btnOk;
        CancelButton = btnCancel;
        Controls.Add(lblPrompt);
        Controls.Add(lblDate);
        Controls.Add(dtpDate);
        Controls.Add(lblTime);
        Controls.Add(dtpTime);
        Controls.Add(btnCancel);
        Controls.Add(btnOk);
        Name = "DateTimePromptForm";
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Label lblPrompt;
    private Label lblDate;
    private DateTimePicker dtpDate;
    private Label lblTime;
    private DateTimePicker dtpTime;
    private Button btnCancel;
    private Button btnOk;
}
