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
        pnlActions = new Panel();
        lblDate = new Label();
        btnRefresh = new Button();
        btnCheckIn = new Button();
        btnEnroll = new Button();
        btnAddLead = new Button();
        btnTakePayment = new Button();
        lblToday = new Label();
        tblToday = new TableLayoutPanel();
        lblFollowUp = new Label();
        tblFollowUp = new TableLayoutPanel();
        tblBottom = new TableLayoutPanel();
        pnlRecent = new Panel();
        grid = new DataGridView();
        pnlRecentHeader = new Panel();
        lblRecent = new Label();
        lblRecentHint = new Label();
        pnlAttention = new Panel();
        flpAttention = new FlowLayoutPanel();
        lblAllClear = new Label();
        lblAttention = new Label();
        pnlActions.SuspendLayout();
        tblBottom.SuspendLayout();
        pnlRecent.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)grid).BeginInit();
        pnlRecentHeader.SuspendLayout();
        pnlAttention.SuspendLayout();
        SuspendLayout();
        //
        // pnlActions
        //
        pnlActions.Controls.Add(lblDate);
        pnlActions.Controls.Add(btnRefresh);
        pnlActions.Controls.Add(btnCheckIn);
        pnlActions.Controls.Add(btnEnroll);
        pnlActions.Controls.Add(btnAddLead);
        pnlActions.Controls.Add(btnTakePayment);
        pnlActions.Dock = DockStyle.Top;
        pnlActions.Location = new Point(0, 0);
        pnlActions.Name = "pnlActions";
        pnlActions.Size = new Size(1080, 84);
        pnlActions.TabIndex = 0;
        //
        // lblDate
        //
        lblDate.AutoSize = true;
        lblDate.Font = new Font("Segoe UI", 7.5F, FontStyle.Bold);
        lblDate.Location = new Point(4, 12);
        lblDate.Name = "lblDate";
        lblDate.Size = new Size(120, 12);
        lblDate.TabIndex = 0;
        lblDate.Text = "Sunday, Nov 29, 2026";
        //
        // btnRefresh
        //
        btnRefresh.Location = new Point(134, 4);
        btnRefresh.Name = "btnRefresh";
        btnRefresh.Size = new Size(28, 28);
        btnRefresh.TabIndex = 1;
        btnRefresh.Text = "Refresh";
        btnRefresh.Click += btnRefresh_Click;
        //
        // btnCheckIn
        //
        btnCheckIn.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnCheckIn.Location = new Point(744, 4);
        btnCheckIn.Name = "btnCheckIn";
        btnCheckIn.Size = new Size(84, 76);
        btnCheckIn.TabIndex = 2;
        btnCheckIn.Text = "Check in";
        //
        // btnEnroll
        //
        btnEnroll.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnEnroll.Location = new Point(828, 4);
        btnEnroll.Name = "btnEnroll";
        btnEnroll.Size = new Size(84, 76);
        btnEnroll.TabIndex = 3;
        btnEnroll.Text = "Enroll";
        //
        // btnAddLead
        //
        btnAddLead.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnAddLead.Location = new Point(912, 4);
        btnAddLead.Name = "btnAddLead";
        btnAddLead.Size = new Size(84, 76);
        btnAddLead.TabIndex = 4;
        btnAddLead.Text = "Add lead";
        //
        // btnTakePayment
        //
        btnTakePayment.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnTakePayment.Location = new Point(996, 4);
        btnTakePayment.Name = "btnTakePayment";
        btnTakePayment.Size = new Size(84, 76);
        btnTakePayment.TabIndex = 5;
        btnTakePayment.Text = "Take payment";
        //
        // lblToday
        //
        lblToday.Dock = DockStyle.Top;
        lblToday.Font = new Font("Segoe UI", 7.5F, FontStyle.Bold);
        lblToday.Location = new Point(0, 84);
        lblToday.Name = "lblToday";
        lblToday.Padding = new Padding(4, 0, 0, 0);
        lblToday.Size = new Size(1080, 24);
        lblToday.TabIndex = 1;
        lblToday.Text = "Today at the club";
        lblToday.TextAlign = ContentAlignment.MiddleLeft;
        //
        // tblToday
        //
        tblToday.ColumnCount = 4;
        tblToday.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
        tblToday.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
        tblToday.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
        tblToday.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
        tblToday.Dock = DockStyle.Top;
        tblToday.Location = new Point(0, 108);
        tblToday.Name = "tblToday";
        tblToday.Padding = new Padding(0, 4, 0, 14);
        tblToday.RowCount = 1;
        tblToday.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        tblToday.Size = new Size(1080, 126);
        tblToday.TabIndex = 2;
        //
        // lblFollowUp
        //
        lblFollowUp.Dock = DockStyle.Top;
        lblFollowUp.Font = new Font("Segoe UI", 7.5F, FontStyle.Bold);
        lblFollowUp.Location = new Point(0, 234);
        lblFollowUp.Name = "lblFollowUp";
        lblFollowUp.Padding = new Padding(4, 0, 0, 0);
        lblFollowUp.Size = new Size(1080, 24);
        lblFollowUp.TabIndex = 3;
        lblFollowUp.Text = "Follow up";
        lblFollowUp.TextAlign = ContentAlignment.MiddleLeft;
        //
        // tblFollowUp
        //
        tblFollowUp.ColumnCount = 4;
        tblFollowUp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
        tblFollowUp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
        tblFollowUp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
        tblFollowUp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
        tblFollowUp.Dock = DockStyle.Top;
        tblFollowUp.Location = new Point(0, 258);
        tblFollowUp.Name = "tblFollowUp";
        tblFollowUp.Padding = new Padding(0, 4, 0, 14);
        tblFollowUp.RowCount = 1;
        tblFollowUp.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        tblFollowUp.Size = new Size(1080, 126);
        tblFollowUp.TabIndex = 4;
        //
        // tblBottom
        //
        tblBottom.ColumnCount = 2;
        tblBottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 56F));
        tblBottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 44F));
        tblBottom.Controls.Add(pnlRecent, 0, 0);
        tblBottom.Controls.Add(pnlAttention, 1, 0);
        tblBottom.Dock = DockStyle.Fill;
        tblBottom.Location = new Point(0, 384);
        tblBottom.Name = "tblBottom";
        tblBottom.Padding = new Padding(0, 6, 0, 4);
        tblBottom.RowCount = 1;
        tblBottom.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        tblBottom.Size = new Size(1080, 256);
        tblBottom.TabIndex = 5;
        //
        // pnlRecent
        //
        pnlRecent.BorderStyle = BorderStyle.FixedSingle;
        pnlRecent.Controls.Add(grid);
        pnlRecent.Controls.Add(pnlRecentHeader);
        pnlRecent.Dock = DockStyle.Fill;
        pnlRecent.Location = new Point(0, 6);
        pnlRecent.Margin = new Padding(0, 0, 12, 0);
        pnlRecent.Name = "pnlRecent";
        pnlRecent.Padding = new Padding(18, 12, 18, 10);
        pnlRecent.Size = new Size(592, 246);
        pnlRecent.TabIndex = 0;
        //
        // grid
        //
        grid.Dock = DockStyle.Fill;
        grid.Location = new Point(18, 52);
        grid.Name = "grid";
        grid.Size = new Size(554, 182);
        grid.TabIndex = 0;
        //
        // pnlRecentHeader
        //
        pnlRecentHeader.Controls.Add(lblRecent);
        pnlRecentHeader.Controls.Add(lblRecentHint);
        pnlRecentHeader.Dock = DockStyle.Top;
        pnlRecentHeader.Location = new Point(18, 12);
        pnlRecentHeader.Name = "pnlRecentHeader";
        pnlRecentHeader.Size = new Size(554, 40);
        pnlRecentHeader.TabIndex = 1;
        //
        // lblRecent
        //
        lblRecent.AutoSize = true;
        lblRecent.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
        lblRecent.Location = new Point(0, 4);
        lblRecent.Name = "lblRecent";
        lblRecent.Size = new Size(133, 21);
        lblRecent.TabIndex = 0;
        lblRecent.Text = "Recent check-ins";
        //
        // lblRecentHint
        //
        lblRecentHint.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        lblRecentHint.AutoSize = true;
        lblRecentHint.BorderStyle = BorderStyle.FixedSingle;
        lblRecentHint.Location = new Point(482, 6);
        lblRecentHint.Name = "lblRecentHint";
        lblRecentHint.Padding = new Padding(8, 3, 8, 3);
        lblRecentHint.Size = new Size(72, 23);
        lblRecentHint.TabIndex = 1;
        lblRecentHint.Text = "Latest 12";
        //
        // pnlAttention
        //
        pnlAttention.BorderStyle = BorderStyle.FixedSingle;
        pnlAttention.Controls.Add(flpAttention);
        pnlAttention.Controls.Add(lblAllClear);
        pnlAttention.Controls.Add(lblAttention);
        pnlAttention.Dock = DockStyle.Fill;
        pnlAttention.Location = new Point(616, 6);
        pnlAttention.Margin = new Padding(12, 0, 0, 0);
        pnlAttention.Name = "pnlAttention";
        pnlAttention.Padding = new Padding(18, 12, 18, 10);
        pnlAttention.Size = new Size(464, 246);
        pnlAttention.TabIndex = 1;
        //
        // flpAttention
        //
        flpAttention.AutoScroll = true;
        flpAttention.Dock = DockStyle.Fill;
        flpAttention.FlowDirection = FlowDirection.TopDown;
        flpAttention.Location = new Point(18, 74);
        flpAttention.Name = "flpAttention";
        flpAttention.Size = new Size(426, 160);
        flpAttention.TabIndex = 2;
        flpAttention.WrapContents = false;
        //
        // lblAllClear
        //
        lblAllClear.Dock = DockStyle.Top;
        lblAllClear.ForeColor = Color.FromArgb(98, 112, 120);
        lblAllClear.Location = new Point(18, 52);
        lblAllClear.Name = "lblAllClear";
        lblAllClear.Size = new Size(426, 22);
        lblAllClear.TabIndex = 1;
        lblAllClear.Text = "Nothing is waiting right now.";
        lblAllClear.Visible = false;
        //
        // lblAttention
        //
        lblAttention.Dock = DockStyle.Top;
        lblAttention.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
        lblAttention.Location = new Point(18, 12);
        lblAttention.Name = "lblAttention";
        lblAttention.Size = new Size(426, 40);
        lblAttention.TabIndex = 0;
        lblAttention.Text = "Needs attention";
        //
        // DashboardTab
        //
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        Controls.Add(tblBottom);
        Controls.Add(tblFollowUp);
        Controls.Add(lblFollowUp);
        Controls.Add(tblToday);
        Controls.Add(lblToday);
        Controls.Add(pnlActions);
        Name = "DashboardTab";
        Size = new Size(1080, 640);
        pnlActions.ResumeLayout(false);
        pnlActions.PerformLayout();
        tblBottom.ResumeLayout(false);
        pnlRecent.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)grid).EndInit();
        pnlRecentHeader.ResumeLayout(false);
        pnlRecentHeader.PerformLayout();
        pnlAttention.ResumeLayout(false);
        ResumeLayout(false);
    }

    #endregion

    private Panel pnlActions;
    private Label lblDate;
    private Button btnRefresh;
    private Button btnCheckIn;
    private Button btnEnroll;
    private Button btnAddLead;
    private Button btnTakePayment;
    private Label lblToday;
    private TableLayoutPanel tblToday;
    private Label lblFollowUp;
    private TableLayoutPanel tblFollowUp;
    private TableLayoutPanel tblBottom;
    private Panel pnlRecent;
    private DataGridView grid;
    private Panel pnlRecentHeader;
    private Label lblRecent;
    private Label lblRecentHint;
    private Panel pnlAttention;
    private FlowLayoutPanel flpAttention;
    private Label lblAllClear;
    private Label lblAttention;
}
