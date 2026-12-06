namespace NTA_CRMS.Views.Business;

partial class RevenueTab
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
        pnlView = new Panel();
        cboView = new ComboBox();
        pnlGap = new Panel();
        pnlStrip = new Panel();
        flpTiles = new FlowLayoutPanel();
        lblStripTitle = new Label();
        pnlToolbar = new Panel();
        cboPeriod = new ComboBox();
        btnDates = new Button();
        cboType = new ComboBox();
        cboMethod = new ComboBox();
        cboStaff = new ComboBox();
        cboBranches = new ComboBox();
        btnClear = new Button();
        pnlCard.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)grid).BeginInit();
        pnlActions.SuspendLayout();
        pnlView.SuspendLayout();
        pnlStrip.SuspendLayout();
        pnlToolbar.SuspendLayout();
        SuspendLayout();
        //
        // pnlCard
        //
        pnlCard.BackColor = Color.White;
        pnlCard.BorderStyle = BorderStyle.FixedSingle;
        pnlCard.Controls.Add(grid);
        pnlCard.Controls.Add(pnlActions);
        pnlCard.Controls.Add(pnlView);
        pnlCard.Dock = DockStyle.Fill;
        pnlCard.Location = new Point(0, 184);
        pnlCard.Name = "pnlCard";
        pnlCard.Padding = new Padding(20, 8, 20, 6);
        pnlCard.Size = new Size(1080, 376);
        pnlCard.TabIndex = 3;
        //
        // grid
        //
        grid.Dock = DockStyle.Fill;
        grid.Location = new Point(20, 56);
        grid.Name = "grid";
        grid.Size = new Size(1038, 282);
        grid.TabIndex = 1;
        //
        // pnlActions
        //
        pnlActions.Controls.Add(lblCount);
        pnlActions.Dock = DockStyle.Bottom;
        pnlActions.Location = new Point(20, 338);
        pnlActions.Name = "pnlActions";
        pnlActions.Size = new Size(1038, 30);
        pnlActions.TabIndex = 2;
        //
        // lblCount
        //
        lblCount.AutoSize = true;
        lblCount.ForeColor = Color.FromArgb(98, 112, 120);
        lblCount.Location = new Point(2, 8);
        lblCount.Name = "lblCount";
        lblCount.Size = new Size(0, 15);
        lblCount.TabIndex = 0;
        //
        // pnlView
        //
        pnlView.Controls.Add(cboView);
        pnlView.Controls.Add(cboBranches);
        pnlView.Dock = DockStyle.Top;
        pnlView.Location = new Point(20, 8);
        pnlView.Name = "pnlView";
        pnlView.Size = new Size(1038, 48);
        pnlView.TabIndex = 0;
        //
        // cboView
        //
        cboView.DropDownStyle = ComboBoxStyle.DropDownList;
        cboView.Location = new Point(3, 12);
        cboView.Name = "cboView";
        cboView.Size = new Size(260, 23);
        cboView.TabIndex = 0;
        cboView.SelectedIndexChanged += FilterChanged;
        //
        // cboBranches
        //
        cboBranches.DropDownStyle = ComboBoxStyle.DropDownList;
        cboBranches.Location = new Point(281, 12);
        cboBranches.Name = "cboBranches";
        cboBranches.Size = new Size(220, 23);
        cboBranches.TabIndex = 1;
        cboBranches.Visible = false;
        cboBranches.SelectedIndexChanged += FilterChanged;
        //
        // pnlGap
        //
        pnlGap.Dock = DockStyle.Top;
        pnlGap.Location = new Point(0, 170);
        pnlGap.Name = "pnlGap";
        pnlGap.Size = new Size(1080, 14);
        pnlGap.TabIndex = 2;
        //
        // pnlStrip
        //
        pnlStrip.BackColor = Color.White;
        pnlStrip.BorderStyle = BorderStyle.FixedSingle;
        pnlStrip.Controls.Add(flpTiles);
        pnlStrip.Controls.Add(lblStripTitle);
        pnlStrip.Dock = DockStyle.Top;
        pnlStrip.Location = new Point(0, 56);
        pnlStrip.Name = "pnlStrip";
        pnlStrip.Padding = new Padding(20, 12, 20, 10);
        pnlStrip.Size = new Size(1080, 114);
        pnlStrip.TabIndex = 1;
        //
        // flpTiles
        //
        flpTiles.Dock = DockStyle.Fill;
        flpTiles.Location = new Point(20, 34);
        flpTiles.Name = "flpTiles";
        flpTiles.Size = new Size(1038, 68);
        flpTiles.TabIndex = 1;
        flpTiles.WrapContents = false;
        //
        // lblStripTitle
        //
        lblStripTitle.Dock = DockStyle.Top;
        lblStripTitle.Font = new Font("Segoe UI", 7.5F, FontStyle.Bold);
        lblStripTitle.Location = new Point(20, 12);
        lblStripTitle.Name = "lblStripTitle";
        lblStripTitle.Size = new Size(1038, 22);
        lblStripTitle.TabIndex = 0;
        lblStripTitle.Text = "Money";
        //
        // pnlToolbar
        //
        pnlToolbar.Controls.Add(cboPeriod);
        pnlToolbar.Controls.Add(btnDates);
        pnlToolbar.Controls.Add(cboType);
        pnlToolbar.Controls.Add(cboMethod);
        pnlToolbar.Controls.Add(cboStaff);
        pnlToolbar.Controls.Add(btnClear);
        pnlToolbar.Dock = DockStyle.Top;
        pnlToolbar.Location = new Point(0, 8);
        pnlToolbar.Name = "pnlToolbar";
        pnlToolbar.Size = new Size(1080, 48);
        pnlToolbar.TabIndex = 0;
        //
        // cboPeriod
        //
        cboPeriod.DropDownStyle = ComboBoxStyle.DropDownList;
        cboPeriod.Location = new Point(5, 10);
        cboPeriod.Name = "cboPeriod";
        cboPeriod.Size = new Size(140, 23);
        cboPeriod.TabIndex = 0;
        cboPeriod.SelectedIndexChanged += cboPeriod_SelectedIndexChanged;
        //
        // btnDates
        //
        btnDates.Location = new Point(163, 10);
        btnDates.Name = "btnDates";
        btnDates.Size = new Size(190, 23);
        btnDates.TabIndex = 1;
        btnDates.Text = "Any date";
        btnDates.TextAlign = ContentAlignment.MiddleLeft;
        //
        // cboType
        //
        cboType.DropDownStyle = ComboBoxStyle.DropDownList;
        cboType.Location = new Point(371, 10);
        cboType.Name = "cboType";
        cboType.Size = new Size(160, 23);
        cboType.TabIndex = 2;
        cboType.SelectedIndexChanged += FilterChanged;
        //
        // cboMethod
        //
        cboMethod.DropDownStyle = ComboBoxStyle.DropDownList;
        cboMethod.Location = new Point(549, 10);
        cboMethod.Name = "cboMethod";
        cboMethod.Size = new Size(150, 23);
        cboMethod.TabIndex = 3;
        cboMethod.SelectedIndexChanged += FilterChanged;
        //
        // cboStaff
        //
        cboStaff.DropDownStyle = ComboBoxStyle.DropDownList;
        cboStaff.Location = new Point(717, 10);
        cboStaff.Name = "cboStaff";
        cboStaff.Size = new Size(160, 23);
        cboStaff.TabIndex = 4;
        cboStaff.SelectedIndexChanged += FilterChanged;
        //
        // btnClear
        //
        btnClear.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnClear.Location = new Point(956, 5);
        btnClear.Name = "btnClear";
        btnClear.Size = new Size(120, 34);
        btnClear.TabIndex = 5;
        btnClear.Text = "Clear filters";
        btnClear.Click += btnClear_Click;
        //
        // RevenueTab
        //
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        Controls.Add(pnlCard);
        Controls.Add(pnlGap);
        Controls.Add(pnlStrip);
        Controls.Add(pnlToolbar);
        Name = "RevenueTab";
        Size = new Size(1080, 560);
        pnlCard.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)grid).EndInit();
        pnlActions.ResumeLayout(false);
        pnlActions.PerformLayout();
        pnlView.ResumeLayout(false);
        pnlStrip.ResumeLayout(false);
        pnlToolbar.ResumeLayout(false);
        ResumeLayout(false);
    }

    #endregion

    private Panel pnlCard;
    private DataGridView grid;
    private Panel pnlActions;
    private Label lblCount;
    private Panel pnlView;
    private ComboBox cboView;
    private Panel pnlGap;
    private Panel pnlStrip;
    private FlowLayoutPanel flpTiles;
    private Label lblStripTitle;
    private Panel pnlToolbar;
    private ComboBox cboPeriod;
    private Button btnDates;
    private ComboBox cboType;
    private ComboBox cboMethod;
    private ComboBox cboStaff;
    private ComboBox cboBranches;
    private Button btnClear;
}
