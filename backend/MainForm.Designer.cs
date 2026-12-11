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
        components = new System.ComponentModel.Container();
        pnlSidebar = new Panel();
        lblMark = new Label();
        lblAppName = new Label();
        lblAppTag = new Label();
        btnNavDashboard = new Button();
        btnNavLeads = new Button();
        btnNavAthletes = new Button();
        btnNavPayments = new Button();
        btnNavDevelopment = new Button();
        btnNavBusiness = new Button();
        btnNavReports = new Button();
        pnlUser = new Panel();
        pnlClub = new Panel();
        lblLicence = new Label();
        lblSync = new Label();
        pnlTop = new Panel();
        lblTitle = new Label();
        btnHelp = new Button();
        btnSync = new Button();
        lblAvatar = new Label();
        lblUser = new Label();
        lblRole = new Label();
        btnSettings = new Button();
        btnLogout = new Button();
        mnuSettings = new ContextMenuStrip(components);
        mnuSettingsTitle = new ToolStripMenuItem();
        mnuDarkMode = new ToolStripMenuItem();
        mnuLargerText = new ToolStripMenuItem();
        mnuNoAnimations = new ToolStripMenuItem();
        mnuSimpleLook = new ToolStripMenuItem();
        pnlContent = new Panel();
        pnlSidebar.SuspendLayout();
        pnlUser.SuspendLayout();
        pnlClub.SuspendLayout();
        pnlTop.SuspendLayout();
        mnuSettings.SuspendLayout();
        SuspendLayout();
        //
        // pnlSidebar
        //
        pnlSidebar.Controls.Add(pnlUser);
        pnlSidebar.Controls.Add(pnlClub);
        pnlSidebar.Controls.Add(btnNavReports);
        pnlSidebar.Controls.Add(btnNavBusiness);
        pnlSidebar.Controls.Add(btnNavDevelopment);
        pnlSidebar.Controls.Add(btnNavPayments);
        pnlSidebar.Controls.Add(btnNavAthletes);
        pnlSidebar.Controls.Add(btnNavLeads);
        pnlSidebar.Controls.Add(btnNavDashboard);
        pnlSidebar.Controls.Add(lblAppTag);
        pnlSidebar.Controls.Add(lblAppName);
        pnlSidebar.Controls.Add(lblMark);
        pnlSidebar.Dock = DockStyle.Left;
        pnlSidebar.Location = new Point(0, 0);
        pnlSidebar.Name = "pnlSidebar";
        pnlSidebar.Size = new Size(236, 760);
        pnlSidebar.TabIndex = 1;
        //
        // lblMark
        //
        lblMark.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
        lblMark.Location = new Point(16, 16);
        lblMark.Name = "lblMark";
        lblMark.Size = new Size(66, 48);
        lblMark.TabIndex = 0;
        lblMark.Text = "NTA";
        lblMark.TextAlign = ContentAlignment.MiddleCenter;
        //
        // lblAppName
        //
        lblAppName.AutoSize = true;
        lblAppName.Font = new Font("Segoe UI", 16F, FontStyle.Bold);
        lblAppName.Location = new Point(88, 14);
        lblAppName.Name = "lblAppName";
        lblAppName.Size = new Size(53, 30);
        lblAppName.TabIndex = 1;
        lblAppName.Text = "NTA";
        //
        // lblAppTag
        //
        lblAppTag.AutoSize = true;
        lblAppTag.Font = new Font("Segoe UI", 8.25F, FontStyle.Bold);
        lblAppTag.Location = new Point(90, 47);
        lblAppTag.Name = "lblAppTag";
        lblAppTag.Size = new Size(84, 13);
        lblAppTag.TabIndex = 2;
        lblAppTag.Text = "Athlete CRMS";
        //
        // btnNavDashboard
        //
        btnNavDashboard.FlatStyle = FlatStyle.Flat;
        btnNavDashboard.Location = new Point(16, 92);
        btnNavDashboard.Name = "btnNavDashboard";
        btnNavDashboard.Padding = new Padding(8, 0, 0, 0);
        btnNavDashboard.Size = new Size(204, 40);
        btnNavDashboard.TabIndex = 3;
        btnNavDashboard.Text = "Dashboard";
        btnNavDashboard.TextAlign = ContentAlignment.MiddleLeft;
        //
        // btnNavLeads
        //
        btnNavLeads.FlatStyle = FlatStyle.Flat;
        btnNavLeads.Location = new Point(16, 138);
        btnNavLeads.Name = "btnNavLeads";
        btnNavLeads.Padding = new Padding(8, 0, 0, 0);
        btnNavLeads.Size = new Size(204, 40);
        btnNavLeads.TabIndex = 4;
        btnNavLeads.Text = "Leads && Inquiries";
        btnNavLeads.TextAlign = ContentAlignment.MiddleLeft;
        //
        // btnNavAthletes
        //
        btnNavAthletes.FlatStyle = FlatStyle.Flat;
        btnNavAthletes.Location = new Point(16, 184);
        btnNavAthletes.Name = "btnNavAthletes";
        btnNavAthletes.Padding = new Padding(8, 0, 0, 0);
        btnNavAthletes.Size = new Size(204, 40);
        btnNavAthletes.TabIndex = 5;
        btnNavAthletes.Text = "Athletes";
        btnNavAthletes.TextAlign = ContentAlignment.MiddleLeft;
        //
        // btnNavPayments
        //
        btnNavPayments.FlatStyle = FlatStyle.Flat;
        btnNavPayments.Location = new Point(16, 230);
        btnNavPayments.Name = "btnNavPayments";
        btnNavPayments.Padding = new Padding(8, 0, 0, 0);
        btnNavPayments.Size = new Size(204, 40);
        btnNavPayments.TabIndex = 6;
        btnNavPayments.Text = "Payments && Feedback";
        btnNavPayments.TextAlign = ContentAlignment.MiddleLeft;
        //
        // btnNavDevelopment
        //
        btnNavDevelopment.FlatStyle = FlatStyle.Flat;
        btnNavDevelopment.Location = new Point(16, 276);
        btnNavDevelopment.Name = "btnNavDevelopment";
        btnNavDevelopment.Padding = new Padding(8, 0, 0, 0);
        btnNavDevelopment.Size = new Size(204, 40);
        btnNavDevelopment.TabIndex = 7;
        btnNavDevelopment.Text = "Development";
        btnNavDevelopment.TextAlign = ContentAlignment.MiddleLeft;
        //
        // btnNavBusiness
        //
        btnNavBusiness.FlatStyle = FlatStyle.Flat;
        btnNavBusiness.Location = new Point(16, 322);
        btnNavBusiness.Name = "btnNavBusiness";
        btnNavBusiness.Padding = new Padding(8, 0, 0, 0);
        btnNavBusiness.Size = new Size(204, 40);
        btnNavBusiness.TabIndex = 8;
        btnNavBusiness.Text = "Business";
        btnNavBusiness.TextAlign = ContentAlignment.MiddleLeft;
        //
        // btnNavReports
        //
        btnNavReports.FlatStyle = FlatStyle.Flat;
        btnNavReports.Location = new Point(16, 368);
        btnNavReports.Name = "btnNavReports";
        btnNavReports.Padding = new Padding(8, 0, 0, 0);
        btnNavReports.Size = new Size(204, 40);
        btnNavReports.TabIndex = 9;
        btnNavReports.Text = "Reports";
        btnNavReports.TextAlign = ContentAlignment.MiddleLeft;
        //
        // pnlUser
        //
        pnlUser.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        pnlUser.BorderStyle = BorderStyle.FixedSingle;
        pnlUser.Controls.Add(lblRole);
        pnlUser.Controls.Add(lblUser);
        pnlUser.Controls.Add(lblAvatar);
        pnlUser.Location = new Point(18, 514);
        pnlUser.Name = "pnlUser";
        pnlUser.Size = new Size(200, 62);
        pnlUser.TabIndex = 9;
        //
        // pnlClub
        //
        pnlClub.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        pnlClub.BorderStyle = BorderStyle.FixedSingle;
        pnlClub.Controls.Add(lblLicence);
        pnlClub.Controls.Add(lblSync);
        pnlClub.Location = new Point(18, 588);
        pnlClub.Name = "pnlClub";
        pnlClub.Padding = new Padding(14, 12, 12, 10);
        pnlClub.Size = new Size(200, 148);
        pnlClub.TabIndex = 10;
        //
        // lblLicence
        //
        lblLicence.Dock = DockStyle.Fill;
        lblLicence.Location = new Point(14, 12);
        lblLicence.Name = "lblLicence";
        lblLicence.Size = new Size(172, 88);
        lblLicence.TabIndex = 0;
        lblLicence.Text = "Licence";
        lblLicence.UseMnemonic = false;
        //
        // lblSync
        //
        lblSync.Dock = DockStyle.Bottom;
        lblSync.Location = new Point(14, 100);
        lblSync.Name = "lblSync";
        lblSync.Size = new Size(172, 36);
        lblSync.TabIndex = 1;
        lblSync.Text = "Cloud backup: checking...";
        lblSync.TextAlign = ContentAlignment.BottomLeft;
        //
        // pnlTop
        //
        pnlTop.Controls.Add(btnLogout);
        pnlTop.Controls.Add(btnSettings);
        pnlTop.Controls.Add(btnSync);
        pnlTop.Controls.Add(btnHelp);
        pnlTop.Controls.Add(lblTitle);
        pnlTop.Dock = DockStyle.Top;
        pnlTop.Location = new Point(236, 0);
        pnlTop.Name = "pnlTop";
        pnlTop.Size = new Size(1124, 78);
        pnlTop.TabIndex = 2;
        //
        // lblTitle
        //
        lblTitle.AutoSize = true;
        lblTitle.Font = new Font("Segoe UI", 20F, FontStyle.Bold);
        lblTitle.Location = new Point(10, 20);
        lblTitle.Name = "lblTitle";
        lblTitle.Size = new Size(147, 37);
        lblTitle.TabIndex = 0;
        lblTitle.Text = "Dashboard";
        lblTitle.UseMnemonic = false;
        //
        // btnHelp
        //
        btnHelp.Location = new Point(170, 23);
        btnHelp.Name = "btnHelp";
        btnHelp.Size = new Size(34, 34);
        btnHelp.TabIndex = 1;
        btnHelp.Text = "?";
        btnHelp.Click += btnHelp_Click;
        //
        // btnSync
        //
        btnSync.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnSync.Location = new Point(736, 21);
        btnSync.Name = "btnSync";
        btnSync.Size = new Size(192, 38);
        btnSync.TabIndex = 2;
        btnSync.Text = "Sync to cloud";
        btnSync.Click += btnSync_Click;
        //
        // lblAvatar
        //
        lblAvatar.Location = new Point(10, 12);
        lblAvatar.Name = "lblAvatar";
        lblAvatar.Size = new Size(36, 36);
        lblAvatar.TabIndex = 3;
        lblAvatar.Text = "AV";
        lblAvatar.TextAlign = ContentAlignment.MiddleCenter;
        //
        // lblUser
        //
        lblUser.AutoEllipsis = true;
        lblUser.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        lblUser.Location = new Point(54, 11);
        lblUser.Name = "lblUser";
        lblUser.Size = new Size(138, 19);
        lblUser.TabIndex = 4;
        lblUser.Text = "Name";
        lblUser.UseMnemonic = false;
        //
        // lblRole
        //
        lblRole.AutoEllipsis = true;
        lblRole.ForeColor = Color.FromArgb(98, 112, 120);
        lblRole.Location = new Point(54, 31);
        lblRole.Name = "lblRole";
        lblRole.Size = new Size(138, 18);
        lblRole.TabIndex = 5;
        lblRole.Text = "Role";
        //
        // btnSettings
        //
        btnSettings.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnSettings.Location = new Point(944, 21);
        btnSettings.Name = "btnSettings";
        btnSettings.Size = new Size(38, 38);
        btnSettings.TabIndex = 5;
        btnSettings.Click += btnSettings_Click;
        //
        // mnuSettings
        //
        mnuSettings.Items.AddRange(new ToolStripItem[] { mnuSettingsTitle, mnuDarkMode, mnuLargerText, mnuNoAnimations, mnuSimpleLook });
        mnuSettings.Name = "mnuSettings";
        mnuSettings.Size = new Size(260, 114);
        //
        // mnuSettingsTitle
        //
        mnuSettingsTitle.Enabled = false;
        mnuSettingsTitle.Name = "mnuSettingsTitle";
        mnuSettingsTitle.Size = new Size(259, 22);
        mnuSettingsTitle.Text = "Settings";
        //
        // mnuDarkMode
        //
        mnuDarkMode.CheckOnClick = true;
        mnuDarkMode.Name = "mnuDarkMode";
        mnuDarkMode.Size = new Size(259, 22);
        mnuDarkMode.Text = "Dark mode";
        //
        // mnuLargerText
        //
        mnuLargerText.Enabled = false;
        mnuLargerText.Name = "mnuLargerText";
        mnuLargerText.Size = new Size(259, 22);
        mnuLargerText.Text = "Larger text (coming later)";
        //
        // mnuNoAnimations
        //
        mnuNoAnimations.Enabled = false;
        mnuNoAnimations.Name = "mnuNoAnimations";
        mnuNoAnimations.Size = new Size(259, 22);
        mnuNoAnimations.Text = "Turn off animations (coming later)";
        //
        // mnuSimpleLook
        //
        mnuSimpleLook.Enabled = false;
        mnuSimpleLook.Name = "mnuSimpleLook";
        mnuSimpleLook.Size = new Size(259, 22);
        mnuSimpleLook.Text = "Simple look (coming later)";
        //
        // btnLogout
        //
        btnLogout.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnLogout.Location = new Point(1000, 22);
        btnLogout.Name = "btnLogout";
        btnLogout.Size = new Size(100, 36);
        btnLogout.TabIndex = 6;
        btnLogout.Text = "Log out";
        btnLogout.Click += btnLogout_Click;
        //
        // pnlContent
        //
        pnlContent.Dock = DockStyle.Fill;
        pnlContent.Location = new Point(236, 78);
        pnlContent.Name = "pnlContent";
        pnlContent.Padding = new Padding(12, 0, 24, 18);
        pnlContent.Size = new Size(1124, 682);
        pnlContent.TabIndex = 0;
        //
        // MainForm
        //
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(1360, 760);
        Controls.Add(pnlContent);
        Controls.Add(pnlTop);
        Controls.Add(pnlSidebar);
        MinimumSize = new Size(1180, 700);
        Name = "MainForm";
        StartPosition = FormStartPosition.CenterScreen;
        Text = "NTA Athlete CRMS";
        WindowState = FormWindowState.Maximized;
        pnlSidebar.ResumeLayout(false);
        pnlSidebar.PerformLayout();
        pnlUser.ResumeLayout(false);
        pnlClub.ResumeLayout(false);
        pnlTop.ResumeLayout(false);
        pnlTop.PerformLayout();
        mnuSettings.ResumeLayout(false);
        ResumeLayout(false);
    }

    #endregion

    private Panel pnlSidebar;
    private Label lblMark;
    private Label lblAppName;
    private Label lblAppTag;
    private Button btnNavDashboard;
    private Button btnNavLeads;
    private Button btnNavAthletes;
    private Button btnNavPayments;
    private Button btnNavDevelopment;
    private Button btnNavBusiness;
    private Button btnNavReports;
    private Panel pnlUser;
    private Panel pnlClub;
    private Label lblLicence;
    private Label lblSync;
    private Panel pnlTop;
    private Label lblTitle;
    private Button btnSettings;
    private ContextMenuStrip mnuSettings;
    private ToolStripMenuItem mnuSettingsTitle;
    private ToolStripMenuItem mnuDarkMode;
    private ToolStripMenuItem mnuLargerText;
    private ToolStripMenuItem mnuNoAnimations;
    private ToolStripMenuItem mnuSimpleLook;
    private Button btnHelp;
    private Button btnSync;
    private Label lblAvatar;
    private Label lblUser;
    private Label lblRole;
    private Button btnLogout;
    private Panel pnlContent;
}
