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
        pnlCard = new Panel();
        grid = new DataGridView();
        pnlFooter = new Panel();
        pnlToolbar = new Panel();
        pnlHeader = new Panel();
        lblTitle = new Label();
        lblSubtitle = new Label();
        txtSearch = new TextBox();
        cboStatus = new ComboBox();
        cboType = new ComboBox();
        lblFrom = new Label();
        dtpFrom = new DateTimePicker();
        lblTo = new Label();
        dtpTo = new DateTimePicker();
        btnRecord = new Button();
        lblCount = new Label();
        lblRule = new Label();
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
        grid.Size = new Size(1046, 300);
        grid.TabIndex = 0;
        grid.CellDoubleClick += grid_CellDoubleClick;
        grid.SelectionChanged += grid_SelectionChanged;
        grid.CellContentClick += grid_CellContentClick;
        // 
        // pnlFooter
        // 
        pnlFooter.Controls.Add(lblCount);
        pnlFooter.Controls.Add(lblRule);
        pnlFooter.Dock = DockStyle.Bottom;
        pnlFooter.Location = new Point(16, 500);
        pnlFooter.Name = "pnlFooter";
        pnlFooter.Size = new Size(1046, 44);
        pnlFooter.TabIndex = 1;
        // 
        // pnlToolbar
        // 
        pnlToolbar.Controls.Add(txtSearch);
        pnlToolbar.Controls.Add(cboStatus);
        pnlToolbar.Controls.Add(cboType);
        pnlToolbar.Controls.Add(lblFrom);
        pnlToolbar.Controls.Add(dtpFrom);
        pnlToolbar.Controls.Add(lblTo);
        pnlToolbar.Controls.Add(dtpTo);
        pnlToolbar.Controls.Add(btnRecord);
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
        lblTitle.Text = "Charges && payments";
        // 
        // lblSubtitle
        // 
        lblSubtitle.ForeColor = Color.FromArgb(98, 112, 120);
        lblSubtitle.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        lblSubtitle.Location = new Point(1, 28);
        lblSubtitle.Name = "lblSubtitle";
        lblSubtitle.Size = new Size(1040, 24);
        lblSubtitle.TabIndex = 1;
        lblSubtitle.Text = "Direct enrollment collects the first membership payment in the enrollment view. This is the collection point for renewals and all later charge types; no partial payments.";
        // 
        // txtSearch
        // 
        txtSearch.PlaceholderText = "Search athlete";
        txtSearch.Location = new Point(0, 8);
        txtSearch.Name = "txtSearch";
        txtSearch.Size = new Size(180, 23);
        txtSearch.TabIndex = 0;
        txtSearch.TextChanged += FilterChanged;
        // 
        // cboStatus
        // 
        cboStatus.DropDownStyle = ComboBoxStyle.DropDownList;
        cboStatus.Location = new Point(190, 8);
        cboStatus.Name = "cboStatus";
        cboStatus.Size = new Size(140, 23);
        cboStatus.TabIndex = 1;
        cboStatus.SelectedIndexChanged += FilterChanged;
        // 
        // cboType
        // 
        cboType.DropDownStyle = ComboBoxStyle.DropDownList;
        cboType.Location = new Point(340, 8);
        cboType.Name = "cboType";
        cboType.Size = new Size(170, 23);
        cboType.TabIndex = 2;
        cboType.SelectedIndexChanged += FilterChanged;
        // 
        // lblFrom
        // 
        lblFrom.AutoSize = true;
        lblFrom.ForeColor = Color.FromArgb(98, 112, 120);
        lblFrom.Location = new Point(522, 11);
        lblFrom.Name = "lblFrom";
        lblFrom.TabIndex = 3;
        lblFrom.Text = "From";
        // 
        // dtpFrom
        // 
        dtpFrom.Format = DateTimePickerFormat.Short;
        dtpFrom.ShowCheckBox = true;
        dtpFrom.Checked = false;
        dtpFrom.Location = new Point(558, 8);
        dtpFrom.Name = "dtpFrom";
        dtpFrom.Size = new Size(126, 23);
        dtpFrom.TabIndex = 4;
        dtpFrom.ValueChanged += FilterChanged;
        // 
        // lblTo
        // 
        lblTo.AutoSize = true;
        lblTo.ForeColor = Color.FromArgb(98, 112, 120);
        lblTo.Location = new Point(692, 11);
        lblTo.Name = "lblTo";
        lblTo.TabIndex = 5;
        lblTo.Text = "to";
        // 
        // dtpTo
        // 
        dtpTo.Format = DateTimePickerFormat.Short;
        dtpTo.ShowCheckBox = true;
        dtpTo.Checked = false;
        dtpTo.Location = new Point(712, 8);
        dtpTo.Name = "dtpTo";
        dtpTo.Size = new Size(126, 23);
        dtpTo.TabIndex = 6;
        dtpTo.ValueChanged += FilterChanged;
        // 
        // btnRecord
        // 
        btnRecord.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnRecord.Location = new Point(896, 4);
        btnRecord.Name = "btnRecord";
        btnRecord.Size = new Size(150, 32);
        btnRecord.TabIndex = 7;
        btnRecord.Text = "Record payment";
        btnRecord.Click += btnRecord_Click;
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
        // lblRule
        // 
        lblRule.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        lblRule.ForeColor = Color.FromArgb(98, 112, 120);
        lblRule.TextAlign = ContentAlignment.TopRight;
        lblRule.Location = new Point(580, 12);
        lblRule.Name = "lblRule";
        lblRule.Size = new Size(466, 20);
        lblRule.TabIndex = 1;
        lblRule.Text = "Due / paid dates filter on payment date for paid charges, due date otherwise.";
        // 
        // PaymentsTab
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        Size = new Size(1080, 560);
        Controls.Add(pnlCard);
        Name = "PaymentsTab";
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
    private ComboBox cboStatus;
    private ComboBox cboType;
    private Label lblFrom;
    private DateTimePicker dtpFrom;
    private Label lblTo;
    private DateTimePicker dtpTo;
    private Button btnRecord;
    private Label lblCount;
    private Label lblRule;
}
