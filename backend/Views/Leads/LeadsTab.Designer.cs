namespace NTA_CRMS.Views.Leads;

partial class LeadsTab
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
        flpBadges = new FlowLayoutPanel();
        pnlHeader = new Panel();
        lblTitle = new Label();
        lblSubtitle = new Label();
        txtSearch = new TextBox();
        cboStatus = new ComboBox();
        cboSource = new ComboBox();
        cboReason = new ComboBox();
        cboAssigned = new ComboBox();
        btnAddLead = new Button();
        lblCount = new Label();
        lblHint = new Label();
        ((System.ComponentModel.ISupportInitialize)grid).BeginInit();
        pnlCard.SuspendLayout();
        pnlFooter.SuspendLayout();
        pnlToolbar.SuspendLayout();
        flpBadges.SuspendLayout();
        pnlHeader.SuspendLayout();
        SuspendLayout();
        // 
        // pnlCard
        // 
        pnlCard.Controls.Add(grid);
        pnlCard.Controls.Add(pnlFooter);
        pnlCard.Controls.Add(pnlToolbar);
        pnlCard.Controls.Add(lblNote);
        pnlCard.Controls.Add(flpBadges);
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
        pnlFooter.Controls.Add(lblCount);
        pnlFooter.Controls.Add(lblHint);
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
        pnlToolbar.Controls.Add(cboSource);
        pnlToolbar.Controls.Add(cboReason);
        pnlToolbar.Controls.Add(cboAssigned);
        pnlToolbar.Controls.Add(btnAddLead);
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
        lblNote.Text = "Direct registration remains available for walk-ins. Lead conversion remains the preferred route when an inquiry was recorded first.";
        // 
        // flpBadges
        // 
        flpBadges.Dock = DockStyle.Top;
        flpBadges.WrapContents = false;
        flpBadges.Location = new Point(16, 90);
        flpBadges.Name = "flpBadges";
        flpBadges.Size = new Size(1046, 30);
        flpBadges.TabIndex = 4;
        // 
        // pnlHeader
        // 
        pnlHeader.Controls.Add(lblTitle);
        pnlHeader.Controls.Add(lblSubtitle);
        pnlHeader.Dock = DockStyle.Top;
        pnlHeader.Location = new Point(16, 12);
        pnlHeader.Name = "pnlHeader";
        pnlHeader.Size = new Size(1046, 52);
        pnlHeader.TabIndex = 5;
        // 
        // lblTitle
        // 
        lblTitle.AutoSize = true;
        lblTitle.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
        lblTitle.Location = new Point(0, 0);
        lblTitle.Name = "lblTitle";
        lblTitle.TabIndex = 0;
        lblTitle.Text = "Lead pipeline";
        // 
        // lblSubtitle
        // 
        lblSubtitle.AutoSize = true;
        lblSubtitle.ForeColor = Color.FromArgb(98, 112, 120);
        lblSubtitle.Location = new Point(1, 28);
        lblSubtitle.Name = "lblSubtitle";
        lblSubtitle.TabIndex = 1;
        lblSubtitle.Text = "Every inquiry from Facebook, Instagram, Telegram or a walk-in. Book a free trial right inside the lead.";
        // 
        // txtSearch
        // 
        txtSearch.PlaceholderText = "Search name or contact";
        txtSearch.Location = new Point(0, 8);
        txtSearch.Name = "txtSearch";
        txtSearch.Size = new Size(230, 23);
        txtSearch.TabIndex = 0;
        txtSearch.TextChanged += FilterChanged;
        // 
        // cboStatus
        // 
        cboStatus.DropDownStyle = ComboBoxStyle.DropDownList;
        cboStatus.Location = new Point(240, 8);
        cboStatus.Name = "cboStatus";
        cboStatus.Size = new Size(140, 23);
        cboStatus.TabIndex = 1;
        cboStatus.SelectedIndexChanged += FilterChanged;
        // 
        // cboSource
        // 
        cboSource.DropDownStyle = ComboBoxStyle.DropDownList;
        cboSource.Location = new Point(390, 8);
        cboSource.Name = "cboSource";
        cboSource.Size = new Size(130, 23);
        cboSource.TabIndex = 2;
        cboSource.SelectedIndexChanged += FilterChanged;
        // 
        // cboReason
        // 
        cboReason.DropDownStyle = ComboBoxStyle.DropDownList;
        cboReason.Location = new Point(530, 8);
        cboReason.Name = "cboReason";
        cboReason.Size = new Size(170, 23);
        cboReason.TabIndex = 3;
        cboReason.SelectedIndexChanged += FilterChanged;
        // 
        // cboAssigned
        // 
        cboAssigned.DropDownStyle = ComboBoxStyle.DropDownList;
        cboAssigned.Location = new Point(710, 8);
        cboAssigned.Name = "cboAssigned";
        cboAssigned.Size = new Size(170, 23);
        cboAssigned.TabIndex = 4;
        cboAssigned.SelectedIndexChanged += FilterChanged;
        // 
        // btnAddLead
        // 
        btnAddLead.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnAddLead.Location = new Point(926, 4);
        btnAddLead.Name = "btnAddLead";
        btnAddLead.Size = new Size(120, 32);
        btnAddLead.TabIndex = 5;
        btnAddLead.Text = "Add lead";
        btnAddLead.Click += btnAddLead_Click;
        // 
        // lblCount
        // 
        lblCount.AutoSize = true;
        lblCount.ForeColor = Color.FromArgb(98, 112, 120);
        lblCount.Location = new Point(0, 12);
        lblCount.Name = "lblCount";
        lblCount.TabIndex = 0;
        lblCount.Text = "";
        // 
        // lblHint
        // 
        lblHint.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        lblHint.ForeColor = Color.FromArgb(98, 112, 120);
        lblHint.TextAlign = ContentAlignment.TopRight;
        lblHint.Location = new Point(646, 12);
        lblHint.Name = "lblHint";
        lblHint.Size = new Size(400, 20);
        lblHint.TabIndex = 1;
        lblHint.Text = "Double-click a row to open the lead";
        // 
        // LeadsTab
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        Size = new Size(1080, 560);
        Controls.Add(pnlCard);
        Name = "LeadsTab";
        ((System.ComponentModel.ISupportInitialize)grid).EndInit();
        pnlCard.ResumeLayout(false);
        pnlCard.PerformLayout();
        pnlFooter.ResumeLayout(false);
        pnlFooter.PerformLayout();
        pnlToolbar.ResumeLayout(false);
        pnlToolbar.PerformLayout();
        flpBadges.ResumeLayout(false);
        flpBadges.PerformLayout();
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
    private FlowLayoutPanel flpBadges;
    private Panel pnlHeader;
    private Label lblTitle;
    private Label lblSubtitle;
    private TextBox txtSearch;
    private ComboBox cboStatus;
    private ComboBox cboSource;
    private ComboBox cboReason;
    private ComboBox cboAssigned;
    private Button btnAddLead;
    private Label lblCount;
    private Label lblHint;
}
