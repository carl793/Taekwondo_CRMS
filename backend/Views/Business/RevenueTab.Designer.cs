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
        lblView = new Label();
        cboView = new ComboBox();
        lblViewHint = new Label();
        flpTiles = new FlowLayoutPanel();
        pnlToolbar = new Panel();
        lblPeriod = new Label();
        cboPeriod = new ComboBox();
        lblFrom = new Label();
        dtpFrom = new DateTimePicker();
        lblTo = new Label();
        dtpTo = new DateTimePicker();
        lblType = new Label();
        cboType = new ComboBox();
        lblMethod = new Label();
        cboMethod = new ComboBox();
        lblStaff = new Label();
        cboStaff = new ComboBox();
        btnClear = new Button();
        pnlHeader = new Panel();
        lblTitle = new Label();
        lblSubtitle = new Label();
        ((System.ComponentModel.ISupportInitialize)grid).BeginInit();
        pnlCard.SuspendLayout();
        pnlActions.SuspendLayout();
        pnlView.SuspendLayout();
        flpTiles.SuspendLayout();
        pnlToolbar.SuspendLayout();
        pnlHeader.SuspendLayout();
        SuspendLayout();
        // 
        // pnlCard
        // 
        pnlCard.Controls.Add(grid);
        pnlCard.Controls.Add(pnlActions);
        pnlCard.Controls.Add(pnlView);
        pnlCard.Controls.Add(flpTiles);
        pnlCard.Controls.Add(pnlToolbar);
        pnlCard.Controls.Add(pnlHeader);
        pnlCard.Dock = DockStyle.Fill;
        pnlCard.BackColor = Color.White;
        pnlCard.BorderStyle = BorderStyle.FixedSingle;
        pnlCard.Padding = new Padding(16, 12, 16, 8);
        pnlCard.Location = new Point(0, 8);
        pnlCard.Name = "pnlCard";
        pnlCard.Size = new Size(1080, 552);
        pnlCard.TabIndex = 0;
        // 
        // grid
        // 
        grid.Dock = DockStyle.Fill;
        grid.Location = new Point(16, 250);
        grid.Name = "grid";
        grid.Size = new Size(1046, 248);
        grid.TabIndex = 0;
        // 
        // pnlActions
        // 
        pnlActions.Controls.Add(lblCount);
        pnlActions.Dock = DockStyle.Bottom;
        pnlActions.Location = new Point(16, 498);
        pnlActions.Name = "pnlActions";
        pnlActions.Size = new Size(1046, 44);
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
        // pnlView
        // 
        pnlView.Controls.Add(lblView);
        pnlView.Controls.Add(cboView);
        pnlView.Controls.Add(lblViewHint);
        pnlView.Dock = DockStyle.Top;
        pnlView.Location = new Point(16, 210);
        pnlView.Name = "pnlView";
        pnlView.Size = new Size(1046, 40);
        pnlView.TabIndex = 2;
        // 
        // lblView
        // 
        lblView.AutoSize = true;
        lblView.ForeColor = Color.FromArgb(98, 112, 120);
        lblView.Location = new Point(0, 12);
        lblView.Name = "lblView";
        lblView.TabIndex = 0;
        lblView.Text = "Show";
        // 
        // cboView
        // 
        cboView.DropDownStyle = ComboBoxStyle.DropDownList;
        cboView.Location = new Point(44, 8);
        cboView.Name = "cboView";
        cboView.Size = new Size(240, 23);
        cboView.TabIndex = 1;
        cboView.SelectedIndexChanged += FilterChanged;
        // 
        // lblViewHint
        // 
        lblViewHint.AutoSize = true;
        lblViewHint.ForeColor = Color.FromArgb(98, 112, 120);
        lblViewHint.Location = new Point(298, 12);
        lblViewHint.Name = "lblViewHint";
        lblViewHint.TabIndex = 2;
        lblViewHint.Text = "";
        // 
        // flpTiles
        // 
        flpTiles.Dock = DockStyle.Top;
        flpTiles.WrapContents = false;
        flpTiles.Padding = new Padding(0, 4, 0, 4);
        flpTiles.Location = new Point(16, 122);
        flpTiles.Name = "flpTiles";
        flpTiles.Size = new Size(1046, 88);
        flpTiles.TabIndex = 3;
        // 
        // pnlToolbar
        // 
        pnlToolbar.Controls.Add(lblPeriod);
        pnlToolbar.Controls.Add(cboPeriod);
        pnlToolbar.Controls.Add(lblFrom);
        pnlToolbar.Controls.Add(dtpFrom);
        pnlToolbar.Controls.Add(lblTo);
        pnlToolbar.Controls.Add(dtpTo);
        pnlToolbar.Controls.Add(lblType);
        pnlToolbar.Controls.Add(cboType);
        pnlToolbar.Controls.Add(lblMethod);
        pnlToolbar.Controls.Add(cboMethod);
        pnlToolbar.Controls.Add(lblStaff);
        pnlToolbar.Controls.Add(cboStaff);
        pnlToolbar.Controls.Add(btnClear);
        pnlToolbar.Dock = DockStyle.Top;
        pnlToolbar.Location = new Point(16, 64);
        pnlToolbar.Name = "pnlToolbar";
        pnlToolbar.Size = new Size(1046, 58);
        pnlToolbar.TabIndex = 4;
        // 
        // lblPeriod
        // 
        lblPeriod.AutoSize = true;
        lblPeriod.ForeColor = Color.FromArgb(98, 112, 120);
        lblPeriod.Location = new Point(0, 2);
        lblPeriod.Name = "lblPeriod";
        lblPeriod.TabIndex = 0;
        lblPeriod.Text = "Period";
        // 
        // cboPeriod
        // 
        cboPeriod.DropDownStyle = ComboBoxStyle.DropDownList;
        cboPeriod.Location = new Point(0, 22);
        cboPeriod.Name = "cboPeriod";
        cboPeriod.Size = new Size(130, 23);
        cboPeriod.TabIndex = 1;
        cboPeriod.SelectedIndexChanged += cboPeriod_SelectedIndexChanged;
        // 
        // lblFrom
        // 
        lblFrom.AutoSize = true;
        lblFrom.ForeColor = Color.FromArgb(98, 112, 120);
        lblFrom.Location = new Point(142, 2);
        lblFrom.Name = "lblFrom";
        lblFrom.TabIndex = 2;
        lblFrom.Text = "Received from";
        // 
        // dtpFrom
        // 
        dtpFrom.Format = DateTimePickerFormat.Short;
        dtpFrom.ShowCheckBox = true;
        dtpFrom.Checked = false;
        dtpFrom.Location = new Point(142, 22);
        dtpFrom.Name = "dtpFrom";
        dtpFrom.Size = new Size(120, 23);
        dtpFrom.TabIndex = 3;
        dtpFrom.ValueChanged += Date_ValueChanged;
        // 
        // lblTo
        // 
        lblTo.AutoSize = true;
        lblTo.ForeColor = Color.FromArgb(98, 112, 120);
        lblTo.Location = new Point(274, 2);
        lblTo.Name = "lblTo";
        lblTo.TabIndex = 4;
        lblTo.Text = "To";
        // 
        // dtpTo
        // 
        dtpTo.Format = DateTimePickerFormat.Short;
        dtpTo.ShowCheckBox = true;
        dtpTo.Checked = false;
        dtpTo.Location = new Point(274, 22);
        dtpTo.Name = "dtpTo";
        dtpTo.Size = new Size(120, 23);
        dtpTo.TabIndex = 5;
        dtpTo.ValueChanged += Date_ValueChanged;
        // 
        // lblType
        // 
        lblType.AutoSize = true;
        lblType.ForeColor = Color.FromArgb(98, 112, 120);
        lblType.Location = new Point(406, 2);
        lblType.Name = "lblType";
        lblType.TabIndex = 6;
        lblType.Text = "Charge type";
        // 
        // cboType
        // 
        cboType.DropDownStyle = ComboBoxStyle.DropDownList;
        cboType.Location = new Point(406, 22);
        cboType.Name = "cboType";
        cboType.Size = new Size(160, 23);
        cboType.TabIndex = 7;
        cboType.SelectedIndexChanged += FilterChanged;
        // 
        // lblMethod
        // 
        lblMethod.AutoSize = true;
        lblMethod.ForeColor = Color.FromArgb(98, 112, 120);
        lblMethod.Location = new Point(578, 2);
        lblMethod.Name = "lblMethod";
        lblMethod.TabIndex = 8;
        lblMethod.Text = "Payment type";
        // 
        // cboMethod
        // 
        cboMethod.DropDownStyle = ComboBoxStyle.DropDownList;
        cboMethod.Location = new Point(578, 22);
        cboMethod.Name = "cboMethod";
        cboMethod.Size = new Size(120, 23);
        cboMethod.TabIndex = 9;
        cboMethod.SelectedIndexChanged += FilterChanged;
        // 
        // lblStaff
        // 
        lblStaff.AutoSize = true;
        lblStaff.ForeColor = Color.FromArgb(98, 112, 120);
        lblStaff.Location = new Point(710, 2);
        lblStaff.Name = "lblStaff";
        lblStaff.TabIndex = 10;
        lblStaff.Text = "Recorded by";
        // 
        // cboStaff
        // 
        cboStaff.DropDownStyle = ComboBoxStyle.DropDownList;
        cboStaff.Location = new Point(710, 22);
        cboStaff.Name = "cboStaff";
        cboStaff.Size = new Size(170, 23);
        cboStaff.TabIndex = 11;
        cboStaff.SelectedIndexChanged += FilterChanged;
        // 
        // btnClear
        // 
        btnClear.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnClear.Location = new Point(950, 20);
        btnClear.Name = "btnClear";
        btnClear.Size = new Size(96, 27);
        btnClear.TabIndex = 12;
        btnClear.Text = "Clear filters";
        btnClear.Click += btnClear_Click;
        // 
        // pnlHeader
        // 
        pnlHeader.Controls.Add(lblTitle);
        pnlHeader.Controls.Add(lblSubtitle);
        pnlHeader.Dock = DockStyle.Top;
        pnlHeader.Location = new Point(16, 12);
        pnlHeader.Name = "pnlHeader";
        pnlHeader.Size = new Size(1046, 52);
        pnlHeader.TabIndex = 5;
        // 
        // lblTitle
        // 
        lblTitle.AutoSize = true;
        lblTitle.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
        lblTitle.Location = new Point(0, 0);
        lblTitle.Name = "lblTitle";
        lblTitle.TabIndex = 0;
        lblTitle.Text = "Revenue";
        // 
        // lblSubtitle
        // 
        lblSubtitle.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        lblSubtitle.ForeColor = Color.FromArgb(98, 112, 120);
        lblSubtitle.Location = new Point(1, 26);
        lblSubtitle.Name = "lblSubtitle";
        lblSubtitle.Size = new Size(1040, 22);
        lblSubtitle.TabIndex = 1;
        lblSubtitle.Text = "";
        // 
        // RevenueTab
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        Size = new Size(1080, 560);
        Controls.Add(pnlCard);
        Name = "RevenueTab";
        ((System.ComponentModel.ISupportInitialize)grid).EndInit();
        pnlCard.ResumeLayout(false);
        pnlCard.PerformLayout();
        pnlActions.ResumeLayout(false);
        pnlActions.PerformLayout();
        pnlView.ResumeLayout(false);
        pnlView.PerformLayout();
        flpTiles.ResumeLayout(false);
        flpTiles.PerformLayout();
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
    private Panel pnlActions;
    private Label lblCount;
    private Panel pnlView;
    private Label lblView;
    private ComboBox cboView;
    private Label lblViewHint;
    private FlowLayoutPanel flpTiles;
    private Panel pnlToolbar;
    private Label lblPeriod;
    private ComboBox cboPeriod;
    private Label lblFrom;
    private DateTimePicker dtpFrom;
    private Label lblTo;
    private DateTimePicker dtpTo;
    private Label lblType;
    private ComboBox cboType;
    private Label lblMethod;
    private ComboBox cboMethod;
    private Label lblStaff;
    private ComboBox cboStaff;
    private Button btnClear;
    private Panel pnlHeader;
    private Label lblTitle;
    private Label lblSubtitle;
}
