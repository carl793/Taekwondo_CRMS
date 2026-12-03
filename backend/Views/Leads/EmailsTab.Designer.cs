namespace NTA_CRMS.Views.Leads;

partial class EmailsTab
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
        cboTemplate = new ComboBox();
        btnSendAll = new Button();
        btnReview = new Button();
        pnlToolbar = new Panel();
        flpStatus = new FlowLayoutPanel();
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
        pnlFilters.Controls.Add(cboTemplate);
        pnlFilters.Controls.Add(btnSendAll);
        pnlFilters.Controls.Add(btnReview);
        pnlFilters.Dock = DockStyle.Top;
        pnlFilters.Location = new Point(20, 60);
        pnlFilters.Name = "pnlFilters";
        pnlFilters.Size = new Size(1038, 48);
        pnlFilters.TabIndex = 1;
        //
        // cboTemplate
        //
        cboTemplate.DropDownStyle = ComboBoxStyle.DropDownList;
        cboTemplate.Location = new Point(3, 12);
        cboTemplate.Name = "cboTemplate";
        cboTemplate.Size = new Size(240, 23);
        cboTemplate.TabIndex = 0;
        cboTemplate.SelectedIndexChanged += FilterChanged;
        //
        // btnSendAll
        //
        btnSendAll.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnSendAll.Location = new Point(746, 7);
        btnSendAll.Name = "btnSendAll";
        btnSendAll.Size = new Size(170, 34);
        btnSendAll.TabIndex = 1;
        btnSendAll.Text = "Send all approved";
        btnSendAll.Click += btnSendAll_Click;
        //
        // btnReview
        //
        btnReview.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnReview.Location = new Point(922, 7);
        btnReview.Name = "btnReview";
        btnReview.Size = new Size(116, 34);
        btnReview.TabIndex = 2;
        btnReview.Text = "Review";
        btnReview.Click += btnReview_Click;
        //
        // pnlToolbar
        //
        pnlToolbar.Controls.Add(flpStatus);
        pnlToolbar.Dock = DockStyle.Top;
        pnlToolbar.Location = new Point(20, 12);
        pnlToolbar.Name = "pnlToolbar";
        pnlToolbar.Size = new Size(1038, 48);
        pnlToolbar.TabIndex = 0;
        //
        // flpStatus
        //
        flpStatus.AutoSize = true;
        flpStatus.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        flpStatus.Location = new Point(0, 4);
        flpStatus.Name = "flpStatus";
        flpStatus.Padding = new Padding(5);
        flpStatus.Size = new Size(10, 10);
        flpStatus.TabIndex = 0;
        flpStatus.WrapContents = false;
        //
        // EmailsTab
        //
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        Controls.Add(pnlCard);
        Name = "EmailsTab";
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
    private ComboBox cboTemplate;
    private Button btnSendAll;
    private Button btnReview;
    private Panel pnlToolbar;
    private FlowLayoutPanel flpStatus;
}
