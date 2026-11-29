namespace NTA_CRMS.Views.Development;

partial class RetentionTab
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
        btnEmail = new Button();
        btnProfile = new Button();
        btnDismiss = new Button();
        btnAction = new Button();
        pnlToolbar = new Panel();
        lblSearch = new Label();
        txtSearch = new TextBox();
        lblStatus = new Label();
        cboStatus = new ComboBox();
        lblReason = new Label();
        cboReason = new ComboBox();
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
        grid.Location = new Point(16, 136);
        grid.Name = "grid";
        grid.Size = new Size(1046, 264);
        grid.TabIndex = 0;
        grid.CurrentCellChanged += grid_CurrentCellChanged;
        grid.CellDoubleClick += grid_CellDoubleClick;
        // 
        // txtDetails
        // 
        txtDetails.Dock = DockStyle.Bottom;
        txtDetails.Multiline = true;
        txtDetails.ReadOnly = true;
        txtDetails.ScrollBars = ScrollBars.Vertical;
        txtDetails.BorderStyle = BorderStyle.FixedSingle;
        txtDetails.Location = new Point(16, 400);
        txtDetails.Name = "txtDetails";
        txtDetails.Size = new Size(1046, 96);
        txtDetails.TabIndex = 1;
        // 
        // pnlActions
        // 
        pnlActions.Controls.Add(lblCount);
        pnlActions.Controls.Add(btnEmail);
        pnlActions.Controls.Add(btnProfile);
        pnlActions.Controls.Add(btnDismiss);
        pnlActions.Controls.Add(btnAction);
        pnlActions.Dock = DockStyle.Bottom;
        pnlActions.Location = new Point(16, 496);
        pnlActions.Name = "pnlActions";
        pnlActions.Size = new Size(1046, 48);
        pnlActions.TabIndex = 2;
        // 
        // lblCount
        // 
        lblCount.AutoSize = true;
        lblCount.ForeColor = Color.FromArgb(98, 112, 120);
        lblCount.Location = new Point(0, 18);
        lblCount.Name = "lblCount";
        lblCount.TabIndex = 0;
        lblCount.Text = "";
        // 
        // btnEmail
        // 
        btnEmail.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnEmail.Location = new Point(436, 11);
        btnEmail.Name = "btnEmail";
        btnEmail.Size = new Size(130, 30);
        btnEmail.TabIndex = 1;
        btnEmail.Text = "Review email...";
        btnEmail.Click += btnEmail_Click;
        // 
        // btnProfile
        // 
        btnProfile.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnProfile.Location = new Point(576, 11);
        btnProfile.Name = "btnProfile";
        btnProfile.Size = new Size(120, 30);
        btnProfile.TabIndex = 2;
        btnProfile.Text = "Open profile";
        btnProfile.Click += btnProfile_Click;
        // 
        // btnDismiss
        // 
        btnDismiss.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnDismiss.Location = new Point(706, 11);
        btnDismiss.Name = "btnDismiss";
        btnDismiss.Size = new Size(120, 30);
        btnDismiss.TabIndex = 3;
        btnDismiss.Text = "Dismiss...";
        btnDismiss.Click += btnDismiss_Click;
        // 
        // btnAction
        // 
        btnAction.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnAction.Location = new Point(836, 11);
        btnAction.Name = "btnAction";
        btnAction.Size = new Size(210, 30);
        btnAction.TabIndex = 4;
        btnAction.Text = "Log action...";
        btnAction.Click += btnAction_Click;
        // 
        // pnlToolbar
        // 
        pnlToolbar.Controls.Add(lblSearch);
        pnlToolbar.Controls.Add(txtSearch);
        pnlToolbar.Controls.Add(lblStatus);
        pnlToolbar.Controls.Add(cboStatus);
        pnlToolbar.Controls.Add(lblReason);
        pnlToolbar.Controls.Add(cboReason);
        pnlToolbar.Dock = DockStyle.Top;
        pnlToolbar.Location = new Point(16, 80);
        pnlToolbar.Name = "pnlToolbar";
        pnlToolbar.Size = new Size(1046, 56);
        pnlToolbar.TabIndex = 3;
        // 
        // lblSearch
        // 
        lblSearch.AutoSize = true;
        lblSearch.ForeColor = Color.FromArgb(98, 112, 120);
        lblSearch.Location = new Point(0, 2);
        lblSearch.Name = "lblSearch";
        lblSearch.TabIndex = 0;
        lblSearch.Text = "Search";
        // 
        // txtSearch
        // 
        txtSearch.PlaceholderText = "Athlete name";
        txtSearch.Location = new Point(0, 22);
        txtSearch.Name = "txtSearch";
        txtSearch.Size = new Size(220, 23);
        txtSearch.TabIndex = 1;
        txtSearch.TextChanged += FilterChanged;
        // 
        // lblStatus
        // 
        lblStatus.AutoSize = true;
        lblStatus.ForeColor = Color.FromArgb(98, 112, 120);
        lblStatus.Location = new Point(232, 2);
        lblStatus.Name = "lblStatus";
        lblStatus.TabIndex = 2;
        lblStatus.Text = "Status";
        // 
        // cboStatus
        // 
        cboStatus.DropDownStyle = ComboBoxStyle.DropDownList;
        cboStatus.Location = new Point(232, 22);
        cboStatus.Name = "cboStatus";
        cboStatus.Size = new Size(190, 23);
        cboStatus.TabIndex = 3;
        cboStatus.SelectedIndexChanged += FilterChanged;
        // 
        // lblReason
        // 
        lblReason.AutoSize = true;
        lblReason.ForeColor = Color.FromArgb(98, 112, 120);
        lblReason.Location = new Point(434, 2);
        lblReason.Name = "lblReason";
        lblReason.TabIndex = 4;
        lblReason.Text = "Reason";
        // 
        // cboReason
        // 
        cboReason.DropDownStyle = ComboBoxStyle.DropDownList;
        cboReason.Location = new Point(434, 22);
        cboReason.Name = "cboReason";
        cboReason.Size = new Size(190, 23);
        cboReason.TabIndex = 5;
        cboReason.SelectedIndexChanged += FilterChanged;
        // 
        // pnlHeader
        // 
        pnlHeader.Controls.Add(lblTitle);
        pnlHeader.Controls.Add(lblSubtitle);
        pnlHeader.Dock = DockStyle.Top;
        pnlHeader.Location = new Point(16, 12);
        pnlHeader.Name = "pnlHeader";
        pnlHeader.Size = new Size(1046, 68);
        pnlHeader.TabIndex = 4;
        // 
        // lblTitle
        // 
        lblTitle.AutoSize = true;
        lblTitle.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
        lblTitle.Location = new Point(0, 0);
        lblTitle.Name = "lblTitle";
        lblTitle.TabIndex = 0;
        lblTitle.Text = "At-risk athletes";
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
        // RetentionTab
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        Size = new Size(1080, 560);
        Controls.Add(pnlCard);
        Name = "RetentionTab";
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
    private Button btnEmail;
    private Button btnProfile;
    private Button btnDismiss;
    private Button btnAction;
    private Panel pnlToolbar;
    private Label lblSearch;
    private TextBox txtSearch;
    private Label lblStatus;
    private ComboBox cboStatus;
    private Label lblReason;
    private ComboBox cboReason;
    private Panel pnlHeader;
    private Label lblTitle;
    private Label lblSubtitle;
}
