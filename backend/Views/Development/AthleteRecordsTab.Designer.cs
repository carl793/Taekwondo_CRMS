namespace NTA_CRMS.Views.Development;

partial class AthleteRecordsTab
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
        pnlActions = new Panel();
        lblCount = new Label();
        btnOpen = new Button();
        pnlToolbar = new Panel();
        lblSearch = new Label();
        txtSearch = new TextBox();
        lblBelt = new Label();
        cboBelt = new ComboBox();
        lblStatus = new Label();
        cboStatus = new ComboBox();
        lblSpec = new Label();
        cboSpec = new ComboBox();
        btnTable = new Button();
        btnCards = new Button();
        pnlHeader = new Panel();
        lblTitle = new Label();
        lblSubtitle = new Label();
        ((System.ComponentModel.ISupportInitialize)grid).BeginInit();
        pnlCard.SuspendLayout();
        flpCards.SuspendLayout();
        pnlActions.SuspendLayout();
        pnlToolbar.SuspendLayout();
        pnlHeader.SuspendLayout();
        SuspendLayout();
        // 
        // pnlCard
        // 
        pnlCard.Controls.Add(grid);
        pnlCard.Controls.Add(flpCards);
        pnlCard.Controls.Add(pnlActions);
        pnlCard.Controls.Add(pnlToolbar);
        pnlCard.Controls.Add(pnlHeader);
        pnlCard.Dock = DockStyle.Fill;
        pnlCard.BackColor = Color.White;
        pnlCard.BorderStyle = BorderStyle.FixedSingle;
        pnlCard.Padding = new Padding(16, 12, 16, 8);
        pnlCard.Location = new Point(0, 8);
        pnlCard.Name = "pnlCard";
        pnlCard.Size = new Size(1080, 552);
        pnlCard.TabIndex = 0;
        // 
        // grid
        // 
        grid.Dock = DockStyle.Fill;
        grid.Location = new Point(16, 120);
        grid.Name = "grid";
        grid.Size = new Size(1046, 380);
        grid.TabIndex = 0;
        grid.CellDoubleClick += grid_CellDoubleClick;
        grid.CellContentClick += grid_CellContentClick;
        // 
        // flpCards
        // 
        flpCards.Dock = DockStyle.Fill;
        flpCards.AutoScroll = true;
        flpCards.Visible = false;
        flpCards.Location = new Point(16, 120);
        flpCards.Name = "flpCards";
        flpCards.Size = new Size(1046, 380);
        flpCards.TabIndex = 1;
        // 
        // pnlActions
        // 
        pnlActions.Controls.Add(lblCount);
        pnlActions.Controls.Add(btnOpen);
        pnlActions.Dock = DockStyle.Bottom;
        pnlActions.Location = new Point(16, 500);
        pnlActions.Name = "pnlActions";
        pnlActions.Size = new Size(1046, 44);
        pnlActions.TabIndex = 2;
        // 
        // lblCount
        // 
        lblCount.AutoSize = true;
        lblCount.ForeColor = Color.FromArgb(98, 112, 120);
        lblCount.Location = new Point(0, 14);
        lblCount.Name = "lblCount";
        lblCount.TabIndex = 0;
        lblCount.Text = "";
        // 
        // btnOpen
        // 
        btnOpen.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnOpen.Location = new Point(896, 8);
        btnOpen.Name = "btnOpen";
        btnOpen.Size = new Size(150, 30);
        btnOpen.TabIndex = 1;
        btnOpen.Text = "Open full profile";
        btnOpen.Click += btnOpen_Click;
        // 
        // pnlToolbar
        // 
        pnlToolbar.Controls.Add(lblSearch);
        pnlToolbar.Controls.Add(txtSearch);
        pnlToolbar.Controls.Add(lblBelt);
        pnlToolbar.Controls.Add(cboBelt);
        pnlToolbar.Controls.Add(lblStatus);
        pnlToolbar.Controls.Add(cboStatus);
        pnlToolbar.Controls.Add(lblSpec);
        pnlToolbar.Controls.Add(cboSpec);
        pnlToolbar.Controls.Add(btnTable);
        pnlToolbar.Controls.Add(btnCards);
        pnlToolbar.Dock = DockStyle.Top;
        pnlToolbar.Location = new Point(16, 64);
        pnlToolbar.Name = "pnlToolbar";
        pnlToolbar.Size = new Size(1046, 56);
        pnlToolbar.TabIndex = 3;
        // 
        // lblSearch
        // 
        lblSearch.AutoSize = true;
        lblSearch.ForeColor = Color.FromArgb(98, 112, 120);
        lblSearch.Location = new Point(0, 2);
        lblSearch.Name = "lblSearch";
        lblSearch.TabIndex = 0;
        lblSearch.Text = "Search";
        // 
        // txtSearch
        // 
        txtSearch.PlaceholderText = "Name, phone or email";
        txtSearch.Location = new Point(0, 22);
        txtSearch.Name = "txtSearch";
        txtSearch.Size = new Size(220, 23);
        txtSearch.TabIndex = 1;
        txtSearch.TextChanged += FilterChanged;
        // 
        // lblBelt
        // 
        lblBelt.AutoSize = true;
        lblBelt.ForeColor = Color.FromArgb(98, 112, 120);
        lblBelt.Location = new Point(232, 2);
        lblBelt.Name = "lblBelt";
        lblBelt.TabIndex = 2;
        lblBelt.Text = "Belt rank";
        // 
        // cboBelt
        // 
        cboBelt.DropDownStyle = ComboBoxStyle.DropDownList;
        cboBelt.Location = new Point(232, 22);
        cboBelt.Name = "cboBelt";
        cboBelt.Size = new Size(150, 23);
        cboBelt.TabIndex = 3;
        cboBelt.SelectedIndexChanged += FilterChanged;
        // 
        // lblStatus
        // 
        lblStatus.AutoSize = true;
        lblStatus.ForeColor = Color.FromArgb(98, 112, 120);
        lblStatus.Location = new Point(394, 2);
        lblStatus.Name = "lblStatus";
        lblStatus.TabIndex = 4;
        lblStatus.Text = "Membership";
        // 
        // cboStatus
        // 
        cboStatus.DropDownStyle = ComboBoxStyle.DropDownList;
        cboStatus.Location = new Point(394, 22);
        cboStatus.Name = "cboStatus";
        cboStatus.Size = new Size(150, 23);
        cboStatus.TabIndex = 5;
        cboStatus.SelectedIndexChanged += FilterChanged;
        // 
        // lblSpec
        // 
        lblSpec.AutoSize = true;
        lblSpec.ForeColor = Color.FromArgb(98, 112, 120);
        lblSpec.Location = new Point(556, 2);
        lblSpec.Name = "lblSpec";
        lblSpec.TabIndex = 6;
        lblSpec.Text = "Specialization";
        // 
        // cboSpec
        // 
        cboSpec.DropDownStyle = ComboBoxStyle.DropDownList;
        cboSpec.Location = new Point(556, 22);
        cboSpec.Name = "cboSpec";
        cboSpec.Size = new Size(150, 23);
        cboSpec.TabIndex = 7;
        cboSpec.SelectedIndexChanged += FilterChanged;
        // 
        // btnTable
        // 
        btnTable.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnTable.Location = new Point(930, 20);
        btnTable.Name = "btnTable";
        btnTable.Size = new Size(58, 27);
        btnTable.TabIndex = 8;
        btnTable.Text = "Table";
        btnTable.Click += btnTable_Click;
        // 
        // btnCards
        // 
        btnCards.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnCards.Location = new Point(988, 20);
        btnCards.Name = "btnCards";
        btnCards.Size = new Size(58, 27);
        btnCards.TabIndex = 9;
        btnCards.Text = "Cards";
        btnCards.Click += btnCards_Click;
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
        lblTitle.Text = "Athlete records";
        // 
        // lblSubtitle
        // 
        lblSubtitle.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        lblSubtitle.ForeColor = Color.FromArgb(98, 112, 120);
        lblSubtitle.Location = new Point(1, 26);
        lblSubtitle.Name = "lblSubtitle";
        lblSubtitle.Size = new Size(1040, 22);
        lblSubtitle.TabIndex = 1;
        lblSubtitle.Text = "Every athlete's complete record. Open a profile for personal details, membership, attendance and payments.";
        // 
        // AthleteRecordsTab
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        Size = new Size(1080, 560);
        Controls.Add(pnlCard);
        Name = "AthleteRecordsTab";
        ((System.ComponentModel.ISupportInitialize)grid).EndInit();
        pnlCard.ResumeLayout(false);
        pnlCard.PerformLayout();
        flpCards.ResumeLayout(false);
        flpCards.PerformLayout();
        pnlActions.ResumeLayout(false);
        pnlActions.PerformLayout();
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
    private FlowLayoutPanel flpCards;
    private Panel pnlActions;
    private Label lblCount;
    private Button btnOpen;
    private Panel pnlToolbar;
    private Label lblSearch;
    private TextBox txtSearch;
    private Label lblBelt;
    private ComboBox cboBelt;
    private Label lblStatus;
    private ComboBox cboStatus;
    private Label lblSpec;
    private ComboBox cboSpec;
    private Button btnTable;
    private Button btnCards;
    private Panel pnlHeader;
    private Label lblTitle;
    private Label lblSubtitle;
}
