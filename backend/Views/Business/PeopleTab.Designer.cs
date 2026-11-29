namespace NTA_CRMS.Views.Business;

partial class PeopleTab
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
        pnlActions = new Panel();
        lblCount = new Label();
        pnlToolbar = new Panel();
        lblSearch = new Label();
        txtSearch = new TextBox();
        lblRole = new Label();
        cboRole = new ComboBox();
        lblStatus = new Label();
        cboStatus = new ComboBox();
        btnAdd = new Button();
        pnlHeader = new Panel();
        lblTitle = new Label();
        lblSubtitle = new Label();
        ((System.ComponentModel.ISupportInitialize)grid).BeginInit();
        pnlCard.SuspendLayout();
        pnlActions.SuspendLayout();
        pnlToolbar.SuspendLayout();
        pnlHeader.SuspendLayout();
        SuspendLayout();
        // 
        // pnlCard
        // 
        pnlCard.Controls.Add(grid);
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
        grid.Location = new Point(16, 122);
        grid.Name = "grid";
        grid.Size = new Size(1046, 376);
        grid.TabIndex = 0;
        grid.CellContentClick += grid_CellContentClick;
        grid.CellDoubleClick += grid_CellDoubleClick;
        // 
        // pnlActions
        // 
        pnlActions.Controls.Add(lblCount);
        pnlActions.Dock = DockStyle.Bottom;
        pnlActions.Location = new Point(16, 498);
        pnlActions.Name = "pnlActions";
        pnlActions.Size = new Size(1046, 44);
        pnlActions.TabIndex = 1;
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
        // pnlToolbar
        // 
        pnlToolbar.Controls.Add(lblSearch);
        pnlToolbar.Controls.Add(txtSearch);
        pnlToolbar.Controls.Add(lblRole);
        pnlToolbar.Controls.Add(cboRole);
        pnlToolbar.Controls.Add(lblStatus);
        pnlToolbar.Controls.Add(cboStatus);
        pnlToolbar.Controls.Add(btnAdd);
        pnlToolbar.Dock = DockStyle.Top;
        pnlToolbar.Location = new Point(16, 64);
        pnlToolbar.Name = "pnlToolbar";
        pnlToolbar.Size = new Size(1046, 58);
        pnlToolbar.TabIndex = 2;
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
        txtSearch.PlaceholderText = "Name or email";
        txtSearch.Location = new Point(0, 22);
        txtSearch.Name = "txtSearch";
        txtSearch.Size = new Size(240, 23);
        txtSearch.TabIndex = 1;
        txtSearch.TextChanged += FilterChanged;
        // 
        // lblRole
        // 
        lblRole.AutoSize = true;
        lblRole.ForeColor = Color.FromArgb(98, 112, 120);
        lblRole.Location = new Point(252, 2);
        lblRole.Name = "lblRole";
        lblRole.TabIndex = 2;
        lblRole.Text = "Role";
        // 
        // cboRole
        // 
        cboRole.DropDownStyle = ComboBoxStyle.DropDownList;
        cboRole.Location = new Point(252, 22);
        cboRole.Name = "cboRole";
        cboRole.Size = new Size(150, 23);
        cboRole.TabIndex = 3;
        cboRole.SelectedIndexChanged += FilterChanged;
        // 
        // lblStatus
        // 
        lblStatus.AutoSize = true;
        lblStatus.ForeColor = Color.FromArgb(98, 112, 120);
        lblStatus.Location = new Point(414, 2);
        lblStatus.Name = "lblStatus";
        lblStatus.TabIndex = 4;
        lblStatus.Text = "Status";
        // 
        // cboStatus
        // 
        cboStatus.DropDownStyle = ComboBoxStyle.DropDownList;
        cboStatus.Location = new Point(414, 22);
        cboStatus.Name = "cboStatus";
        cboStatus.Size = new Size(150, 23);
        cboStatus.TabIndex = 5;
        cboStatus.SelectedIndexChanged += FilterChanged;
        // 
        // btnAdd
        // 
        btnAdd.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnAdd.Location = new Point(916, 18);
        btnAdd.Name = "btnAdd";
        btnAdd.Size = new Size(130, 30);
        btnAdd.TabIndex = 6;
        btnAdd.Text = "Add staff";
        btnAdd.Click += btnAdd_Click;
        // 
        // pnlHeader
        // 
        pnlHeader.Controls.Add(lblTitle);
        pnlHeader.Controls.Add(lblSubtitle);
        pnlHeader.Dock = DockStyle.Top;
        pnlHeader.Location = new Point(16, 12);
        pnlHeader.Name = "pnlHeader";
        pnlHeader.Size = new Size(1046, 52);
        pnlHeader.TabIndex = 3;
        // 
        // lblTitle
        // 
        lblTitle.AutoSize = true;
        lblTitle.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
        lblTitle.Location = new Point(0, 0);
        lblTitle.Name = "lblTitle";
        lblTitle.TabIndex = 0;
        lblTitle.Text = "Staff accounts";
        // 
        // lblSubtitle
        // 
        lblSubtitle.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        lblSubtitle.ForeColor = Color.FromArgb(98, 112, 120);
        lblSubtitle.Location = new Point(1, 26);
        lblSubtitle.Name = "lblSubtitle";
        lblSubtitle.Size = new Size(1040, 22);
        lblSubtitle.TabIndex = 1;
        lblSubtitle.Text = "Accounts are deactivated, never deleted. You can't deactivate yourself, and the club always keeps one active Admin.";
        // 
        // PeopleTab
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        Size = new Size(1080, 560);
        Controls.Add(pnlCard);
        Name = "PeopleTab";
        ((System.ComponentModel.ISupportInitialize)grid).EndInit();
        pnlCard.ResumeLayout(false);
        pnlCard.PerformLayout();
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
    private Panel pnlActions;
    private Label lblCount;
    private Panel pnlToolbar;
    private Label lblSearch;
    private TextBox txtSearch;
    private Label lblRole;
    private ComboBox cboRole;
    private Label lblStatus;
    private ComboBox cboStatus;
    private Button btnAdd;
    private Panel pnlHeader;
    private Label lblTitle;
    private Label lblSubtitle;
}
