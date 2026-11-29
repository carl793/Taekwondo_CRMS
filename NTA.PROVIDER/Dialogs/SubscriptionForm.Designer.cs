namespace NTA.PROVIDER.Dialogs;

partial class SubscriptionForm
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
        lblTier = new Label();
        cboTier = new ComboBox();
        lblStart = new Label();
        dtpStart = new DateTimePicker();
        lblPaidUntil = new Label();
        dtpPaidUntil = new DateTimePicker();
        lblNote = new Label();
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
        lblTenant.Size = new Size(360, 20);
        lblTenant.TabIndex = 0;
        lblTenant.Text = "";
        // 
        // lblTier
        // 
        lblTier.AutoSize = true;
        lblTier.Location = new Point(20, 44);
        lblTier.Name = "lblTier";
        lblTier.TabIndex = 1;
        lblTier.Text = "Plan";
        // 
        // cboTier
        // 
        cboTier.DropDownStyle = ComboBoxStyle.DropDownList;
        cboTier.Location = new Point(20, 64);
        cboTier.Name = "cboTier";
        cboTier.Size = new Size(170, 23);
        cboTier.TabIndex = 2;
        cboTier.SelectedIndexChanged += cboTier_SelectedIndexChanged;
        // 
        // lblStart
        // 
        lblStart.AutoSize = true;
        lblStart.Location = new Point(210, 44);
        lblStart.Name = "lblStart";
        lblStart.TabIndex = 3;
        lblStart.Text = "Start date";
        // 
        // dtpStart
        // 
        dtpStart.Format = DateTimePickerFormat.Short;
        dtpStart.Location = new Point(210, 64);
        dtpStart.Name = "dtpStart";
        dtpStart.Size = new Size(170, 23);
        dtpStart.TabIndex = 4;
        // 
        // lblPaidUntil
        // 
        lblPaidUntil.AutoSize = true;
        lblPaidUntil.Location = new Point(20, 98);
        lblPaidUntil.Name = "lblPaidUntil";
        lblPaidUntil.TabIndex = 5;
        lblPaidUntil.Text = "Paid until";
        // 
        // dtpPaidUntil
        // 
        dtpPaidUntil.Format = DateTimePickerFormat.Short;
        dtpPaidUntil.Location = new Point(20, 118);
        dtpPaidUntil.Name = "dtpPaidUntil";
        dtpPaidUntil.Size = new Size(170, 23);
        dtpPaidUntil.TabIndex = 6;
        // 
        // lblNote
        // 
        lblNote.ForeColor = Color.FromArgb(98, 112, 120);
        lblNote.Location = new Point(210, 98);
        lblNote.Name = "lblNote";
        lblNote.Size = new Size(170, 60);
        lblNote.TabIndex = 7;
        lblNote.Text = "Free Basic has no end date. 14 days of grace follow the paid-until date.";
        // 
        // lblError
        // 
        lblError.ForeColor = Color.FromArgb(176, 42, 42);
        lblError.Location = new Point(20, 160);
        lblError.Name = "lblError";
        lblError.Size = new Size(360, 36);
        lblError.TabIndex = 8;
        lblError.Text = "";
        // 
        // btnCancel
        // 
        btnCancel.DialogResult = DialogResult.Cancel;
        btnCancel.Location = new Point(154, 204);
        btnCancel.Name = "btnCancel";
        btnCancel.Size = new Size(110, 32);
        btnCancel.TabIndex = 9;
        btnCancel.Text = "Cancel";
        // 
        // btnSave
        // 
        btnSave.Location = new Point(270, 204);
        btnSave.Name = "btnSave";
        btnSave.Size = new Size(110, 32);
        btnSave.TabIndex = 10;
        btnSave.Text = "Save";
        btnSave.Click += btnSave_Click;
        // 
        // SubscriptionForm
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        AcceptButton = btnSave;
        BackColor = Color.White;
        CancelButton = btnCancel;
        ClientSize = new Size(400, 250);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Change plan / renew";
        Controls.Add(lblTenant);
        Controls.Add(lblTier);
        Controls.Add(cboTier);
        Controls.Add(lblStart);
        Controls.Add(dtpStart);
        Controls.Add(lblPaidUntil);
        Controls.Add(dtpPaidUntil);
        Controls.Add(lblNote);
        Controls.Add(lblError);
        Controls.Add(btnCancel);
        Controls.Add(btnSave);
        Name = "SubscriptionForm";
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Label lblTenant;
    private Label lblTier;
    private ComboBox cboTier;
    private Label lblStart;
    private DateTimePicker dtpStart;
    private Label lblPaidUntil;
    private DateTimePicker dtpPaidUntil;
    private Label lblNote;
    private Label lblError;
    private Button btnCancel;
    private Button btnSave;
}
