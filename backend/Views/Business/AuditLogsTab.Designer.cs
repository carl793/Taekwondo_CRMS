namespace NTA_CRMS.Views.Business;

partial class AuditLogsTab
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
        txtDetails = new TextBox();
        pnlActions = new Panel();
        lblCount = new Label();
        pnlToolbar = new Panel();
        lblFrom = new Label();
        dtpFrom = new DateTimePicker();
        lblTo = new Label();
        dtpTo = new DateTimePicker();
        lblUser = new Label();
        cboUser = new ComboBox();
        lblAction = new Label();
        cboAction = new ComboBox();
        lblScope = new Label();
        cboScope = new ComboBox();
        lblSearch = new Label();
        txtSearch = new TextBox();
        btnClear = new Button();
        pnlHeader = new Panel();
        lblTitle = new Label();
        lblSubtitle = new Label();
        ((System.ComponentModel.ISupportInitialize)grid).BeginInit();
        pnlCard.SuspendLayout();
        pnlActions.SuspendLayout();
        pnlToolbar.SuspendLayout();
        pnlHeader.SuspendLayout();
        SuspendLayout();
        // 
        // pnlCard
        // 
        pnlCard.Controls.Add(grid);
        pnlCard.Controls.Add(txtDetails);
        pnlCard.Controls.Add(pnlActions);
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
        grid.Location = new Point(16, 122);
        grid.Name = "grid";
        grid.Size = new Size(1046, 300);
        grid.TabIndex = 0;
        grid.CurrentCellChanged += grid_CurrentCellChanged;
        // 
        // txtDetails
        // 
        txtDetails.Dock = DockStyle.Bottom;
        txtDetails.Multiline = true;
        txtDetails.ReadOnly = true;
        txtDetails.ScrollBars = ScrollBars.Vertical;
        txtDetails.BackColor = Color.FromArgb(244, 246, 246);
        txtDetails.BorderStyle = BorderStyle.FixedSingle;
        txtDetails.Location = new Point(16, 422);
        txtDetails.Name = "txtDetails";
        txtDetails.Size = new Size(1046, 76);
        txtDetails.TabIndex = 1;
        // 
        // pnlActions
        // 
        pnlActions.Controls.Add(lblCount);
        pnlActions.Dock = DockStyle.Bottom;
        pnlActions.Location = new Point(16, 498);
        pnlActions.Name = "pnlActions";
        pnlActions.Size = new Size(1046, 44);
        pnlActions.TabIndex = 2;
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
        // pnlToolbar
        // 
        pnlToolbar.Controls.Add(lblFrom);
        pnlToolbar.Controls.Add(dtpFrom);
        pnlToolbar.Controls.Add(lblTo);
        pnlToolbar.Controls.Add(dtpTo);
        pnlToolbar.Controls.Add(lblUser);
        pnlToolbar.Controls.Add(cboUser);
        pnlToolbar.Controls.Add(lblAction);
        pnlToolbar.Controls.Add(cboAction);
        pnlToolbar.Controls.Add(lblScope);
        pnlToolbar.Controls.Add(cboScope);
        pnlToolbar.Controls.Add(lblSearch);
        pnlToolbar.Controls.Add(txtSearch);
        pnlToolbar.Controls.Add(btnClear);
        pnlToolbar.Dock = DockStyle.Top;
        pnlToolbar.Location = new Point(16, 64);
        pnlToolbar.Name = "pnlToolbar";
        pnlToolbar.Size = new Size(1046, 58);
        pnlToolbar.TabIndex = 3;
        // 
        // lblFrom
        // 
        lblFrom.AutoSize = true;
        lblFrom.ForeColor = Color.FromArgb(98, 112, 120);
        lblFrom.Location = new Point(0, 2);
        lblFrom.Name = "lblFrom";
        lblFrom.TabIndex = 0;
        lblFrom.Text = "From";
        // 
        // dtpFrom
        // 
        dtpFrom.Format = DateTimePickerFormat.Short;
        dtpFrom.ShowCheckBox = true;
        dtpFrom.Checked = false;
        dtpFrom.Location = new Point(0, 22);
        dtpFrom.Name = "dtpFrom";
        dtpFrom.Size = new Size(120, 23);
        dtpFrom.TabIndex = 1;
        dtpFrom.ValueChanged += FilterChanged;
        // 
        // lblTo
        // 
        lblTo.AutoSize = true;
        lblTo.ForeColor = Color.FromArgb(98, 112, 120);
        lblTo.Location = new Point(130, 2);
        lblTo.Name = "lblTo";
        lblTo.TabIndex = 2;
        lblTo.Text = "To";
        // 
        // dtpTo
        // 
        dtpTo.Format = DateTimePickerFormat.Short;
        dtpTo.ShowCheckBox = true;
        dtpTo.Checked = false;
        dtpTo.Location = new Point(130, 22);
        dtpTo.Name = "dtpTo";
        dtpTo.Size = new Size(120, 23);
        dtpTo.TabIndex = 3;
        dtpTo.ValueChanged += FilterChanged;
        // 
        // lblUser
        // 
        lblUser.AutoSize = true;
        lblUser.ForeColor = Color.FromArgb(98, 112, 120);
        lblUser.Location = new Point(262, 2);
        lblUser.Name = "lblUser";
        lblUser.TabIndex = 4;
        lblUser.Text = "Staff member";
        // 
        // cboUser
        // 
        cboUser.DropDownStyle = ComboBoxStyle.DropDownList;
        cboUser.Location = new Point(262, 22);
        cboUser.Name = "cboUser";
        cboUser.Size = new Size(170, 23);
        cboUser.TabIndex = 5;
        cboUser.SelectedIndexChanged += FilterChanged;
        // 
        // lblAction
        // 
        lblAction.AutoSize = true;
        lblAction.ForeColor = Color.FromArgb(98, 112, 120);
        lblAction.Location = new Point(444, 2);
        lblAction.Name = "lblAction";
        lblAction.TabIndex = 6;
        lblAction.Text = "Action";
        // 
        // cboAction
        // 
        cboAction.DropDownStyle = ComboBoxStyle.DropDownList;
        cboAction.Location = new Point(444, 22);
        cboAction.Name = "cboAction";
        cboAction.Size = new Size(160, 23);
        cboAction.TabIndex = 7;
        cboAction.SelectedIndexChanged += FilterChanged;
        // 
        // lblScope
        // 
        lblScope.AutoSize = true;
        lblScope.ForeColor = Color.FromArgb(98, 112, 120);
        lblScope.Location = new Point(616, 2);
        lblScope.Name = "lblScope";
        lblScope.TabIndex = 8;
        lblScope.Text = "Scope";
        // 
        // cboScope
        // 
        cboScope.DropDownStyle = ComboBoxStyle.DropDownList;
        cboScope.Location = new Point(616, 22);
        cboScope.Name = "cboScope";
        cboScope.Size = new Size(130, 23);
        cboScope.TabIndex = 9;
        cboScope.SelectedIndexChanged += FilterChanged;
        // 
        // lblSearch
        // 
        lblSearch.AutoSize = true;
        lblSearch.ForeColor = Color.FromArgb(98, 112, 120);
        lblSearch.Location = new Point(758, 2);
        lblSearch.Name = "lblSearch";
        lblSearch.TabIndex = 10;
        lblSearch.Text = "Search";
        // 
        // txtSearch
        // 
        txtSearch.PlaceholderText = "Record or details";
        txtSearch.Location = new Point(758, 22);
        txtSearch.Name = "txtSearch";
        txtSearch.Size = new Size(180, 23);
        txtSearch.TabIndex = 11;
        txtSearch.TextChanged += FilterChanged;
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
        pnlHeader.TabIndex = 4;
        // 
        // lblTitle
        // 
        lblTitle.AutoSize = true;
        lblTitle.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
        lblTitle.Location = new Point(0, 0);
        lblTitle.Name = "lblTitle";
        lblTitle.TabIndex = 0;
        lblTitle.Text = "Audit logs";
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
        // AuditLogsTab
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        Size = new Size(1080, 560);
        Controls.Add(pnlCard);
        Name = "AuditLogsTab";
        ((System.ComponentModel.ISupportInitialize)grid).EndInit();
        pnlCard.ResumeLayout(false);
        pnlCard.PerformLayout();
        pnlActions.ResumeLayout(false);
        pnlActions.PerformLayout();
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
    private TextBox txtDetails;
    private Panel pnlActions;
    private Label lblCount;
    private Panel pnlToolbar;
    private Label lblFrom;
    private DateTimePicker dtpFrom;
    private Label lblTo;
    private DateTimePicker dtpTo;
    private Label lblUser;
    private ComboBox cboUser;
    private Label lblAction;
    private ComboBox cboAction;
    private Label lblScope;
    private ComboBox cboScope;
    private Label lblSearch;
    private TextBox txtSearch;
    private Button btnClear;
    private Panel pnlHeader;
    private Label lblTitle;
    private Label lblSubtitle;
}
