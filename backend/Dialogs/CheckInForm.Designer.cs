namespace NTA_CRMS.Dialogs;

partial class CheckInForm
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
        lblAthlete = new Label();
        cboAthlete = new ComboBox();
        pnlOutcome = new Panel();
        pnlAccent = new Panel();
        lblVerdict = new Label();
        lblDetails = new Label();
        lblResult = new Label();
        lblRule = new Label();
        btnOverride = new Button();
        btnClose = new Button();
        btnCheckIn = new Button();
        pnlOutcome.SuspendLayout();
        pnlAccent.SuspendLayout();
        SuspendLayout();
        // 
        // lblAthlete
        // 
        lblAthlete.AutoSize = true;
        lblAthlete.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        lblAthlete.Location = new Point(16, 14);
        lblAthlete.Name = "lblAthlete";
        lblAthlete.TabIndex = 0;
        lblAthlete.Text = "Athlete (type to search)";
        // 
        // cboAthlete
        // 
        cboAthlete.Location = new Point(16, 34);
        cboAthlete.Name = "cboAthlete";
        cboAthlete.Size = new Size(528, 23);
        cboAthlete.TabIndex = 1;
        cboAthlete.SelectedIndexChanged += cboAthlete_SelectedIndexChanged;
        cboAthlete.Leave += cboAthlete_SelectedIndexChanged;
        // 
        // pnlOutcome
        // 
        pnlOutcome.Controls.Add(pnlAccent);
        pnlOutcome.Controls.Add(lblVerdict);
        pnlOutcome.Controls.Add(lblDetails);
        pnlOutcome.BackColor = Color.FromArgb(244, 246, 246);
        pnlOutcome.Location = new Point(16, 70);
        pnlOutcome.Name = "pnlOutcome";
        pnlOutcome.Size = new Size(528, 100);
        pnlOutcome.TabIndex = 2;
        // 
        // pnlAccent
        // 
        pnlAccent.Dock = DockStyle.Left;
        pnlAccent.BackColor = Color.FromArgb(98, 112, 120);
        pnlAccent.Location = new Point(0, 0);
        pnlAccent.Name = "pnlAccent";
        pnlAccent.Size = new Size(5, 100);
        pnlAccent.TabIndex = 0;
        // 
        // lblVerdict
        // 
        lblVerdict.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        lblVerdict.Location = new Point(16, 10);
        lblVerdict.Name = "lblVerdict";
        lblVerdict.Size = new Size(500, 22);
        lblVerdict.TabIndex = 1;
        lblVerdict.Text = "Select an athlete to see the system evaluation.";
        // 
        // lblDetails
        // 
        lblDetails.Location = new Point(16, 36);
        lblDetails.Name = "lblDetails";
        lblDetails.Size = new Size(500, 60);
        lblDetails.TabIndex = 2;
        lblDetails.Text = "";
        // 
        // lblResult
        // 
        lblResult.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        lblResult.Location = new Point(16, 178);
        lblResult.Name = "lblResult";
        lblResult.Size = new Size(528, 58);
        lblResult.TabIndex = 3;
        lblResult.Text = "";
        // 
        // lblRule
        // 
        lblRule.ForeColor = Color.FromArgb(98, 112, 120);
        lblRule.Location = new Point(16, 238);
        lblRule.Name = "lblRule";
        lblRule.Size = new Size(528, 34);
        lblRule.TabIndex = 4;
        lblRule.Text = "Allowed / Denied is decided by the system from membership status and overdue charges. The check-in time is stamped automatically.";
        // 
        // btnOverride
        // 
        btnOverride.Location = new Point(16, 284);
        btnOverride.Name = "btnOverride";
        btnOverride.Size = new Size(150, 32);
        btnOverride.TabIndex = 5;
        btnOverride.Text = "Admin override...";
        btnOverride.Click += btnOverride_Click;
        // 
        // btnClose
        // 
        btnClose.DialogResult = DialogResult.Cancel;
        btnClose.Location = new Point(318, 284);
        btnClose.Name = "btnClose";
        btnClose.Size = new Size(90, 32);
        btnClose.TabIndex = 6;
        btnClose.Text = "Close";
        // 
        // btnCheckIn
        // 
        btnCheckIn.Location = new Point(414, 284);
        btnCheckIn.Name = "btnCheckIn";
        btnCheckIn.Size = new Size(130, 32);
        btnCheckIn.TabIndex = 7;
        btnCheckIn.Text = "Record check-in";
        btnCheckIn.Click += btnCheckIn_Click;
        // 
        // CheckInForm
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(560, 330);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Check in athlete";
        BackColor = Color.White;
        AcceptButton = btnCheckIn;
        CancelButton = btnClose;
        Controls.Add(lblAthlete);
        Controls.Add(cboAthlete);
        Controls.Add(pnlOutcome);
        Controls.Add(lblResult);
        Controls.Add(lblRule);
        Controls.Add(btnOverride);
        Controls.Add(btnClose);
        Controls.Add(btnCheckIn);
        Name = "CheckInForm";
        pnlOutcome.ResumeLayout(false);
        pnlOutcome.PerformLayout();
        pnlAccent.ResumeLayout(false);
        pnlAccent.PerformLayout();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Label lblAthlete;
    private ComboBox cboAthlete;
    private Panel pnlOutcome;
    private Panel pnlAccent;
    private Label lblVerdict;
    private Label lblDetails;
    private Label lblResult;
    private Label lblRule;
    private Button btnOverride;
    private Button btnClose;
    private Button btnCheckIn;
}
