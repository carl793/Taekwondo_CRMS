namespace NTA_CRMS.Views.Leads;

partial class TrialBookingsTab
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
        pnlFooter = new Panel();
        pnlToolbar = new Panel();
        lblNote = new Label();
        pnlHeader = new Panel();
        lblTitle = new Label();
        lblSubtitle = new Label();
        txtSearch = new TextBox();
        cboStatus = new ComboBox();
        lblFrom = new Label();
        dtpFrom = new DateTimePicker();
        lblTo = new Label();
        dtpTo = new DateTimePicker();
        btnAttended = new Button();
        btnNoShow = new Button();
        btnReschedule = new Button();
        btnCancelTrial = new Button();
        btnOpenLead = new Button();
        lblCount = new Label();
        ((System.ComponentModel.ISupportInitialize)grid).BeginInit();
        pnlCard.SuspendLayout();
        pnlFooter.SuspendLayout();
        pnlToolbar.SuspendLayout();
        pnlHeader.SuspendLayout();
        SuspendLayout();
        // 
        // pnlCard
        // 
        pnlCard.Controls.Add(grid);
        pnlCard.Controls.Add(pnlFooter);
        pnlCard.Controls.Add(pnlToolbar);
        pnlCard.Controls.Add(lblNote);
        pnlCard.Controls.Add(pnlHeader);
        pnlCard.Dock = DockStyle.Fill;
        pnlCard.BackColor = Color.White;
        pnlCard.BorderStyle = BorderStyle.FixedSingle;
        pnlCard.Padding = new Padding(16, 12, 16, 6);
        pnlCard.Location = new Point(0, 8);
        pnlCard.Name = "pnlCard";
        pnlCard.Size = new Size(1080, 552);
        pnlCard.TabIndex = 0;
        // 
        // grid
        // 
        grid.Dock = DockStyle.Fill;
        grid.Location = new Point(16, 200);
        grid.Name = "grid";
        grid.Size = new Size(1046, 300);
        grid.TabIndex = 0;
        grid.CellDoubleClick += grid_CellDoubleClick;
        grid.SelectionChanged += grid_SelectionChanged;
        grid.CellContentClick += grid_CellContentClick;
        // 
        // pnlFooter
        // 
        pnlFooter.Controls.Add(btnAttended);
        pnlFooter.Controls.Add(btnNoShow);
        pnlFooter.Controls.Add(btnReschedule);
        pnlFooter.Controls.Add(btnCancelTrial);
        pnlFooter.Controls.Add(btnOpenLead);
        pnlFooter.Controls.Add(lblCount);
        pnlFooter.Dock = DockStyle.Bottom;
        pnlFooter.Location = new Point(16, 500);
        pnlFooter.Name = "pnlFooter";
        pnlFooter.Size = new Size(1046, 44);
        pnlFooter.TabIndex = 1;
        // 
        // pnlToolbar
        // 
        pnlToolbar.Controls.Add(txtSearch);
        pnlToolbar.Controls.Add(cboStatus);
        pnlToolbar.Controls.Add(lblFrom);
        pnlToolbar.Controls.Add(dtpFrom);
        pnlToolbar.Controls.Add(lblTo);
        pnlToolbar.Controls.Add(dtpTo);
        pnlToolbar.Dock = DockStyle.Top;
        pnlToolbar.Location = new Point(16, 150);
        pnlToolbar.Name = "pnlToolbar";
        pnlToolbar.Size = new Size(1046, 44);
        pnlToolbar.TabIndex = 2;
        // 
        // lblNote
        // 
        lblNote.Dock = DockStyle.Top;
        lblNote.ForeColor = Color.FromArgb(98, 112, 120);
        lblNote.Location = new Point(16, 120);
        lblNote.Name = "lblNote";
        lblNote.Size = new Size(1046, 28);
        lblNote.TabIndex = 3;
        lblNote.Text = "\"Overdue\" = still Scheduled after its time passed. The system never guesses: it is never auto-marked No-Show.";
        // 
        // pnlHeader
        // 
        pnlHeader.Controls.Add(lblTitle);
        pnlHeader.Controls.Add(lblSubtitle);
        pnlHeader.Dock = DockStyle.Top;
        pnlHeader.Location = new Point(16, 12);
        pnlHeader.Name = "pnlHeader";
        pnlHeader.Size = new Size(1046, 52);
        pnlHeader.TabIndex = 4;
        // 
        // lblTitle
        // 
        lblTitle.AutoSize = true;
        lblTitle.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
        lblTitle.Location = new Point(0, 0);
        lblTitle.Name = "lblTitle";
        lblTitle.TabIndex = 0;
        lblTitle.Text = "Trial bookings";
        // 
        // lblSubtitle
        // 
        lblSubtitle.AutoSize = true;
        lblSubtitle.ForeColor = Color.FromArgb(98, 112, 120);
        lblSubtitle.Location = new Point(1, 28);
        lblSubtitle.Name = "lblSubtitle";
        lblSubtitle.TabIndex = 1;
        lblSubtitle.Text = "Every free trial class across all leads. Record the outcome here or inside the lead — both behave the same.";
        // 
        // txtSearch
        // 
        txtSearch.PlaceholderText = "Search lead name";
        txtSearch.Location = new Point(0, 8);
        txtSearch.Name = "txtSearch";
        txtSearch.Size = new Size(220, 23);
        txtSearch.TabIndex = 0;
        txtSearch.TextChanged += FilterChanged;
        // 
        // cboStatus
        // 
        cboStatus.DropDownStyle = ComboBoxStyle.DropDownList;
        cboStatus.Location = new Point(230, 8);
        cboStatus.Name = "cboStatus";
        cboStatus.Size = new Size(180, 23);
        cboStatus.TabIndex = 1;
        cboStatus.SelectedIndexChanged += FilterChanged;
        // 
        // lblFrom
        // 
        lblFrom.AutoSize = true;
        lblFrom.ForeColor = Color.FromArgb(98, 112, 120);
        lblFrom.Location = new Point(424, 11);
        lblFrom.Name = "lblFrom";
        lblFrom.TabIndex = 2;
        lblFrom.Text = "From";
        // 
        // dtpFrom
        // 
        dtpFrom.Format = DateTimePickerFormat.Short;
        dtpFrom.ShowCheckBox = true;
        dtpFrom.Checked = false;
        dtpFrom.Location = new Point(462, 8);
        dtpFrom.Name = "dtpFrom";
        dtpFrom.Size = new Size(130, 23);
        dtpFrom.TabIndex = 3;
        dtpFrom.ValueChanged += FilterChanged;
        // 
        // lblTo
        // 
        lblTo.AutoSize = true;
        lblTo.ForeColor = Color.FromArgb(98, 112, 120);
        lblTo.Location = new Point(602, 11);
        lblTo.Name = "lblTo";
        lblTo.TabIndex = 4;
        lblTo.Text = "to";
        // 
        // dtpTo
        // 
        dtpTo.Format = DateTimePickerFormat.Short;
        dtpTo.ShowCheckBox = true;
        dtpTo.Checked = false;
        dtpTo.Location = new Point(624, 8);
        dtpTo.Name = "dtpTo";
        dtpTo.Size = new Size(130, 23);
        dtpTo.TabIndex = 5;
        dtpTo.ValueChanged += FilterChanged;
        // 
        // btnAttended
        // 
        btnAttended.Location = new Point(0, 7);
        btnAttended.Name = "btnAttended";
        btnAttended.Size = new Size(120, 30);
        btnAttended.TabIndex = 0;
        btnAttended.Text = "Mark Attended";
        btnAttended.Click += btnAttended_Click;
        // 
        // btnNoShow
        // 
        btnNoShow.Location = new Point(126, 7);
        btnNoShow.Name = "btnNoShow";
        btnNoShow.Size = new Size(120, 30);
        btnNoShow.TabIndex = 1;
        btnNoShow.Text = "Mark No-Show";
        btnNoShow.Click += btnNoShow_Click;
        // 
        // btnReschedule
        // 
        btnReschedule.Location = new Point(252, 7);
        btnReschedule.Name = "btnReschedule";
        btnReschedule.Size = new Size(110, 30);
        btnReschedule.TabIndex = 2;
        btnReschedule.Text = "Reschedule...";
        btnReschedule.Click += btnReschedule_Click;
        // 
        // btnCancelTrial
        // 
        btnCancelTrial.Location = new Point(368, 7);
        btnCancelTrial.Name = "btnCancelTrial";
        btnCancelTrial.Size = new Size(110, 30);
        btnCancelTrial.TabIndex = 3;
        btnCancelTrial.Text = "Cancel Trial";
        btnCancelTrial.Click += btnCancelTrial_Click;
        // 
        // btnOpenLead
        // 
        btnOpenLead.Location = new Point(494, 7);
        btnOpenLead.Name = "btnOpenLead";
        btnOpenLead.Size = new Size(100, 30);
        btnOpenLead.TabIndex = 4;
        btnOpenLead.Text = "Open Lead";
        btnOpenLead.Click += btnOpenLead_Click;
        // 
        // lblCount
        // 
        lblCount.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        lblCount.ForeColor = Color.FromArgb(98, 112, 120);
        lblCount.TextAlign = ContentAlignment.TopRight;
        lblCount.Location = new Point(746, 12);
        lblCount.Name = "lblCount";
        lblCount.Size = new Size(300, 20);
        lblCount.TabIndex = 5;
        lblCount.Text = "";
        // 
        // TrialBookingsTab
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        Size = new Size(1080, 560);
        Controls.Add(pnlCard);
        Name = "TrialBookingsTab";
        ((System.ComponentModel.ISupportInitialize)grid).EndInit();
        pnlCard.ResumeLayout(false);
        pnlCard.PerformLayout();
        pnlFooter.ResumeLayout(false);
        pnlFooter.PerformLayout();
        pnlToolbar.ResumeLayout(false);
        pnlToolbar.PerformLayout();
        pnlHeader.ResumeLayout(false);
        pnlHeader.PerformLayout();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Panel pnlCard;
    private DataGridView grid;
    private Panel pnlFooter;
    private Panel pnlToolbar;
    private Label lblNote;
    private Panel pnlHeader;
    private Label lblTitle;
    private Label lblSubtitle;
    private TextBox txtSearch;
    private ComboBox cboStatus;
    private Label lblFrom;
    private DateTimePicker dtpFrom;
    private Label lblTo;
    private DateTimePicker dtpTo;
    private Button btnAttended;
    private Button btnNoShow;
    private Button btnReschedule;
    private Button btnCancelTrial;
    private Button btnOpenLead;
    private Label lblCount;
}
