namespace NTA_CRMS.Views.Development;

partial class InventoryTab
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
        pnlRight = new Panel();
        gridMoves = new DataGridView();
        pnlMoveActions = new Panel();
        btnMove = new Button();
        pnlMoveHeader = new Panel();
        lblItemHint = new Label();
        lblItem = new Label();
        pnlGap = new Panel();
        pnlLeft = new Panel();
        grid = new DataGridView();
        pnlActions = new Panel();
        lblCount = new Label();
        btnToggle = new Button();
        btnEdit = new Button();
        btnAdd = new Button();
        pnlToolbar = new Panel();
        lblSearch = new Label();
        txtSearch = new TextBox();
        lblCategory = new Label();
        cboCategory = new ComboBox();
        chkLow = new CheckBox();
        chkInactive = new CheckBox();
        pnlHeader = new Panel();
        lblTitle = new Label();
        lblSubtitle = new Label();
        ((System.ComponentModel.ISupportInitialize)gridMoves).BeginInit();
        ((System.ComponentModel.ISupportInitialize)grid).BeginInit();
        pnlRight.SuspendLayout();
        pnlMoveActions.SuspendLayout();
        pnlMoveHeader.SuspendLayout();
        pnlGap.SuspendLayout();
        pnlLeft.SuspendLayout();
        pnlActions.SuspendLayout();
        pnlToolbar.SuspendLayout();
        pnlHeader.SuspendLayout();
        SuspendLayout();
        // 
        // pnlRight
        // 
        pnlRight.Controls.Add(gridMoves);
        pnlRight.Controls.Add(pnlMoveActions);
        pnlRight.Controls.Add(pnlMoveHeader);
        pnlRight.Dock = DockStyle.Fill;
        pnlRight.BackColor = Color.White;
        pnlRight.BorderStyle = BorderStyle.FixedSingle;
        pnlRight.Padding = new Padding(16, 12, 16, 8);
        pnlRight.Location = new Point(672, 8);
        pnlRight.Name = "pnlRight";
        pnlRight.Size = new Size(408, 552);
        pnlRight.TabIndex = 0;
        // 
        // gridMoves
        // 
        gridMoves.Dock = DockStyle.Fill;
        gridMoves.Location = new Point(16, 64);
        gridMoves.Name = "gridMoves";
        gridMoves.Size = new Size(374, 430);
        gridMoves.TabIndex = 0;
        // 
        // pnlMoveActions
        // 
        pnlMoveActions.Controls.Add(btnMove);
        pnlMoveActions.Dock = DockStyle.Bottom;
        pnlMoveActions.Location = new Point(16, 494);
        pnlMoveActions.Name = "pnlMoveActions";
        pnlMoveActions.Size = new Size(374, 48);
        pnlMoveActions.TabIndex = 1;
        // 
        // btnMove
        // 
        btnMove.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnMove.Location = new Point(204, 11);
        btnMove.Name = "btnMove";
        btnMove.Size = new Size(170, 30);
        btnMove.TabIndex = 0;
        btnMove.Text = "Record movement...";
        btnMove.Click += btnMove_Click;
        // 
        // pnlMoveHeader
        // 
        pnlMoveHeader.Controls.Add(lblItemHint);
        pnlMoveHeader.Controls.Add(lblItem);
        pnlMoveHeader.Dock = DockStyle.Top;
        pnlMoveHeader.Location = new Point(16, 12);
        pnlMoveHeader.Name = "pnlMoveHeader";
        pnlMoveHeader.Size = new Size(374, 52);
        pnlMoveHeader.TabIndex = 2;
        // 
        // lblItemHint
        // 
        lblItemHint.Dock = DockStyle.Fill;
        lblItemHint.ForeColor = Color.FromArgb(98, 112, 120);
        lblItemHint.Location = new Point(0, 24);
        lblItemHint.Name = "lblItemHint";
        lblItemHint.Size = new Size(374, 28);
        lblItemHint.TabIndex = 0;
        lblItemHint.Text = "";
        // 
        // lblItem
        // 
        lblItem.Dock = DockStyle.Top;
        lblItem.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
        lblItem.AutoEllipsis = true;
        lblItem.Location = new Point(0, 0);
        lblItem.Name = "lblItem";
        lblItem.Size = new Size(374, 24);
        lblItem.TabIndex = 1;
        lblItem.Text = "Movements";
        // 
        // pnlGap
        // 
        pnlGap.Dock = DockStyle.Left;
        pnlGap.Location = new Point(660, 8);
        pnlGap.Name = "pnlGap";
        pnlGap.Size = new Size(12, 552);
        pnlGap.TabIndex = 1;
        // 
        // pnlLeft
        // 
        pnlLeft.Controls.Add(grid);
        pnlLeft.Controls.Add(pnlActions);
        pnlLeft.Controls.Add(pnlToolbar);
        pnlLeft.Controls.Add(pnlHeader);
        pnlLeft.Dock = DockStyle.Left;
        pnlLeft.BackColor = Color.White;
        pnlLeft.BorderStyle = BorderStyle.FixedSingle;
        pnlLeft.Padding = new Padding(16, 12, 16, 8);
        pnlLeft.Location = new Point(0, 8);
        pnlLeft.Name = "pnlLeft";
        pnlLeft.Size = new Size(660, 552);
        pnlLeft.TabIndex = 2;
        // 
        // grid
        // 
        grid.Dock = DockStyle.Fill;
        grid.Location = new Point(16, 120);
        grid.Name = "grid";
        grid.Size = new Size(626, 374);
        grid.TabIndex = 0;
        grid.CurrentCellChanged += grid_CurrentCellChanged;
        grid.CellDoubleClick += grid_CellDoubleClick;
        // 
        // pnlActions
        // 
        pnlActions.Controls.Add(lblCount);
        pnlActions.Controls.Add(btnToggle);
        pnlActions.Controls.Add(btnEdit);
        pnlActions.Controls.Add(btnAdd);
        pnlActions.Dock = DockStyle.Bottom;
        pnlActions.Location = new Point(16, 494);
        pnlActions.Name = "pnlActions";
        pnlActions.Size = new Size(626, 48);
        pnlActions.TabIndex = 1;
        // 
        // lblCount
        // 
        lblCount.AutoSize = true;
        lblCount.ForeColor = Color.FromArgb(98, 112, 120);
        lblCount.Location = new Point(0, 18);
        lblCount.Name = "lblCount";
        lblCount.TabIndex = 0;
        lblCount.Text = "";
        // 
        // btnToggle
        // 
        btnToggle.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnToggle.Location = new Point(294, 11);
        btnToggle.Name = "btnToggle";
        btnToggle.Size = new Size(100, 30);
        btnToggle.TabIndex = 1;
        btnToggle.Text = "Switch off";
        btnToggle.Click += btnToggle_Click;
        // 
        // btnEdit
        // 
        btnEdit.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnEdit.Location = new Point(404, 11);
        btnEdit.Name = "btnEdit";
        btnEdit.Size = new Size(100, 30);
        btnEdit.TabIndex = 2;
        btnEdit.Text = "Edit...";
        btnEdit.Click += btnEdit_Click;
        // 
        // btnAdd
        // 
        btnAdd.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnAdd.Location = new Point(514, 11);
        btnAdd.Name = "btnAdd";
        btnAdd.Size = new Size(112, 30);
        btnAdd.TabIndex = 3;
        btnAdd.Text = "Add item...";
        btnAdd.Click += btnAdd_Click;
        // 
        // pnlToolbar
        // 
        pnlToolbar.Controls.Add(lblSearch);
        pnlToolbar.Controls.Add(txtSearch);
        pnlToolbar.Controls.Add(lblCategory);
        pnlToolbar.Controls.Add(cboCategory);
        pnlToolbar.Controls.Add(chkLow);
        pnlToolbar.Controls.Add(chkInactive);
        pnlToolbar.Dock = DockStyle.Top;
        pnlToolbar.Location = new Point(16, 64);
        pnlToolbar.Name = "pnlToolbar";
        pnlToolbar.Size = new Size(626, 56);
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
        txtSearch.PlaceholderText = "Item or category";
        txtSearch.Location = new Point(0, 22);
        txtSearch.Name = "txtSearch";
        txtSearch.Size = new Size(180, 23);
        txtSearch.TabIndex = 1;
        txtSearch.TextChanged += FilterChanged;
        // 
        // lblCategory
        // 
        lblCategory.AutoSize = true;
        lblCategory.ForeColor = Color.FromArgb(98, 112, 120);
        lblCategory.Location = new Point(192, 2);
        lblCategory.Name = "lblCategory";
        lblCategory.TabIndex = 2;
        lblCategory.Text = "Category";
        // 
        // cboCategory
        // 
        cboCategory.DropDownStyle = ComboBoxStyle.DropDownList;
        cboCategory.Location = new Point(192, 22);
        cboCategory.Name = "cboCategory";
        cboCategory.Size = new Size(150, 23);
        cboCategory.TabIndex = 3;
        cboCategory.SelectedIndexChanged += FilterChanged;
        // 
        // chkLow
        // 
        chkLow.AutoSize = true;
        chkLow.Location = new Point(356, 23);
        chkLow.Name = "chkLow";
        chkLow.TabIndex = 4;
        chkLow.Text = "Low stock only";
        chkLow.CheckedChanged += FilterChanged;
        // 
        // chkInactive
        // 
        chkInactive.AutoSize = true;
        chkInactive.Location = new Point(476, 23);
        chkInactive.Name = "chkInactive";
        chkInactive.TabIndex = 5;
        chkInactive.Text = "Show switched off";
        chkInactive.CheckedChanged += FilterChanged;
        // 
        // pnlHeader
        // 
        pnlHeader.Controls.Add(lblTitle);
        pnlHeader.Controls.Add(lblSubtitle);
        pnlHeader.Dock = DockStyle.Top;
        pnlHeader.Location = new Point(16, 12);
        pnlHeader.Name = "pnlHeader";
        pnlHeader.Size = new Size(626, 52);
        pnlHeader.TabIndex = 3;
        // 
        // lblTitle
        // 
        lblTitle.AutoSize = true;
        lblTitle.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
        lblTitle.Location = new Point(0, 0);
        lblTitle.Name = "lblTitle";
        lblTitle.TabIndex = 0;
        lblTitle.Text = "Inventory";
        // 
        // lblSubtitle
        // 
        lblSubtitle.AutoSize = true;
        lblSubtitle.ForeColor = Color.FromArgb(98, 112, 120);
        lblSubtitle.Location = new Point(1, 26);
        lblSubtitle.Name = "lblSubtitle";
        lblSubtitle.TabIndex = 1;
        lblSubtitle.Text = "Stock is the sum of its movements; it is never typed.";
        // 
        // InventoryTab
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        Size = new Size(1080, 560);
        Controls.Add(pnlRight);
        Controls.Add(pnlGap);
        Controls.Add(pnlLeft);
        Name = "InventoryTab";
        ((System.ComponentModel.ISupportInitialize)gridMoves).EndInit();
        ((System.ComponentModel.ISupportInitialize)grid).EndInit();
        pnlRight.ResumeLayout(false);
        pnlRight.PerformLayout();
        pnlMoveActions.ResumeLayout(false);
        pnlMoveActions.PerformLayout();
        pnlMoveHeader.ResumeLayout(false);
        pnlMoveHeader.PerformLayout();
        pnlGap.ResumeLayout(false);
        pnlGap.PerformLayout();
        pnlLeft.ResumeLayout(false);
        pnlLeft.PerformLayout();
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

    private Panel pnlRight;
    private DataGridView gridMoves;
    private Panel pnlMoveActions;
    private Button btnMove;
    private Panel pnlMoveHeader;
    private Label lblItemHint;
    private Label lblItem;
    private Panel pnlGap;
    private Panel pnlLeft;
    private DataGridView grid;
    private Panel pnlActions;
    private Label lblCount;
    private Button btnToggle;
    private Button btnEdit;
    private Button btnAdd;
    private Panel pnlToolbar;
    private Label lblSearch;
    private TextBox txtSearch;
    private Label lblCategory;
    private ComboBox cboCategory;
    private CheckBox chkLow;
    private CheckBox chkInactive;
    private Panel pnlHeader;
    private Label lblTitle;
    private Label lblSubtitle;
}
