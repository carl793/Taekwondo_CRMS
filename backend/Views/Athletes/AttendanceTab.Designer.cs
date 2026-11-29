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
        lblOverrideNote = new Label();
        pnlToolbar = new Panel();
        txtSearch = new TextBox();
        cboStatus = new ComboBox();
        lblFrom = new Label();
        dtpFrom = new DateTimePicker();
        lblTo = new Label();
        dtpTo = new DateTimePicker();
        btnTable = new Button();
        btnCards = new Button();
        btnCheckIn = new Button();
        pnlHeader = new Panel();
        lblTitle = new Label();
        lblSubtitle = new Label();
        pnlCard.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)grid).BeginInit();
        pnlFooter.SuspendLayout();
        pnlToolbar.SuspendLayout();
        pnlHeader.SuspendLayout();
        SuspendLayout();
        // 
        // pnlCard
        // 
        pnlCard.BackColor = Color.White;
        pnlCard.BorderStyle = BorderStyle.FixedSingle;
        pnlCard.Controls.Add(grid);
        pnlCard.Controls.Add(flpCards);
        pnlCard.Controls.Add(pnlFooter);
        pnlCard.Controls.Add(pnlToolbar);
        pnlCard.Controls.Add(pnlHeader);
        pnlCard.Dock = DockStyle.Fill;
        pnlCard.Location = new Point(0, 8);
        pnlCard.Name = "pnlCard";
        pnlCard.Padding = new Padding(16, 12, 16, 6);
        pnlCard.Size = new Size(1080, 552);
        pnlCard.TabIndex = 0;
        // 
        // grid
        // 
        grid.Dock = DockStyle.Fill;
        grid.Location = new Point(16, 112);
        grid.Name = "grid";
        grid.Size = new Size(1046, 388);
        grid.TabIndex = 0;
        grid.CellContentClick += grid_CellContentClick;
        grid.CellDoubleClick += grid_CellDoubleClick;
        grid.SelectionChanged += grid_SelectionChanged;
        // 
        // flpCards
        // 
        flpCards.AutoScroll = true;
        flpCards.Dock = DockStyle.Fill;
        flpCards.Location = new Point(16, 112);
        flpCards.Name = "flpCards";
        flpCards.Padding = new Padding(0, 4, 0, 4);
        flpCards.Size = new Size(1046, 388);
        flpCards.TabIndex = 1;
        flpCards.Visible = false;
        // 
        // pnlFooter
        // 
        pnlFooter.Controls.Add(lblCount);
        pnlFooter.Controls.Add(lblOverrideNote);
        pnlFooter.Dock = DockStyle.Bottom;
        pnlFooter.Location = new Point(16, 500);
        pnlFooter.Name = "pnlFooter";
        pnlFooter.Size = new Size(1046, 44);
        pnlFooter.TabIndex = 2;
        // 
        // lblCount
        // 
        lblCount.AutoSize = true;
        lblCount.ForeColor = Color.FromArgb(98, 112, 120);
        lblCount.Location = new Point(0, 12);
        lblCount.Name = "lblCount";
        lblCount.Size = new Size(0, 15);
        lblCount.TabIndex = 0;
        // 
        // lblOverrideNote
        // 
        lblOverrideNote.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        lblOverrideNote.ForeColor = Color.FromArgb(98, 112, 120);
        lblOverrideNote.Location = new Point(446, 12);
        lblOverrideNote.Name = "lblOverrideNote";
        lblOverrideNote.Size = new Size(600, 20);
        lblOverrideNote.TabIndex = 1;
        lblOverrideNote.Text = "A denied check-in stays recorded as Denied. An Admin override must record its reason.";
        lblOverrideNote.TextAlign = ContentAlignment.TopRight;
        // 
        // pnlToolbar
        // 
        pnlToolbar.Controls.Add(txtSearch);
        pnlToolbar.Controls.Add(cboStatus);
        pnlToolbar.Controls.Add(lblFrom);
        pnlToolbar.Controls.Add(dtpFrom);
        pnlToolbar.Controls.Add(lblTo);
        pnlToolbar.Controls.Add(dtpTo);
        pnlToolbar.Controls.Add(btnTable);
        pnlToolbar.Controls.Add(btnCards);
        pnlToolbar.Controls.Add(btnCheckIn);
        pnlToolbar.Dock = DockStyle.Top;
        pnlToolbar.Location = new Point(16, 68);
        pnlToolbar.Name = "pnlToolbar";
        pnlToolbar.Size = new Size(1046, 44);
        pnlToolbar.TabIndex = 3;
        // 
        // txtSearch
        // 
        txtSearch.Location = new Point(0, 8);
        txtSearch.Name = "txtSearch";
        txtSearch.PlaceholderText = "Search athlete";
        txtSearch.Size = new Size(200, 23);
        txtSearch.TabIndex = 0;
        txtSearch.TextChanged += FilterChanged;
        // 
        // cboStatus
        // 
        cboStatus.DropDownStyle = ComboBoxStyle.DropDownList;
        cboStatus.Location = new Point(210, 8);
        cboStatus.Name = "cboStatus";
        cboStatus.Size = new Size(150, 23);
        cboStatus.TabIndex = 1;
        cboStatus.SelectedIndexChanged += FilterChanged;
        // 
        // lblFrom
        // 
        lblFrom.AutoSize = true;
        lblFrom.ForeColor = Color.FromArgb(98, 112, 120);
        lblFrom.Location = new Point(372, 11);
        lblFrom.Name = "lblFrom";
        lblFrom.Size = new Size(35, 15);
        lblFrom.TabIndex = 2;
        lblFrom.Text = "From";
        // 
        // dtpFrom
        // 
        dtpFrom.Checked = false;
        dtpFrom.Format = DateTimePickerFormat.Short;
        dtpFrom.Location = new Point(410, 8);
        dtpFrom.Name = "dtpFrom";
        dtpFrom.ShowCheckBox = true;
        dtpFrom.Size = new Size(130, 23);
        dtpFrom.TabIndex = 3;
        dtpFrom.ValueChanged += FilterChanged;
        // 
        // lblTo
        // 
        lblTo.AutoSize = true;
        lblTo.ForeColor = Color.FromArgb(98, 112, 120);
        lblTo.Location = new Point(548, 11);
        lblTo.Name = "lblTo";
        lblTo.Size = new Size(18, 15);
        lblTo.TabIndex = 4;
        lblTo.Text = "to";
        // 
        // dtpTo
        // 
        dtpTo.Checked = false;
        dtpTo.Format = DateTimePickerFormat.Short;
        dtpTo.Location = new Point(568, 8);
        dtpTo.Name = "dtpTo";
        dtpTo.ShowCheckBox = true;
        dtpTo.Size = new Size(130, 23);
        dtpTo.TabIndex = 5;
        dtpTo.ValueChanged += FilterChanged;
        // 
        // btnTable
        // 
        btnTable.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnTable.Location = new Point(776, 4);
        btnTable.Name = "btnTable";
        btnTable.Size = new Size(70, 32);
        btnTable.TabIndex = 6;
        btnTable.Text = "Table";
        btnTable.Click += btnTable_Click;
        // 
        // btnCards
        // 
        btnCards.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnCards.Location = new Point(846, 4);
        btnCards.Name = "btnCards";
        btnCards.Size = new Size(70, 32);
        btnCards.TabIndex = 7;
        btnCards.Text = "Cards";
        btnCards.Click += btnCards_Click;
        // 
        // btnCheckIn
        // 
        btnCheckIn.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnCheckIn.Location = new Point(926, 4);
        btnCheckIn.Name = "btnCheckIn";
        btnCheckIn.Size = new Size(120, 32);
        btnCheckIn.TabIndex = 8;
        btnCheckIn.Text = "Check in";
        btnCheckIn.Click += btnCheckIn_Click;
        // 
        // pnlHeader
        // 
        pnlHeader.Controls.Add(lblTitle);
        pnlHeader.Controls.Add(lblSubtitle);
        pnlHeader.Dock = DockStyle.Top;
        pnlHeader.Location = new Point(16, 12);
        pnlHeader.Name = "pnlHeader";
        pnlHeader.Size = new Size(1046, 56);
        pnlHeader.TabIndex = 4;
        // 
        // lblTitle
        // 
        lblTitle.AutoSize = true;
        lblTitle.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
        lblTitle.Location = new Point(0, 0);
        lblTitle.Name = "lblTitle";
        lblTitle.Size = new Size(98, 21);
        lblTitle.TabIndex = 0;
        lblTitle.Text = "Attendance";
        // 
        // lblSubtitle
        // 
        lblSubtitle.AutoSize = true;
        lblSubtitle.ForeColor = Color.FromArgb(98, 112, 120);
        lblSubtitle.Location = new Point(1, 28);
        lblSubtitle.Name = "lblSubtitle";
        lblSubtitle.Size = new Size(487, 15);
        lblSubtitle.TabIndex = 1;
        lblSubtitle.Text = "Use Table for check-in history, or Cards to pick a student and open the same check-in view.";
        // 
        // AttendanceTab
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        Controls.Add(pnlCard);
        Name = "AttendanceTab";
        Size = new Size(1080, 560);
        pnlCard.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)grid).EndInit();
        pnlFooter.ResumeLayout(false);
        pnlFooter.PerformLayout();
        pnlToolbar.ResumeLayout(false);
        pnlToolbar.PerformLayout();
        pnlHeader.ResumeLayout(false);
        pnlHeader.PerformLayout();
        ResumeLayout(false);
    }

    #endregion

    private Panel pnlCard;
    private DataGridView grid;
    private FlowLayoutPanel flpCards;
    private Panel pnlFooter;
    private Panel pnlToolbar;
    private Panel pnlHeader;
    private Label lblTitle;
    private Label lblSubtitle;
    private TextBox txtSearch;
    private ComboBox cboStatus;
    private Label lblFrom;
    private DateTimePicker dtpFrom;
    private Label lblTo;
    private DateTimePicker dtpTo;
    private Button btnTable;
    private Button btnCards;
    private Button btnCheckIn;
    private Label lblCount;
    private Label lblOverrideNote;
}
