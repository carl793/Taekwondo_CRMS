namespace NTA_CRMS.Views.Payments;

partial class PaymentsTab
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
        tblLayout = new TableLayoutPanel();
        pnlList = new Panel();
        grid = new DataGridView();
        pnlFooter = new Panel();
        lblCount = new Label();
        btnRefund = new Button();
        btnVoid = new Button();
        flpFilters = new FlowLayoutPanel();
        txtSearch = new TextBox();
        flpStatus = new FlowLayoutPanel();
        cboType = new ComboBox();
        btnDates = new Button();
        pnlCounter = new Panel();
        counter = new PaymentCounter();
        tblLayout.SuspendLayout();
        pnlList.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)grid).BeginInit();
        pnlFooter.SuspendLayout();
        flpFilters.SuspendLayout();
        pnlCounter.SuspendLayout();
        SuspendLayout();
        //
        // tblLayout
        //
        tblLayout.ColumnCount = 2;
        tblLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60.78F));
        tblLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 39.22F));
        tblLayout.Controls.Add(pnlList, 0, 0);
        tblLayout.Controls.Add(pnlCounter, 1, 0);
        tblLayout.Dock = DockStyle.Fill;
        tblLayout.Location = new Point(0, 8);
        tblLayout.Name = "tblLayout";
        tblLayout.RowCount = 1;
        tblLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        tblLayout.Size = new Size(1080, 552);
        tblLayout.TabIndex = 0;
        //
        // pnlList
        //
        pnlList.BackColor = Color.White;
        pnlList.BorderStyle = BorderStyle.FixedSingle;
        pnlList.Controls.Add(grid);
        pnlList.Controls.Add(pnlFooter);
        pnlList.Controls.Add(flpFilters);
        pnlList.Dock = DockStyle.Fill;
        pnlList.Location = new Point(0, 0);
        pnlList.Margin = new Padding(0, 0, 9, 0);
        pnlList.Name = "pnlList";
        pnlList.Padding = new Padding(18, 14, 18, 6);
        pnlList.Size = new Size(647, 552);
        pnlList.TabIndex = 0;
        //
        // grid
        //
        grid.Dock = DockStyle.Fill;
        grid.Location = new Point(18, 62);
        grid.Name = "grid";
        grid.Size = new Size(609, 434);
        grid.TabIndex = 1;
        grid.CellClick += grid_CellClick;
        grid.SelectionChanged += grid_SelectionChanged;
        grid.KeyDown += grid_KeyDown;
        //
        // pnlFooter
        //
        pnlFooter.Controls.Add(lblCount);
        pnlFooter.Controls.Add(btnRefund);
        pnlFooter.Controls.Add(btnVoid);
        pnlFooter.Dock = DockStyle.Bottom;
        pnlFooter.Location = new Point(18, 496);
        pnlFooter.Name = "pnlFooter";
        pnlFooter.Size = new Size(609, 48);
        pnlFooter.TabIndex = 2;
        //
        // lblCount
        //
        lblCount.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        lblCount.AutoEllipsis = true;
        lblCount.ForeColor = Color.FromArgb(98, 112, 120);
        lblCount.Location = new Point(2, 9);
        lblCount.Name = "lblCount";
        lblCount.Size = new Size(345, 34);
        lblCount.TabIndex = 0;
        lblCount.TextAlign = ContentAlignment.MiddleLeft;
        lblCount.UseMnemonic = false;
        //
        // btnRefund
        //
        btnRefund.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnRefund.Location = new Point(355, 9);
        btnRefund.Name = "btnRefund";
        btnRefund.Size = new Size(104, 34);
        btnRefund.TabIndex = 1;
        btnRefund.Text = "Refund";
        btnRefund.Visible = false;
        btnRefund.Click += btnRefund_Click;
        //
        // btnVoid
        //
        btnVoid.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnVoid.Location = new Point(469, 9);
        btnVoid.Name = "btnVoid";
        btnVoid.Size = new Size(140, 34);
        btnVoid.TabIndex = 2;
        btnVoid.Text = "Void charge";
        btnVoid.Click += btnVoid_Click;
        //
        // flpFilters
        //
        flpFilters.AutoSize = true;
        flpFilters.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        flpFilters.Controls.Add(txtSearch);
        flpFilters.Controls.Add(btnDates);
        flpFilters.Controls.Add(cboType);
        flpFilters.Controls.Add(flpStatus);
        flpFilters.Dock = DockStyle.Top;
        flpFilters.Location = new Point(18, 14);
        flpFilters.Name = "flpFilters";
        flpFilters.Padding = new Padding(0, 0, 0, 8);
        flpFilters.Size = new Size(609, 48);
        flpFilters.TabIndex = 0;
        //
        // txtSearch
        //
        txtSearch.Location = new Point(3, 9);
        txtSearch.Margin = new Padding(3, 9, 12, 8);
        txtSearch.Name = "txtSearch";
        txtSearch.PlaceholderText = "Search athlete";
        txtSearch.Size = new Size(186, 23);
        txtSearch.TabIndex = 0;
        txtSearch.TextChanged += FilterChanged;
        //
        // flpStatus
        //
        flpStatus.AutoSize = true;
        flpStatus.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        flpStatus.Location = new Point(0, 40);
        flpStatus.Margin = new Padding(0, 0, 0, 0);
        flpStatus.Name = "flpStatus";
        flpStatus.Padding = new Padding(5);
        flpStatus.Size = new Size(10, 40);
        flpStatus.TabIndex = 1;
        flpStatus.WrapContents = false;
        //
        // cboType
        //
        cboType.DropDownStyle = ComboBoxStyle.DropDownList;
        cboType.Location = new Point(379, 9);
        cboType.Margin = new Padding(3, 9, 12, 8);
        cboType.Name = "cboType";
        cboType.Size = new Size(150, 23);
        cboType.TabIndex = 2;
        cboType.SelectedIndexChanged += FilterChanged;
        //
        // btnDates
        //
        btnDates.Location = new Point(204, 9);
        btnDates.Margin = new Padding(3, 9, 12, 8);
        btnDates.Name = "btnDates";
        btnDates.Size = new Size(160, 23);
        btnDates.TabIndex = 3;
        btnDates.Text = "Any date";
        btnDates.TextAlign = ContentAlignment.MiddleLeft;
        //
        // pnlCounter
        //
        pnlCounter.BackColor = Color.White;
        pnlCounter.BorderStyle = BorderStyle.FixedSingle;
        pnlCounter.Controls.Add(counter);
        pnlCounter.Dock = DockStyle.Fill;
        pnlCounter.Location = new Point(665, 0);
        pnlCounter.Margin = new Padding(9, 0, 0, 0);
        pnlCounter.Name = "pnlCounter";
        pnlCounter.Padding = new Padding(18, 12, 18, 8);
        pnlCounter.Size = new Size(415, 552);
        pnlCounter.TabIndex = 1;
        //
        // counter
        //
        counter.Dock = DockStyle.Fill;
        counter.Location = new Point(18, 12);
        counter.Name = "counter";
        counter.Size = new Size(377, 530);
        counter.TabIndex = 0;
        //
        // PaymentsTab
        //
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        Controls.Add(tblLayout);
        Name = "PaymentsTab";
        Size = new Size(1080, 560);
        tblLayout.ResumeLayout(false);
        pnlList.ResumeLayout(false);
        pnlList.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)grid).EndInit();
        pnlFooter.ResumeLayout(false);
        flpFilters.ResumeLayout(false);
        flpFilters.PerformLayout();
        pnlCounter.ResumeLayout(false);
        ResumeLayout(false);
    }

    #endregion

    private TableLayoutPanel tblLayout;
    private Panel pnlList;
    private DataGridView grid;
    private Panel pnlFooter;
    private Label lblCount;
    private Button btnRefund;
    private Button btnVoid;
    private FlowLayoutPanel flpFilters;
    private TextBox txtSearch;
    private FlowLayoutPanel flpStatus;
    private ComboBox cboType;
    private Button btnDates;
    private Panel pnlCounter;
    private PaymentCounter counter;
}
