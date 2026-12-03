namespace NTA_CRMS.Views.Athletes;

partial class AttendanceTab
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
        pnlCard = new Panel();
        grid = new DataGridView();
        flpCards = new FlowLayoutPanel();
        pnlFooter = new Panel();
        lblCount = new Label();
        pnlView = new Panel();
        flpView = new FlowLayoutPanel();
        btnOverride = new Button();
        pnlToolbar = new Panel();
        txtSearch = new TextBox();
        cboStatus = new ComboBox();
        btnDates = new Button();
        btnCheckIn = new Button();
        ((System.ComponentModel.ISupportInitialize)grid).BeginInit();
        pnlCard.SuspendLayout();
        pnlFooter.SuspendLayout();
        pnlView.SuspendLayout();
        pnlToolbar.SuspendLayout();
        SuspendLayout();
        //
        // pnlCard
        //
        pnlCard.BackColor = Color.White;
        pnlCard.BorderStyle = BorderStyle.FixedSingle;
        pnlCard.Controls.Add(grid);
        pnlCard.Controls.Add(flpCards);
        pnlCard.Controls.Add(pnlFooter);
        pnlCard.Controls.Add(pnlView);
        pnlCard.Controls.Add(pnlToolbar);
        pnlCard.Dock = DockStyle.Fill;
        pnlCard.Location = new Point(0, 8);
        pnlCard.Name = "pnlCard";
        pnlCard.Padding = new Padding(20, 12, 20, 6);
        pnlCard.Size = new Size(1080, 552);
        pnlCard.TabIndex = 0;
        //
        // grid
        //
        grid.Dock = DockStyle.Fill;
        grid.Location = new Point(20, 108);
        grid.Name = "grid";
        grid.Size = new Size(1038, 404);
        grid.TabIndex = 2;
        grid.SelectionChanged += grid_SelectionChanged;
        //
        // flpCards
        //
        flpCards.AutoScroll = true;
        flpCards.Dock = DockStyle.Fill;
        flpCards.Location = new Point(20, 108);
        flpCards.Name = "flpCards";
        flpCards.Padding = new Padding(4, 10, 4, 4);
        flpCards.Size = new Size(1038, 404);
        flpCards.TabIndex = 3;
        flpCards.Visible = false;
        //
        // pnlFooter
        //
        pnlFooter.Controls.Add(lblCount);
        pnlFooter.Dock = DockStyle.Bottom;
        pnlFooter.Location = new Point(20, 512);
        pnlFooter.Name = "pnlFooter";
        pnlFooter.Size = new Size(1038, 32);
        pnlFooter.TabIndex = 4;
        //
        // lblCount
        //
        lblCount.AutoSize = true;
        lblCount.ForeColor = Color.FromArgb(98, 112, 120);
        lblCount.Location = new Point(2, 9);
        lblCount.Name = "lblCount";
        lblCount.Size = new Size(0, 15);
        lblCount.TabIndex = 0;
        //
        // pnlView
        //
        pnlView.Controls.Add(flpView);
        pnlView.Controls.Add(btnOverride);
        pnlView.Dock = DockStyle.Top;
        pnlView.Location = new Point(20, 60);
        pnlView.Name = "pnlView";
        pnlView.Size = new Size(1038, 48);
        pnlView.TabIndex = 1;
        //
        // flpView
        //
        flpView.AutoSize = true;
        flpView.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        flpView.Location = new Point(0, 4);
        flpView.Name = "flpView";
        flpView.Padding = new Padding(5);
        flpView.Size = new Size(10, 10);
        flpView.TabIndex = 0;
        flpView.WrapContents = false;
        //
        // btnOverride
        //
        btnOverride.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnOverride.Location = new Point(884, 7);
        btnOverride.Name = "btnOverride";
        btnOverride.Size = new Size(154, 34);
        btnOverride.TabIndex = 1;
        btnOverride.Text = "Review override";
        btnOverride.Click += btnOverride_Click;
        //
        // pnlToolbar
        //
        pnlToolbar.Controls.Add(txtSearch);
        pnlToolbar.Controls.Add(cboStatus);
        pnlToolbar.Controls.Add(btnDates);
        pnlToolbar.Controls.Add(btnCheckIn);
        pnlToolbar.Dock = DockStyle.Top;
        pnlToolbar.Location = new Point(20, 12);
        pnlToolbar.Name = "pnlToolbar";
        pnlToolbar.Size = new Size(1038, 48);
        pnlToolbar.TabIndex = 0;
        //
        // txtSearch
        //
        txtSearch.Location = new Point(3, 12);
        txtSearch.Name = "txtSearch";
        txtSearch.PlaceholderText = "Search athlete";
        txtSearch.Size = new Size(210, 23);
        txtSearch.TabIndex = 0;
        txtSearch.TextChanged += FilterChanged;
        //
        // cboStatus
        //
        cboStatus.DropDownStyle = ComboBoxStyle.DropDownList;
        cboStatus.Location = new Point(229, 12);
        cboStatus.Name = "cboStatus";
        cboStatus.Size = new Size(190, 23);
        cboStatus.TabIndex = 1;
        cboStatus.SelectedIndexChanged += FilterChanged;
        //
        // btnDates
        //
        btnDates.Location = new Point(437, 12);
        btnDates.Name = "btnDates";
        btnDates.Size = new Size(180, 23);
        btnDates.TabIndex = 2;
        btnDates.Text = "Any date";
        btnDates.TextAlign = ContentAlignment.MiddleLeft;
        //
        // btnCheckIn
        //
        btnCheckIn.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnCheckIn.Location = new Point(918, 7);
        btnCheckIn.Name = "btnCheckIn";
        btnCheckIn.Size = new Size(120, 34);
        btnCheckIn.TabIndex = 6;
        btnCheckIn.Text = "Check in";
        btnCheckIn.Click += btnCheckIn_Click;
        //
        // AttendanceTab
        //
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        Controls.Add(pnlCard);
        Name = "AttendanceTab";
        Size = new Size(1080, 560);
        ((System.ComponentModel.ISupportInitialize)grid).EndInit();
        pnlCard.ResumeLayout(false);
        pnlFooter.ResumeLayout(false);
        pnlFooter.PerformLayout();
        pnlView.ResumeLayout(false);
        pnlView.PerformLayout();
        pnlToolbar.ResumeLayout(false);
        pnlToolbar.PerformLayout();
        ResumeLayout(false);
    }

    #endregion

    private Panel pnlCard;
    private DataGridView grid;
    private FlowLayoutPanel flpCards;
    private Panel pnlFooter;
    private Label lblCount;
    private Panel pnlView;
    private FlowLayoutPanel flpView;
    private Button btnOverride;
    private Panel pnlToolbar;
    private TextBox txtSearch;
    private ComboBox cboStatus;
    private Button btnDates;
    private Button btnCheckIn;
}
