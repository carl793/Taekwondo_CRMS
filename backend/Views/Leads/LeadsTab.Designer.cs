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
        lblCount = new Label();
        pnlFilters = new Panel();
        cboSource = new ComboBox();
        cboReason = new ComboBox();
        cboAssigned = new ComboBox();
        btnOpen = new Button();
        btnConvert = new Button();
        btnBookTrial = new Button();
        pnlToolbar = new Panel();
        txtSearch = new TextBox();
        flpStatus = new FlowLayoutPanel();
        btnAddLead = new Button();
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
        pnlFilters.Controls.Add(cboSource);
        pnlFilters.Controls.Add(cboReason);
        pnlFilters.Controls.Add(cboAssigned);
        pnlFilters.Controls.Add(btnOpen);
        pnlFilters.Controls.Add(btnConvert);
        pnlFilters.Controls.Add(btnBookTrial);
        pnlFilters.Dock = DockStyle.Top;
        pnlFilters.Location = new Point(20, 60);
        pnlFilters.Name = "pnlFilters";
        pnlFilters.Size = new Size(1038, 48);
        pnlFilters.TabIndex = 1;
        //
        // cboSource
        //
        cboSource.DropDownStyle = ComboBoxStyle.DropDownList;
        cboSource.Location = new Point(3, 12);
        cboSource.Name = "cboSource";
        cboSource.Size = new Size(150, 23);
        cboSource.TabIndex = 0;
        cboSource.SelectedIndexChanged += FilterChanged;
        //
        // cboReason
        //
        cboReason.DropDownStyle = ComboBoxStyle.DropDownList;
        cboReason.Location = new Point(167, 12);
        cboReason.Name = "cboReason";
        cboReason.Size = new Size(180, 23);
        cboReason.TabIndex = 1;
        cboReason.SelectedIndexChanged += FilterChanged;
        //
        // cboAssigned
        //
        cboAssigned.DropDownStyle = ComboBoxStyle.DropDownList;
        cboAssigned.Location = new Point(361, 12);
        cboAssigned.Name = "cboAssigned";
        cboAssigned.Size = new Size(170, 23);
        cboAssigned.TabIndex = 2;
        cboAssigned.SelectedIndexChanged += FilterChanged;
        //
        // btnOpen
        //
        btnOpen.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnOpen.Location = new Point(706, 7);
        btnOpen.Name = "btnOpen";
        btnOpen.Size = new Size(96, 34);
        btnOpen.TabIndex = 3;
        btnOpen.Text = "Open";
        btnOpen.Click += btnOpen_Click;
        //
        // btnConvert
        //
        btnConvert.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnConvert.Location = new Point(810, 7);
        btnConvert.Name = "btnConvert";
        btnConvert.Size = new Size(104, 34);
        btnConvert.TabIndex = 4;
        btnConvert.Text = "Convert";
        btnConvert.Click += btnConvert_Click;
        //
        // btnBookTrial
        //
        btnBookTrial.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnBookTrial.Location = new Point(922, 7);
        btnBookTrial.Name = "btnBookTrial";
        btnBookTrial.Size = new Size(116, 34);
        btnBookTrial.TabIndex = 5;
        btnBookTrial.Text = "Book trial";
        btnBookTrial.Click += btnBookTrial_Click;
        //
        // pnlToolbar
        //
        pnlToolbar.Controls.Add(txtSearch);
        pnlToolbar.Controls.Add(flpStatus);
        pnlToolbar.Controls.Add(btnAddLead);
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
        txtSearch.Size = new Size(230, 23);
        txtSearch.TabIndex = 0;
        txtSearch.TextChanged += FilterChanged;
        //
        // flpStatus
        //
        flpStatus.AutoSize = true;
        flpStatus.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        flpStatus.Location = new Point(250, 4);
        flpStatus.Name = "flpStatus";
        flpStatus.Padding = new Padding(5);
        flpStatus.Size = new Size(10, 10);
        flpStatus.TabIndex = 1;
        flpStatus.WrapContents = false;
        //
        // btnAddLead
        //
        btnAddLead.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnAddLead.Location = new Point(918, 7);
        btnAddLead.Name = "btnAddLead";
        btnAddLead.Size = new Size(120, 34);
        btnAddLead.TabIndex = 2;
        btnAddLead.Text = "Add lead";
        btnAddLead.Click += btnAddLead_Click;
        //
        // LeadsTab
        //
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        Controls.Add(pnlCard);
        Name = "LeadsTab";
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
    private ComboBox cboSource;
    private ComboBox cboReason;
    private ComboBox cboAssigned;
    private Button btnOpen;
    private Button btnConvert;
    private Button btnBookTrial;
    private Panel pnlToolbar;
    private TextBox txtSearch;
    private FlowLayoutPanel flpStatus;
    private Button btnAddLead;
}
