namespace NTA_CRMS.Views.Athletes;

partial class RegistrationTab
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
        pnlFilters = new Panel();
        cboBelt = new ComboBox();
        cboAgeCategory = new ComboBox();
        cboWeightCategory = new ComboBox();
        btnOpen = new Button();
        btnSuspend = new Button();
        pnlToolbar = new Panel();
        txtSearch = new TextBox();
        cboMembership = new ComboBox();
        btnRegister = new Button();
        ((System.ComponentModel.ISupportInitialize)grid).BeginInit();
        pnlCard.SuspendLayout();
        pnlFooter.SuspendLayout();
        pnlFilters.SuspendLayout();
        pnlToolbar.SuspendLayout();
        SuspendLayout();
        //
        // pnlCard
        //
        pnlCard.BackColor = Color.White;
        pnlCard.BorderStyle = BorderStyle.FixedSingle;
        pnlCard.Controls.Add(grid);
        pnlCard.Controls.Add(pnlFooter);
        pnlCard.Controls.Add(pnlFilters);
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
        grid.CellDoubleClick += grid_CellDoubleClick;
        grid.SelectionChanged += grid_SelectionChanged;
        //
        // pnlFooter
        //
        pnlFooter.Controls.Add(lblCount);
        pnlFooter.Dock = DockStyle.Bottom;
        pnlFooter.Location = new Point(20, 512);
        pnlFooter.Name = "pnlFooter";
        pnlFooter.Size = new Size(1038, 32);
        pnlFooter.TabIndex = 3;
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
        // pnlFilters
        //
        pnlFilters.Controls.Add(cboBelt);
        pnlFilters.Controls.Add(cboAgeCategory);
        pnlFilters.Controls.Add(cboWeightCategory);
        pnlFilters.Controls.Add(btnOpen);
        pnlFilters.Controls.Add(btnSuspend);
        pnlFilters.Dock = DockStyle.Top;
        pnlFilters.Location = new Point(20, 60);
        pnlFilters.Name = "pnlFilters";
        pnlFilters.Size = new Size(1038, 48);
        pnlFilters.TabIndex = 1;
        //
        // cboBelt
        //
        cboBelt.DropDownStyle = ComboBoxStyle.DropDownList;
        cboBelt.Location = new Point(3, 12);
        cboBelt.Name = "cboBelt";
        cboBelt.Size = new Size(160, 23);
        cboBelt.TabIndex = 0;
        cboBelt.SelectedIndexChanged += FilterChanged;
        //
        // cboAgeCategory
        //
        cboAgeCategory.DropDownStyle = ComboBoxStyle.DropDownList;
        cboAgeCategory.Location = new Point(177, 12);
        cboAgeCategory.Name = "cboAgeCategory";
        cboAgeCategory.Size = new Size(190, 23);
        cboAgeCategory.TabIndex = 1;
        cboAgeCategory.SelectedIndexChanged += FilterChanged;
        //
        // cboWeightCategory
        //
        cboWeightCategory.DropDownStyle = ComboBoxStyle.DropDownList;
        cboWeightCategory.Location = new Point(381, 12);
        cboWeightCategory.Name = "cboWeightCategory";
        cboWeightCategory.Size = new Size(210, 23);
        cboWeightCategory.TabIndex = 2;
        cboWeightCategory.SelectedIndexChanged += FilterChanged;
        //
        // btnOpen
        //
        btnOpen.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnOpen.Location = new Point(778, 7);
        btnOpen.Name = "btnOpen";
        btnOpen.Size = new Size(130, 34);
        btnOpen.TabIndex = 3;
        btnOpen.Text = "Open profile";
        btnOpen.Click += btnOpen_Click;
        //
        // btnSuspend
        //
        btnSuspend.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnSuspend.Location = new Point(914, 7);
        btnSuspend.Name = "btnSuspend";
        btnSuspend.Size = new Size(124, 34);
        btnSuspend.TabIndex = 4;
        btnSuspend.Text = "Suspend";
        btnSuspend.Click += btnSuspend_Click;
        //
        // pnlToolbar
        //
        pnlToolbar.Controls.Add(txtSearch);
        pnlToolbar.Controls.Add(cboMembership);
        pnlToolbar.Controls.Add(btnRegister);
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
        txtSearch.PlaceholderText = "Search name or contact";
        txtSearch.Size = new Size(240, 23);
        txtSearch.TabIndex = 0;
        txtSearch.TextChanged += FilterChanged;
        //
        // cboMembership
        //
        cboMembership.DropDownStyle = ComboBoxStyle.DropDownList;
        cboMembership.Location = new Point(259, 12);
        cboMembership.Name = "cboMembership";
        cboMembership.Size = new Size(200, 23);
        cboMembership.TabIndex = 1;
        cboMembership.SelectedIndexChanged += FilterChanged;
        //
        // btnRegister
        //
        btnRegister.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnRegister.Location = new Point(886, 7);
        btnRegister.Name = "btnRegister";
        btnRegister.Size = new Size(152, 34);
        btnRegister.TabIndex = 2;
        btnRegister.Text = "Enroll walk-in";
        btnRegister.Click += btnRegister_Click;
        //
        // RegistrationTab
        //
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        Controls.Add(pnlCard);
        Name = "RegistrationTab";
        Size = new Size(1080, 560);
        ((System.ComponentModel.ISupportInitialize)grid).EndInit();
        pnlCard.ResumeLayout(false);
        pnlFooter.ResumeLayout(false);
        pnlFooter.PerformLayout();
        pnlFilters.ResumeLayout(false);
        pnlToolbar.ResumeLayout(false);
        pnlToolbar.PerformLayout();
        ResumeLayout(false);
    }

    #endregion

    private Panel pnlCard;
    private DataGridView grid;
    private Panel pnlFooter;
    private Label lblCount;
    private Panel pnlFilters;
    private ComboBox cboBelt;
    private ComboBox cboAgeCategory;
    private ComboBox cboWeightCategory;
    private Button btnOpen;
    private Button btnSuspend;
    private Panel pnlToolbar;
    private TextBox txtSearch;
    private ComboBox cboMembership;
    private Button btnRegister;
}
