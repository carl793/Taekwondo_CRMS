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
        pnlToolbar = new Panel();
        pnlHeader = new Panel();
        lblTitle = new Label();
        lblSubtitle = new Label();
        txtSearch = new TextBox();
        cboBelt = new ComboBox();
        cboMembership = new ComboBox();
        cboAgeCategory = new ComboBox();
        btnRegister = new Button();
        lblCount = new Label();
        lblHint = new Label();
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
        grid.Location = new Point(16, 120);
        grid.Name = "grid";
        grid.Size = new Size(1046, 380);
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
        pnlToolbar.Controls.Add(cboBelt);
        pnlToolbar.Controls.Add(cboMembership);
        pnlToolbar.Controls.Add(cboAgeCategory);
        pnlToolbar.Controls.Add(btnRegister);
        pnlToolbar.Dock = DockStyle.Top;
        pnlToolbar.Location = new Point(16, 70);
        pnlToolbar.Name = "pnlToolbar";
        pnlToolbar.Size = new Size(1046, 44);
        pnlToolbar.TabIndex = 2;
        // 
        // pnlHeader
        // 
        pnlHeader.Controls.Add(lblTitle);
        pnlHeader.Controls.Add(lblSubtitle);
        pnlHeader.Dock = DockStyle.Top;
        pnlHeader.Location = new Point(16, 12);
        pnlHeader.Name = "pnlHeader";
        pnlHeader.Size = new Size(1046, 56);
        pnlHeader.TabIndex = 3;
        // 
        // lblTitle
        // 
        lblTitle.AutoSize = true;
        lblTitle.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
        lblTitle.Location = new Point(0, 0);
        lblTitle.Name = "lblTitle";
        lblTitle.TabIndex = 0;
        lblTitle.Text = "Recently enrolled athletes";
        // 
        // lblSubtitle
        // 
        lblSubtitle.AutoSize = true;
        lblSubtitle.ForeColor = Color.FromArgb(98, 112, 120);
        lblSubtitle.Location = new Point(1, 28);
        lblSubtitle.Name = "lblSubtitle";
        lblSubtitle.TabIndex = 1;
        lblSubtitle.Text = "Newest enrollments first. Open a row to view the profile; age and weight categories are derived from birthdate and weight.";
        // 
        // txtSearch
        // 
        txtSearch.PlaceholderText = "Search athlete";
        txtSearch.Location = new Point(0, 8);
        txtSearch.Name = "txtSearch";
        txtSearch.Size = new Size(210, 23);
        txtSearch.TabIndex = 0;
        txtSearch.TextChanged += FilterChanged;
        // 
        // cboBelt
        // 
        cboBelt.DropDownStyle = ComboBoxStyle.DropDownList;
        cboBelt.Location = new Point(220, 8);
        cboBelt.Name = "cboBelt";
        cboBelt.Size = new Size(150, 23);
        cboBelt.TabIndex = 1;
        cboBelt.SelectedIndexChanged += FilterChanged;
        // 
        // cboMembership
        // 
        cboMembership.DropDownStyle = ComboBoxStyle.DropDownList;
        cboMembership.Location = new Point(380, 8);
        cboMembership.Name = "cboMembership";
        cboMembership.Size = new Size(190, 23);
        cboMembership.TabIndex = 2;
        cboMembership.SelectedIndexChanged += FilterChanged;
        // 
        // cboAgeCategory
        // 
        cboAgeCategory.DropDownStyle = ComboBoxStyle.DropDownList;
        cboAgeCategory.Location = new Point(580, 8);
        cboAgeCategory.Name = "cboAgeCategory";
        cboAgeCategory.Size = new Size(180, 23);
        cboAgeCategory.TabIndex = 3;
        cboAgeCategory.SelectedIndexChanged += FilterChanged;
        // 
        // btnRegister
        // 
        btnRegister.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnRegister.Location = new Point(866, 4);
        btnRegister.Name = "btnRegister";
        btnRegister.Size = new Size(180, 32);
        btnRegister.TabIndex = 4;
        btnRegister.Text = "Direct walk-in enrollment";
        btnRegister.Click += btnRegister_Click;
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
        lblHint.Location = new Point(546, 12);
        lblHint.Name = "lblHint";
        lblHint.Size = new Size(500, 20);
        lblHint.TabIndex = 1;
        lblHint.Text = "Inquired first? Use Convert on the lead instead, so the inquiry history is kept.";
        // 
        // RegistrationTab
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        Size = new Size(1080, 560);
        Controls.Add(pnlCard);
        Name = "RegistrationTab";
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
    private Panel pnlHeader;
    private Label lblTitle;
    private Label lblSubtitle;
    private TextBox txtSearch;
    private ComboBox cboBelt;
    private ComboBox cboMembership;
    private ComboBox cboAgeCategory;
    private Button btnRegister;
    private Label lblCount;
    private Label lblHint;
}
