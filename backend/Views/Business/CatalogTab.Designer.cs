namespace NTA_CRMS.Views.Business;

partial class CatalogTab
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
        btnToggle = new Button();
        btnEdit = new Button();
        pnlToolbar = new Panel();
        lblKind = new Label();
        lblKindHint = new Label();
        btnAdd = new Button();
        pnlGap = new Panel();
        pnlKinds = new Panel();
        lstKinds = new ListBox();
        lblKinds = new Label();
        ((System.ComponentModel.ISupportInitialize)grid).BeginInit();
        pnlCard.SuspendLayout();
        pnlActions.SuspendLayout();
        pnlToolbar.SuspendLayout();
        pnlGap.SuspendLayout();
        pnlKinds.SuspendLayout();
        SuspendLayout();
        // 
        // pnlCard
        // 
        pnlCard.Controls.Add(grid);
        pnlCard.Controls.Add(pnlActions);
        pnlCard.Controls.Add(pnlToolbar);
        pnlCard.Dock = DockStyle.Fill;
        pnlCard.BackColor = Color.White;
        pnlCard.BorderStyle = BorderStyle.FixedSingle;
        pnlCard.Padding = new Padding(16, 12, 16, 8);
        pnlCard.Location = new Point(222, 8);
        pnlCard.Name = "pnlCard";
        pnlCard.Size = new Size(858, 552);
        pnlCard.TabIndex = 0;
        // 
        // grid
        // 
        grid.Dock = DockStyle.Fill;
        grid.Location = new Point(16, 80);
        grid.Name = "grid";
        grid.Size = new Size(824, 418);
        grid.TabIndex = 0;
        grid.CellDoubleClick += grid_CellDoubleClick;
        grid.CurrentCellChanged += grid_CurrentCellChanged;
        // 
        // pnlActions
        // 
        pnlActions.Controls.Add(lblCount);
        pnlActions.Controls.Add(btnToggle);
        pnlActions.Controls.Add(btnEdit);
        pnlActions.Dock = DockStyle.Bottom;
        pnlActions.Location = new Point(16, 498);
        pnlActions.Name = "pnlActions";
        pnlActions.Size = new Size(824, 44);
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
        // btnToggle
        // 
        btnToggle.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnToggle.Location = new Point(540, 8);
        btnToggle.Name = "btnToggle";
        btnToggle.Size = new Size(140, 30);
        btnToggle.TabIndex = 1;
        btnToggle.Text = "Deactivate";
        btnToggle.Click += btnToggle_Click;
        // 
        // btnEdit
        // 
        btnEdit.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnEdit.Location = new Point(690, 8);
        btnEdit.Name = "btnEdit";
        btnEdit.Size = new Size(134, 30);
        btnEdit.TabIndex = 2;
        btnEdit.Text = "Edit";
        btnEdit.Click += btnEdit_Click;
        // 
        // pnlToolbar
        // 
        pnlToolbar.Controls.Add(lblKind);
        pnlToolbar.Controls.Add(lblKindHint);
        pnlToolbar.Controls.Add(btnAdd);
        pnlToolbar.Dock = DockStyle.Top;
        pnlToolbar.Location = new Point(16, 12);
        pnlToolbar.Name = "pnlToolbar";
        pnlToolbar.Size = new Size(824, 68);
        pnlToolbar.TabIndex = 2;
        // 
        // lblKind
        // 
        lblKind.AutoSize = true;
        lblKind.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
        lblKind.Location = new Point(0, 0);
        lblKind.Name = "lblKind";
        lblKind.TabIndex = 0;
        lblKind.Text = "";
        // 
        // lblKindHint
        // 
        lblKindHint.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        lblKindHint.ForeColor = Color.FromArgb(98, 112, 120);
        lblKindHint.Location = new Point(1, 26);
        lblKindHint.Name = "lblKindHint";
        lblKindHint.Size = new Size(650, 40);
        lblKindHint.TabIndex = 1;
        lblKindHint.Text = "";
        // 
        // btnAdd
        // 
        btnAdd.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnAdd.Location = new Point(694, 4);
        btnAdd.Name = "btnAdd";
        btnAdd.Size = new Size(130, 30);
        btnAdd.TabIndex = 2;
        btnAdd.Text = "Add";
        btnAdd.Click += btnAdd_Click;
        // 
        // pnlGap
        // 
        pnlGap.Dock = DockStyle.Left;
        pnlGap.Location = new Point(210, 8);
        pnlGap.Name = "pnlGap";
        pnlGap.Size = new Size(12, 552);
        pnlGap.TabIndex = 1;
        // 
        // pnlKinds
        // 
        pnlKinds.Controls.Add(lstKinds);
        pnlKinds.Controls.Add(lblKinds);
        pnlKinds.Dock = DockStyle.Left;
        pnlKinds.BackColor = Color.White;
        pnlKinds.BorderStyle = BorderStyle.FixedSingle;
        pnlKinds.Padding = new Padding(8, 10, 8, 8);
        pnlKinds.Location = new Point(0, 8);
        pnlKinds.Name = "pnlKinds";
        pnlKinds.Size = new Size(210, 552);
        pnlKinds.TabIndex = 2;
        // 
        // lstKinds
        // 
        lstKinds.Dock = DockStyle.Fill;
        lstKinds.BorderStyle = BorderStyle.None;
        lstKinds.IntegralHeight = false;
        lstKinds.ItemHeight = 28;
        lstKinds.DrawMode = DrawMode.OwnerDrawFixed;
        lstKinds.Location = new Point(8, 40);
        lstKinds.Name = "lstKinds";
        lstKinds.Size = new Size(192, 500);
        lstKinds.TabIndex = 0;
        lstKinds.SelectedIndexChanged += lstKinds_SelectedIndexChanged;
        lstKinds.DrawItem += lstKinds_DrawItem;
        // 
        // lblKinds
        // 
        lblKinds.Dock = DockStyle.Top;
        lblKinds.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        lblKinds.ForeColor = Color.FromArgb(98, 112, 120);
        lblKinds.Location = new Point(8, 10);
        lblKinds.Name = "lblKinds";
        lblKinds.Size = new Size(192, 30);
        lblKinds.TabIndex = 1;
        lblKinds.Text = "CLUB CATALOG";
        // 
        // CatalogTab
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        Size = new Size(1080, 560);
        Controls.Add(pnlCard);
        Controls.Add(pnlGap);
        Controls.Add(pnlKinds);
        Name = "CatalogTab";
        ((System.ComponentModel.ISupportInitialize)grid).EndInit();
        pnlCard.ResumeLayout(false);
        pnlCard.PerformLayout();
        pnlActions.ResumeLayout(false);
        pnlActions.PerformLayout();
        pnlToolbar.ResumeLayout(false);
        pnlToolbar.PerformLayout();
        pnlGap.ResumeLayout(false);
        pnlGap.PerformLayout();
        pnlKinds.ResumeLayout(false);
        pnlKinds.PerformLayout();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Panel pnlCard;
    private DataGridView grid;
    private Panel pnlActions;
    private Label lblCount;
    private Button btnToggle;
    private Button btnEdit;
    private Panel pnlToolbar;
    private Label lblKind;
    private Label lblKindHint;
    private Button btnAdd;
    private Panel pnlGap;
    private Panel pnlKinds;
    private ListBox lstKinds;
    private Label lblKinds;
}
