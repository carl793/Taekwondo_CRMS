namespace NTA_CRMS;

partial class MainForm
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
        pnlTop = new Panel();
        btnLogout = new Button();
        lblSync = new Label();
        btnSync = new Button();
        lblUser = new Label();
        lblAppName = new Label();
        lblMark = new Label();
        pnlSidebar = new Panel();
        btnNavDashboard = new Button();
        btnNavLeads = new Button();
        btnNavAthletes = new Button();
        btnNavPayments = new Button();
        btnNavDevelopment = new Button();
        btnNavBusiness = new Button();
        btnNavReports = new Button();
        lblCaptionOverview = new Label();
        lblCaptionOps = new Label();
        lblCaptionManage = new Label();
        lblLicence = new Label();
        pnlContent = new Panel();
        pnlTop.SuspendLayout();
        pnlSidebar.SuspendLayout();
        SuspendLayout();
        //
        // pnlTop
        //
        pnlTop.Controls.Add(lblSync);
        pnlTop.Controls.Add(btnSync);
        pnlTop.Controls.Add(btnLogout);
        pnlTop.Controls.Add(lblUser);
        pnlTop.Controls.Add(lblAppName);
        pnlTop.Controls.Add(lblMark);
        pnlTop.Dock = DockStyle.Top;
        pnlTop.Location = new Point(0, 0);
        pnlTop.Name = "pnlTop";
        pnlTop.Size = new Size(1360, 58);
        pnlTop.TabIndex = 2;
        //
        // btnLogout
        //
        btnLogout.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnLogout.Location = new Point(1262, 14);
        btnLogout.Name = "btnLogout";
        btnLogout.Size = new Size(84, 30);
        btnLogout.TabIndex = 3;
        btnLogout.Text = "Log out";
        btnLogout.Click += btnLogout_Click;
        //
        // lblSync
        //
        lblSync.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        lblSync.ForeColor = Color.FromArgb(148, 171, 177);
        lblSync.Location = new Point(816, 14);
        lblSync.Name = "lblSync";
        lblSync.Size = new Size(296, 30);
        lblSync.TabIndex = 4;
        lblSync.Text = "Cloud backup: checking...";
        lblSync.TextAlign = ContentAlignment.MiddleRight;
        //
        // btnSync
        //
        btnSync.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnSync.Location = new Point(1120, 14);
        btnSync.Name = "btnSync";
        btnSync.Size = new Size(134, 30);
        btnSync.TabIndex = 5;
        btnSync.Text = "Sync to cloud";
        btnSync.Click += btnSync_Click;
        //
        // lblUser
        //
        lblUser.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        lblUser.ForeColor = Color.FromArgb(214, 225, 226);
        lblUser.Location = new Point(380, 14);
        lblUser.Name = "lblUser";
        lblUser.Size = new Size(430, 30);
        lblUser.TabIndex = 2;
        lblUser.Text = "Logged in as";
        lblUser.TextAlign = ContentAlignment.MiddleRight;
        //
        // lblAppName
        //
        lblAppName.AutoSize = true;
        lblAppName.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
        lblAppName.ForeColor = Color.White;
        lblAppName.Location = new Point(62, 17);
        lblAppName.Name = "lblAppName";
        lblAppName.Size = new Size(156, 21);
        lblAppName.TabIndex = 1;
        lblAppName.Text = "NTA Athlete CRMS";
        //
        // lblMark
        //
        lblMark.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
        lblMark.Location = new Point(18, 12);
        lblMark.Name = "lblMark";
        lblMark.Size = new Size(34, 34);
        lblMark.TabIndex = 0;
        lblMark.Text = "NTA";
        lblMark.TextAlign = ContentAlignment.MiddleCenter;
        //
        // pnlSidebar
        //
        pnlSidebar.Controls.Add(lblLicence);
        pnlSidebar.Controls.Add(btnNavReports);
        pnlSidebar.Controls.Add(btnNavBusiness);
        pnlSidebar.Controls.Add(btnNavDevelopment);
        pnlSidebar.Controls.Add(btnNavPayments);
        pnlSidebar.Controls.Add(btnNavAthletes);
        pnlSidebar.Controls.Add(btnNavLeads);
        pnlSidebar.Controls.Add(btnNavDashboard);
        pnlSidebar.Controls.Add(lblCaptionManage);
        pnlSidebar.Controls.Add(lblCaptionOps);
        pnlSidebar.Controls.Add(lblCaptionOverview);
        pnlSidebar.Dock = DockStyle.Left;
        pnlSidebar.Location = new Point(0, 58);
        pnlSidebar.Name = "pnlSidebar";
        pnlSidebar.Size = new Size(220, 702);
        pnlSidebar.TabIndex = 1;
        //
        // lblCaptionOverview
        //
        lblCaptionOverview.AutoSize = true;
        lblCaptionOverview.Font = new Font("Segoe UI", 7.5F, FontStyle.Bold);
        lblCaptionOverview.Location = new Point(20, 18);
        lblCaptionOverview.Name = "lblCaptionOverview";
        lblCaptionOverview.Size = new Size(64, 12);
        lblCaptionOverview.TabIndex = 0;
        lblCaptionOverview.Text = "OVERVIEW";
        //
        // lblCaptionOps
        //
        lblCaptionOps.AutoSize = true;
        lblCaptionOps.Font = new Font("Segoe UI", 7.5F, FontStyle.Bold);
        lblCaptionOps.Location = new Point(20, 92);
        lblCaptionOps.Name = "lblCaptionOps";
        lblCaptionOps.Size = new Size(110, 12);
        lblCaptionOps.TabIndex = 1;
        lblCaptionOps.Text = "CLUB OPERATIONS";
        //
        // lblCaptionManage
        //
        lblCaptionManage.AutoSize = true;
        lblCaptionManage.Font = new Font("Segoe UI", 7.5F, FontStyle.Bold);
        lblCaptionManage.Location = new Point(20, 250);
        lblCaptionManage.Name = "lblCaptionManage";
        lblCaptionManage.Size = new Size(78, 12);
        lblCaptionManage.TabIndex = 2;
        lblCaptionManage.Text = "MANAGEMENT";
        //
        // btnNavDashboard
        //
        btnNavDashboard.FlatStyle = FlatStyle.Flat;
        btnNavDashboard.Location = new Point(10, 38);
        btnNavDashboard.Name = "btnNavDashboard";
        btnNavDashboard.Padding = new Padding(8, 0, 0, 0);
        btnNavDashboard.Size = new Size(200, 38);
        btnNavDashboard.TabIndex = 3;
        btnNavDashboard.Text = "Dashboard";
        btnNavDashboard.TextAlign = ContentAlignment.MiddleLeft;
        //
        // btnNavLeads
        //
        btnNavLeads.FlatStyle = FlatStyle.Flat;
        btnNavLeads.Location = new Point(10, 112);
        btnNavLeads.Name = "btnNavLeads";
        btnNavLeads.Padding = new Padding(8, 0, 0, 0);
        btnNavLeads.Size = new Size(200, 38);
        btnNavLeads.TabIndex = 4;
        btnNavLeads.Text = "Leads && Inquiries";
        btnNavLeads.TextAlign = ContentAlignment.MiddleLeft;
        //
        // btnNavAthletes
        //
        btnNavAthletes.FlatStyle = FlatStyle.Flat;
        btnNavAthletes.Location = new Point(10, 154);
        btnNavAthletes.Name = "btnNavAthletes";
        btnNavAthletes.Padding = new Padding(8, 0, 0, 0);
        btnNavAthletes.Size = new Size(200, 38);
        btnNavAthletes.TabIndex = 5;
        btnNavAthletes.Text = "Athletes";
        btnNavAthletes.TextAlign = ContentAlignment.MiddleLeft;
        //
        // btnNavPayments
        //
        btnNavPayments.FlatStyle = FlatStyle.Flat;
        btnNavPayments.Location = new Point(10, 196);
        btnNavPayments.Name = "btnNavPayments";
        btnNavPayments.Padding = new Padding(8, 0, 0, 0);
        btnNavPayments.Size = new Size(200, 38);
        btnNavPayments.TabIndex = 6;
        btnNavPayments.Text = "Payments && Feedback";
        btnNavPayments.TextAlign = ContentAlignment.MiddleLeft;
        //
        // btnNavDevelopment
        //
        btnNavDevelopment.FlatStyle = FlatStyle.Flat;
        btnNavDevelopment.Location = new Point(10, 270);
        btnNavDevelopment.Name = "btnNavDevelopment";
        btnNavDevelopment.Padding = new Padding(8, 0, 0, 0);
        btnNavDevelopment.Size = new Size(200, 38);
        btnNavDevelopment.TabIndex = 7;
        btnNavDevelopment.Text = "Development && Retention";
        btnNavDevelopment.TextAlign = ContentAlignment.MiddleLeft;
        //
        // btnNavBusiness
        //
        btnNavBusiness.FlatStyle = FlatStyle.Flat;
        btnNavBusiness.Location = new Point(10, 312);
        btnNavBusiness.Name = "btnNavBusiness";
        btnNavBusiness.Padding = new Padding(8, 0, 0, 0);
        btnNavBusiness.Size = new Size(200, 38);
        btnNavBusiness.TabIndex = 8;
        btnNavBusiness.Text = "Business Management";
        btnNavBusiness.TextAlign = ContentAlignment.MiddleLeft;
        //
        // btnNavReports
        //
        btnNavReports.FlatStyle = FlatStyle.Flat;
        btnNavReports.Location = new Point(10, 354);
        btnNavReports.Name = "btnNavReports";
        btnNavReports.Padding = new Padding(8, 0, 0, 0);
        btnNavReports.Size = new Size(200, 38);
        btnNavReports.TabIndex = 9;
        btnNavReports.Text = "Reports";
        btnNavReports.TextAlign = ContentAlignment.MiddleLeft;
        //
        // lblLicence
        //
        lblLicence.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        lblLicence.Location = new Point(14, 600);
        lblLicence.Name = "lblLicence";
        lblLicence.Size = new Size(196, 92);
        lblLicence.TabIndex = 10;
        lblLicence.Text = "Licence";
        //
        // pnlContent
        //
        pnlContent.Dock = DockStyle.Fill;
        pnlContent.Location = new Point(220, 58);
        pnlContent.Name = "pnlContent";
        pnlContent.Padding = new Padding(18, 12, 18, 14);
        pnlContent.Size = new Size(1140, 702);
        pnlContent.TabIndex = 0;
        //
        // MainForm
        //
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(1360, 760);
        Controls.Add(pnlContent);
        Controls.Add(pnlSidebar);
        Controls.Add(pnlTop);
        MinimumSize = new Size(1180, 700);
        Name = "MainForm";
        StartPosition = FormStartPosition.CenterScreen;
        Text = "NTA Athlete CRMS";
        WindowState = FormWindowState.Maximized;
        pnlTop.ResumeLayout(false);
        pnlTop.PerformLayout();
        pnlSidebar.ResumeLayout(false);
        pnlSidebar.PerformLayout();
        ResumeLayout(false);
    }

    #endregion

    private Panel pnlTop;
    private Label lblMark;
    private Label lblAppName;
    private Label lblUser;
    private Button btnLogout;
    private Label lblSync;
    private Button btnSync;
    private Panel pnlSidebar;
    private Label lblCaptionOverview;
    private Label lblCaptionOps;
    private Label lblCaptionManage;
    private Button btnNavDashboard;
    private Button btnNavLeads;
    private Button btnNavAthletes;
    private Button btnNavPayments;
    private Button btnNavDevelopment;
    private Button btnNavBusiness;
    private Button btnNavReports;
    private Label lblLicence;
    private Panel pnlContent;
}
