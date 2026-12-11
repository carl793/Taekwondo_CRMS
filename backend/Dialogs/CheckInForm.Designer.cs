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
        btnScan = new Button();
        portrait = new NTA_CRMS.UI.Camera.AthletePortrait();
        camera = new NTA_CRMS.UI.Camera.CameraView();
        lblScan = new Label();
        pnlOutcome = new Panel();
        pnlAccent = new Panel();
        lblVerdict = new Label();
        lblDetails = new Label();
        lblResult = new Label();
        btnHelp = new Button();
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
        cboAthlete.Size = new Size(384, 23);
        cboAthlete.TabIndex = 1;
        cboAthlete.SelectedIndexChanged += cboAthlete_SelectedIndexChanged;
        cboAthlete.Leave += cboAthlete_SelectedIndexChanged;
        //
        // btnScan
        //
        btnScan.Location = new Point(410, 30);
        btnScan.Name = "btnScan";
        btnScan.Size = new Size(134, 32);
        btnScan.TabIndex = 8;
        btnScan.Text = "Scan QR code";
        btnScan.Click += btnScan_Click;
        // 
        // pnlOutcome
        // 
        pnlOutcome.Controls.Add(pnlAccent);
        pnlOutcome.Controls.Add(portrait);
        pnlOutcome.Controls.Add(lblVerdict);
        pnlOutcome.Controls.Add(lblDetails);
        pnlOutcome.BackColor = Color.FromArgb(244, 246, 246);
        pnlOutcome.Location = new Point(16, 74);
        pnlOutcome.Name = "pnlOutcome";
        pnlOutcome.Size = new Size(528, 124);
        pnlOutcome.TabIndex = 2;
        // 
        // pnlAccent
        // 
        pnlAccent.Dock = DockStyle.Left;
        pnlAccent.BackColor = Color.FromArgb(98, 112, 120);
        pnlAccent.Location = new Point(0, 0);
        pnlAccent.Name = "pnlAccent";
        pnlAccent.Size = new Size(5, 124);
        pnlAccent.TabIndex = 0;
        //
        // portrait
        //
        portrait.Location = new Point(16, 14);
        portrait.Name = "portrait";
        portrait.Size = new Size(96, 96);
        portrait.TabIndex = 3;
        // 
        // lblVerdict
        // 
        lblVerdict.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        lblVerdict.Location = new Point(124, 12);
        lblVerdict.Name = "lblVerdict";
        lblVerdict.Size = new Size(392, 40);
        lblVerdict.TabIndex = 1;
        lblVerdict.Text = "Select an athlete to see the system evaluation.";
        // 
        // lblDetails
        // 
        lblDetails.Location = new Point(124, 54);
        lblDetails.Name = "lblDetails";
        lblDetails.Size = new Size(392, 66);
        lblDetails.TabIndex = 2;
        lblDetails.Text = "";
        // 
        // lblResult
        // 
        lblResult.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        lblResult.Location = new Point(16, 206);
        lblResult.Name = "lblResult";
        lblResult.Size = new Size(528, 58);
        lblResult.TabIndex = 3;
        lblResult.Text = "";
        // 
        // btnHelp
        // 
        btnHelp.Location = new Point(16, 273);
        btnHelp.Name = "btnHelp";
        btnHelp.Size = new Size(34, 34);
        btnHelp.TabIndex = 4;
        btnHelp.Text = "?";
        // 
        // btnOverride
        // 
        btnOverride.Location = new Point(56, 274);
        btnOverride.Name = "btnOverride";
        btnOverride.Size = new Size(150, 32);
        btnOverride.TabIndex = 5;
        btnOverride.Text = "Admin override...";
        btnOverride.Click += btnOverride_Click;
        // 
        // btnClose
        // 
        btnClose.DialogResult = DialogResult.Cancel;
        btnClose.Location = new Point(318, 274);
        btnClose.Name = "btnClose";
        btnClose.Size = new Size(90, 32);
        btnClose.TabIndex = 6;
        btnClose.Text = "Close";
        // 
        // btnCheckIn
        // 
        btnCheckIn.Location = new Point(414, 274);
        btnCheckIn.Name = "btnCheckIn";
        btnCheckIn.Size = new Size(130, 32);
        btnCheckIn.TabIndex = 7;
        btnCheckIn.Text = "Record check-in";
        btnCheckIn.Click += btnCheckIn_Click;
        //
        // camera
        //
        camera.Location = new Point(568, 34);
        camera.Name = "camera";
        camera.ScanCodes = true;
        camera.Size = new Size(320, 240);
        camera.TabIndex = 9;
        camera.Visible = false;
        //
        // lblScan
        //
        lblScan.Location = new Point(568, 280);
        lblScan.Name = "lblScan";
        lblScan.Size = new Size(320, 30);
        lblScan.TabIndex = 10;
        lblScan.Text = "Hold the athlete's QR code up to the camera.";
        lblScan.Visible = false;
        // 
        // CheckInForm
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(560, 320);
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
        Controls.Add(btnScan);
        Controls.Add(camera);
        Controls.Add(lblScan);
        Controls.Add(pnlOutcome);
        Controls.Add(lblResult);
        Controls.Add(btnHelp);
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
    private Button btnScan;
    private NTA_CRMS.UI.Camera.AthletePortrait portrait;
    private NTA_CRMS.UI.Camera.CameraView camera;
    private Label lblScan;
    private Panel pnlOutcome;
    private Panel pnlAccent;
    private Label lblVerdict;
    private Label lblDetails;
    private Label lblResult;
    private Button btnHelp;
    private Button btnOverride;
    private Button btnClose;
    private Button btnCheckIn;
}
