namespace NTA_CRMS.Views.Dashboard;

partial class DashboardTab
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

    #region Component Designer generated code

    private void InitializeComponent()
    {
        pnlRecent = new Panel();
        grid = new DataGridView();
        pnlRecentHeader = new Panel();
        lblRecent = new Label();
        lblRecentHint = new Label();
        btnLeads = new Button();
        btnAttendance = new Button();
        btnRefresh = new Button();
        pnlGap = new Panel();
        flpCards = new FlowLayoutPanel();
        ((System.ComponentModel.ISupportInitialize)grid).BeginInit();
        pnlRecent.SuspendLayout();
        pnlRecentHeader.SuspendLayout();
        pnlGap.SuspendLayout();
        flpCards.SuspendLayout();
        SuspendLayout();
        // 
        // pnlRecent
        // 
        pnlRecent.Controls.Add(grid);
        pnlRecent.Controls.Add(pnlRecentHeader);
        pnlRecent.Dock = DockStyle.Fill;
        pnlRecent.BackColor = Color.White;
        pnlRecent.BorderStyle = BorderStyle.FixedSingle;
        pnlRecent.Padding = new Padding(16, 12, 16, 8);
        pnlRecent.Location = new Point(0, 144);
        pnlRecent.Name = "pnlRecent";
        pnlRecent.Size = new Size(1080, 416);
        pnlRecent.TabIndex = 0;
        // 
        // grid
        // 
        grid.Dock = DockStyle.Fill;
        grid.Location = new Point(16, 56);
        grid.Name = "grid";
        grid.Size = new Size(1046, 340);
        grid.TabIndex = 0;
        // 
        // pnlRecentHeader
        // 
        pnlRecentHeader.Controls.Add(lblRecent);
        pnlRecentHeader.Controls.Add(lblRecentHint);
        pnlRecentHeader.Controls.Add(btnLeads);
        pnlRecentHeader.Controls.Add(btnAttendance);
        pnlRecentHeader.Controls.Add(btnRefresh);
        pnlRecentHeader.Dock = DockStyle.Top;
        pnlRecentHeader.Location = new Point(16, 12);
        pnlRecentHeader.Name = "pnlRecentHeader";
        pnlRecentHeader.Size = new Size(1046, 44);
        pnlRecentHeader.TabIndex = 1;
        // 
        // lblRecent
        // 
        lblRecent.AutoSize = true;
        lblRecent.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
        lblRecent.Location = new Point(0, 6);
        lblRecent.Name = "lblRecent";
        lblRecent.TabIndex = 0;
        lblRecent.Text = "Recent check-ins";
        // 
        // lblRecentHint
        // 
        lblRecentHint.AutoSize = true;
        lblRecentHint.ForeColor = Color.FromArgb(98, 112, 120);
        lblRecentHint.Location = new Point(170, 10);
        lblRecentHint.Name = "lblRecentHint";
        lblRecentHint.TabIndex = 1;
        lblRecentHint.Text = "";
        // 
        // btnLeads
        // 
        btnLeads.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnLeads.Location = new Point(600, 4);
        btnLeads.Name = "btnLeads";
        btnLeads.Size = new Size(150, 30);
        btnLeads.TabIndex = 2;
        btnLeads.Text = "Leads && inquiries";
        btnLeads.Click += btnLeads_Click;
        // 
        // btnAttendance
        // 
        btnAttendance.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnAttendance.Location = new Point(760, 4);
        btnAttendance.Name = "btnAttendance";
        btnAttendance.Size = new Size(140, 30);
        btnAttendance.TabIndex = 3;
        btnAttendance.Text = "Open attendance";
        btnAttendance.Click += btnAttendance_Click;
        // 
        // btnRefresh
        // 
        btnRefresh.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnRefresh.Location = new Point(910, 4);
        btnRefresh.Name = "btnRefresh";
        btnRefresh.Size = new Size(130, 30);
        btnRefresh.TabIndex = 4;
        btnRefresh.Text = "Refresh";
        btnRefresh.Click += btnRefresh_Click;
        // 
        // pnlGap
        // 
        pnlGap.Dock = DockStyle.Top;
        pnlGap.Location = new Point(0, 132);
        pnlGap.Name = "pnlGap";
        pnlGap.Size = new Size(1080, 12);
        pnlGap.TabIndex = 1;
        // 
        // flpCards
        // 
        flpCards.Dock = DockStyle.Top;
        flpCards.WrapContents = false;
        flpCards.Location = new Point(0, 0);
        flpCards.Name = "flpCards";
        flpCards.Size = new Size(1080, 132);
        flpCards.TabIndex = 2;
        // 
        // DashboardTab
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        Size = new Size(1080, 560);
        Controls.Add(pnlRecent);
        Controls.Add(pnlGap);
        Controls.Add(flpCards);
        Name = "DashboardTab";
        ((System.ComponentModel.ISupportInitialize)grid).EndInit();
        pnlRecent.ResumeLayout(false);
        pnlRecent.PerformLayout();
        pnlRecentHeader.ResumeLayout(false);
        pnlRecentHeader.PerformLayout();
        pnlGap.ResumeLayout(false);
        pnlGap.PerformLayout();
        flpCards.ResumeLayout(false);
        flpCards.PerformLayout();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Panel pnlRecent;
    private DataGridView grid;
    private Panel pnlRecentHeader;
    private Label lblRecent;
    private Label lblRecentHint;
    private Button btnLeads;
    private Button btnAttendance;
    private Button btnRefresh;
    private Panel pnlGap;
    private FlowLayoutPanel flpCards;
}
