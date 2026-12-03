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
        btnEdit = new Button();
        btnToggle = new Button();
        pnlToolbar = new Panel();
        txtSearch = new TextBox();
        cboCategory = new ComboBox();
        chkLow = new CheckBox();
        chkInactive = new CheckBox();
        pnlHeader = new Panel();
        lblTitle = new Label();
        btnAdd = new Button();
        pnlRight.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)gridMoves).BeginInit();
        pnlMoveActions.SuspendLayout();
        pnlMoveHeader.SuspendLayout();
        pnlLeft.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)grid).BeginInit();
        pnlActions.SuspendLayout();
        pnlToolbar.SuspendLayout();
        pnlHeader.SuspendLayout();
        SuspendLayout();
        //
        // pnlRight
        //
        pnlRight.BackColor = Color.White;
        pnlRight.BorderStyle = BorderStyle.FixedSingle;
        pnlRight.Controls.Add(gridMoves);
        pnlRight.Controls.Add(pnlMoveActions);
        pnlRight.Controls.Add(pnlMoveHeader);
        pnlRight.Dock = DockStyle.Fill;
        pnlRight.Location = new Point(652, 8);
        pnlRight.Name = "pnlRight";
        pnlRight.Padding = new Padding(18, 14, 18, 6);
        pnlRight.Size = new Size(428, 552);
        pnlRight.TabIndex = 2;
        //
        // gridMoves
        //
        gridMoves.Dock = DockStyle.Fill;
        gridMoves.Location = new Point(18, 72);
        gridMoves.Name = "gridMoves";
        gridMoves.Size = new Size(390, 426);
        gridMoves.TabIndex = 1;
        //
        // pnlMoveActions
        //
        pnlMoveActions.Controls.Add(btnMove);
        pnlMoveActions.Dock = DockStyle.Bottom;
        pnlMoveActions.Location = new Point(18, 498);
        pnlMoveActions.Name = "pnlMoveActions";
        pnlMoveActions.Size = new Size(390, 48);
        pnlMoveActions.TabIndex = 2;
        //
        // btnMove
        //
        btnMove.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnMove.Location = new Point(220, 9);
        btnMove.Name = "btnMove";
        btnMove.Size = new Size(170, 34);
        btnMove.TabIndex = 0;
        btnMove.Text = "Record movement";
        btnMove.Click += btnMove_Click;
        //
        // pnlMoveHeader
        //
        pnlMoveHeader.Controls.Add(lblItemHint);
        pnlMoveHeader.Controls.Add(lblItem);
        pnlMoveHeader.Dock = DockStyle.Top;
        pnlMoveHeader.Location = new Point(18, 14);
        pnlMoveHeader.Name = "pnlMoveHeader";
        pnlMoveHeader.Size = new Size(390, 58);
        pnlMoveHeader.TabIndex = 0;
        //
        // lblItemHint
        //
        lblItemHint.Dock = DockStyle.Fill;
        lblItemHint.ForeColor = Color.FromArgb(98, 112, 120);
        lblItemHint.Location = new Point(0, 30);
        lblItemHint.Name = "lblItemHint";
        lblItemHint.Size = new Size(390, 28);
        lblItemHint.TabIndex = 1;
        lblItemHint.UseMnemonic = false;
        //
        // lblItem
        //
        lblItem.AutoEllipsis = true;
        lblItem.Dock = DockStyle.Top;
        lblItem.Font = new Font("Segoe UI", 13F, FontStyle.Bold);
        lblItem.Location = new Point(0, 0);
        lblItem.Name = "lblItem";
        lblItem.Size = new Size(390, 30);
        lblItem.TabIndex = 0;
        lblItem.Text = "Movements";
        lblItem.UseMnemonic = false;
        //
        // pnlGap
        //
        pnlGap.Dock = DockStyle.Left;
        pnlGap.Location = new Point(640, 8);
        pnlGap.Name = "pnlGap";
        pnlGap.Size = new Size(12, 552);
        pnlGap.TabIndex = 1;
        //
        // pnlLeft
        //
        pnlLeft.BackColor = Color.White;
        pnlLeft.BorderStyle = BorderStyle.FixedSingle;
        pnlLeft.Controls.Add(grid);
        pnlLeft.Controls.Add(pnlActions);
        pnlLeft.Controls.Add(pnlToolbar);
        pnlLeft.Controls.Add(pnlHeader);
        pnlLeft.Dock = DockStyle.Left;
        pnlLeft.Location = new Point(0, 8);
        pnlLeft.Name = "pnlLeft";
        pnlLeft.Padding = new Padding(18, 14, 18, 6);
        pnlLeft.Size = new Size(640, 552);
        pnlLeft.TabIndex = 0;
        //
        // grid
        //
        grid.Dock = DockStyle.Fill;
        grid.Location = new Point(18, 104);
        grid.Name = "grid";
        grid.Size = new Size(602, 394);
        grid.TabIndex = 2;
        grid.CurrentCellChanged += grid_CurrentCellChanged;
        grid.CellDoubleClick += grid_CellDoubleClick;
        //
        // pnlActions
        //
        pnlActions.Controls.Add(lblCount);
        pnlActions.Controls.Add(btnEdit);
        pnlActions.Controls.Add(btnToggle);
        pnlActions.Dock = DockStyle.Bottom;
        pnlActions.Location = new Point(18, 498);
        pnlActions.Name = "pnlActions";
        pnlActions.Size = new Size(602, 48);
        pnlActions.TabIndex = 3;
        //
        // lblCount
        //
        lblCount.AutoSize = true;
        lblCount.ForeColor = Color.FromArgb(98, 112, 120);
        lblCount.Location = new Point(2, 18);
        lblCount.Name = "lblCount";
        lblCount.Size = new Size(0, 15);
        lblCount.TabIndex = 0;
        //
        // btnEdit
        //
        btnEdit.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnEdit.Location = new Point(378, 9);
        btnEdit.Name = "btnEdit";
        btnEdit.Size = new Size(96, 34);
        btnEdit.TabIndex = 1;
        btnEdit.Text = "Edit";
        btnEdit.Click += btnEdit_Click;
        //
        // btnToggle
        //
        btnToggle.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnToggle.Location = new Point(482, 9);
        btnToggle.Name = "btnToggle";
        btnToggle.Size = new Size(120, 34);
        btnToggle.TabIndex = 2;
        btnToggle.Text = "Switch off";
        btnToggle.Click += btnToggle_Click;
        //
        // pnlToolbar
        //
        pnlToolbar.Controls.Add(txtSearch);
        pnlToolbar.Controls.Add(cboCategory);
        pnlToolbar.Controls.Add(chkLow);
        pnlToolbar.Controls.Add(chkInactive);
        pnlToolbar.Dock = DockStyle.Top;
        pnlToolbar.Location = new Point(18, 58);
        pnlToolbar.Name = "pnlToolbar";
        pnlToolbar.Size = new Size(602, 46);
        pnlToolbar.TabIndex = 1;
        //
        // txtSearch
        //
        txtSearch.Location = new Point(3, 10);
        txtSearch.Name = "txtSearch";
        txtSearch.PlaceholderText = "Search items";
        txtSearch.Size = new Size(150, 23);
        txtSearch.TabIndex = 0;
        txtSearch.TextChanged += FilterChanged;
        //
        // cboCategory
        //
        cboCategory.DropDownStyle = ComboBoxStyle.DropDownList;
        cboCategory.Location = new Point(171, 10);
        cboCategory.Name = "cboCategory";
        cboCategory.Size = new Size(130, 23);
        cboCategory.TabIndex = 1;
        cboCategory.SelectedIndexChanged += FilterChanged;
        //
        // chkLow
        //
        chkLow.AutoSize = true;
        chkLow.Location = new Point(317, 12);
        chkLow.Name = "chkLow";
        chkLow.Size = new Size(103, 19);
        chkLow.TabIndex = 2;
        chkLow.Text = "Needs reorder";
        chkLow.CheckedChanged += FilterChanged;
        //
        // chkInactive
        //
        chkInactive.AutoSize = true;
        chkInactive.Location = new Point(444, 12);
        chkInactive.Name = "chkInactive";
        chkInactive.Size = new Size(120, 19);
        chkInactive.TabIndex = 3;
        chkInactive.Text = "Show switched off";
        chkInactive.CheckedChanged += FilterChanged;
        //
        // pnlHeader
        //
        pnlHeader.Controls.Add(lblTitle);
        pnlHeader.Controls.Add(btnAdd);
        pnlHeader.Dock = DockStyle.Top;
        pnlHeader.Location = new Point(18, 14);
        pnlHeader.Name = "pnlHeader";
        pnlHeader.Size = new Size(602, 44);
        pnlHeader.TabIndex = 0;
        //
        // lblTitle
        //
        lblTitle.AutoSize = true;
        lblTitle.Font = new Font("Segoe UI", 13F, FontStyle.Bold);
        lblTitle.Location = new Point(0, 7);
        lblTitle.Name = "lblTitle";
        lblTitle.Size = new Size(50, 23);
        lblTitle.TabIndex = 0;
        lblTitle.Text = "Items";
        //
        // btnAdd
        //
        btnAdd.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnAdd.Location = new Point(490, 2);
        btnAdd.Name = "btnAdd";
        btnAdd.Size = new Size(112, 34);
        btnAdd.TabIndex = 1;
        btnAdd.Text = "Add item";
        btnAdd.Click += btnAdd_Click;
        //
        // InventoryTab
        //
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        Controls.Add(pnlRight);
        Controls.Add(pnlGap);
        Controls.Add(pnlLeft);
        Name = "InventoryTab";
        Size = new Size(1080, 560);
        pnlRight.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)gridMoves).EndInit();
        pnlMoveActions.ResumeLayout(false);
        pnlMoveHeader.ResumeLayout(false);
        pnlLeft.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)grid).EndInit();
        pnlActions.ResumeLayout(false);
        pnlActions.PerformLayout();
        pnlToolbar.ResumeLayout(false);
        pnlToolbar.PerformLayout();
        pnlHeader.ResumeLayout(false);
        pnlHeader.PerformLayout();
        ResumeLayout(false);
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
    private Button btnEdit;
    private Button btnToggle;
    private Panel pnlToolbar;
    private TextBox txtSearch;
    private ComboBox cboCategory;
    private CheckBox chkLow;
    private CheckBox chkInactive;
    private Panel pnlHeader;
    private Label lblTitle;
    private Button btnAdd;
}
