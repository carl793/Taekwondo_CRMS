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
        pnlFooter = new Panel();
        lblCount = new Label();
        btnEdit = new Button();
        pnlToolbar = new Panel();
        txtSearch = new TextBox();
        cboRole = new ComboBox();
        cboStatus = new ComboBox();
        btnAdd = new Button();
        pnlCard.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)grid).BeginInit();
        pnlFooter.SuspendLayout();
        pnlToolbar.SuspendLayout();
        SuspendLayout();
        //
        // pnlCard
        //
        pnlCard.BackColor = Color.White;
        pnlCard.BorderStyle = BorderStyle.FixedSingle;
        pnlCard.Controls.Add(grid);
        pnlCard.Controls.Add(pnlFooter);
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
        grid.Location = new Point(20, 60);
        grid.Name = "grid";
        grid.Size = new Size(1038, 436);
        grid.TabIndex = 1;
        grid.CellDoubleClick += grid_CellDoubleClick;
        grid.CurrentCellChanged += grid_CurrentCellChanged;
        //
        // pnlFooter
        //
        pnlFooter.Controls.Add(lblCount);
        pnlFooter.Controls.Add(btnEdit);
        pnlFooter.Dock = DockStyle.Bottom;
        pnlFooter.Location = new Point(20, 496);
        pnlFooter.Name = "pnlFooter";
        pnlFooter.Size = new Size(1038, 48);
        pnlFooter.TabIndex = 2;
        //
        // lblCount
        //
        lblCount.AutoSize = true;
        lblCount.ForeColor = Color.FromArgb(98, 112, 120);
        lblCount.Location = new Point(2, 16);
        lblCount.Name = "lblCount";
        lblCount.Size = new Size(0, 15);
        lblCount.TabIndex = 0;
        //
        // btnEdit
        //
        btnEdit.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnEdit.Location = new Point(918, 7);
        btnEdit.Name = "btnEdit";
        btnEdit.Size = new Size(120, 34);
        btnEdit.TabIndex = 1;
        btnEdit.Text = "Edit";
        btnEdit.Click += btnEdit_Click;
        //
        // pnlToolbar
        //
        pnlToolbar.Controls.Add(txtSearch);
        pnlToolbar.Controls.Add(cboRole);
        pnlToolbar.Controls.Add(cboStatus);
        pnlToolbar.Controls.Add(btnAdd);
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
        txtSearch.PlaceholderText = "Search name or email";
        txtSearch.Size = new Size(230, 23);
        txtSearch.TabIndex = 0;
        txtSearch.TextChanged += FilterChanged;
        //
        // cboRole
        //
        cboRole.DropDownStyle = ComboBoxStyle.DropDownList;
        cboRole.Location = new Point(251, 12);
        cboRole.Name = "cboRole";
        cboRole.Size = new Size(150, 23);
        cboRole.TabIndex = 1;
        cboRole.SelectedIndexChanged += FilterChanged;
        //
        // cboStatus
        //
        cboStatus.DropDownStyle = ComboBoxStyle.DropDownList;
        cboStatus.Location = new Point(419, 12);
        cboStatus.Name = "cboStatus";
        cboStatus.Size = new Size(150, 23);
        cboStatus.TabIndex = 2;
        cboStatus.SelectedIndexChanged += FilterChanged;
        //
        // btnAdd
        //
        btnAdd.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnAdd.Location = new Point(898, 7);
        btnAdd.Name = "btnAdd";
        btnAdd.Size = new Size(140, 34);
        btnAdd.TabIndex = 3;
        btnAdd.Text = "Add staff";
        btnAdd.Click += btnAdd_Click;
        //
        // PeopleTab
        //
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        Controls.Add(pnlCard);
        Name = "PeopleTab";
        Size = new Size(1080, 560);
        pnlCard.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)grid).EndInit();
        pnlFooter.ResumeLayout(false);
        pnlFooter.PerformLayout();
        pnlToolbar.ResumeLayout(false);
        pnlToolbar.PerformLayout();
        ResumeLayout(false);
    }

    #endregion

    private Panel pnlCard;
    private DataGridView grid;
    private Panel pnlFooter;
    private Label lblCount;
    private Button btnEdit;
    private Panel pnlToolbar;
    private TextBox txtSearch;
    private ComboBox cboRole;
    private ComboBox cboStatus;
    private Button btnAdd;
}
