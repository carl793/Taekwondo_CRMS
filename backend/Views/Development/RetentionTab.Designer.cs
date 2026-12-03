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
        pnlDetails = new Panel();
        txtDetails = new TextBox();
        pnlFooter = new Panel();
        lblCount = new Label();
        pnlActions = new Panel();
        btnProfile = new Button();
        btnEmail = new Button();
        btnDismiss = new Button();
        pnlToolbar = new Panel();
        txtSearch = new TextBox();
        cboStatus = new ComboBox();
        cboReason = new ComboBox();
        btnAction = new Button();
        ((System.ComponentModel.ISupportInitialize)grid).BeginInit();
        pnlCard.SuspendLayout();
        pnlDetails.SuspendLayout();
        pnlFooter.SuspendLayout();
        pnlActions.SuspendLayout();
        pnlToolbar.SuspendLayout();
        SuspendLayout();
        //
        // pnlCard
        //
        pnlCard.BackColor = Color.White;
        pnlCard.BorderStyle = BorderStyle.FixedSingle;
        pnlCard.Controls.Add(grid);
        pnlCard.Controls.Add(pnlDetails);
        pnlCard.Controls.Add(pnlFooter);
        pnlCard.Controls.Add(pnlActions);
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
        grid.Size = new Size(1038, 302);
        grid.TabIndex = 2;
        grid.CurrentCellChanged += grid_CurrentCellChanged;
        grid.CellDoubleClick += grid_CellDoubleClick;
        //
        // pnlDetails
        //
        pnlDetails.Controls.Add(txtDetails);
        pnlDetails.Dock = DockStyle.Bottom;
        pnlDetails.Location = new Point(20, 410);
        pnlDetails.Name = "pnlDetails";
        pnlDetails.Padding = new Padding(0, 10, 0, 0);
        pnlDetails.Size = new Size(1038, 104);
        pnlDetails.TabIndex = 3;
        //
        // txtDetails
        //
        txtDetails.Dock = DockStyle.Fill;
        txtDetails.Location = new Point(0, 10);
        txtDetails.Multiline = true;
        txtDetails.Name = "txtDetails";
        txtDetails.ReadOnly = true;
        txtDetails.ScrollBars = ScrollBars.Vertical;
        txtDetails.Size = new Size(1038, 94);
        txtDetails.TabIndex = 0;
        //
        // pnlFooter
        //
        pnlFooter.Controls.Add(lblCount);
        pnlFooter.Dock = DockStyle.Bottom;
        pnlFooter.Location = new Point(20, 514);
        pnlFooter.Name = "pnlFooter";
        pnlFooter.Size = new Size(1038, 30);
        pnlFooter.TabIndex = 4;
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
        // pnlActions
        //
        pnlActions.Controls.Add(btnProfile);
        pnlActions.Controls.Add(btnEmail);
        pnlActions.Controls.Add(btnDismiss);
        pnlActions.Dock = DockStyle.Top;
        pnlActions.Location = new Point(20, 60);
        pnlActions.Name = "pnlActions";
        pnlActions.Size = new Size(1038, 48);
        pnlActions.TabIndex = 1;
        //
        // btnProfile
        //
        btnProfile.Location = new Point(3, 7);
        btnProfile.Name = "btnProfile";
        btnProfile.Size = new Size(128, 34);
        btnProfile.TabIndex = 0;
        btnProfile.Text = "Open profile";
        btnProfile.Click += btnProfile_Click;
        //
        // btnEmail
        //
        btnEmail.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnEmail.Location = new Point(788, 7);
        btnEmail.Name = "btnEmail";
        btnEmail.Size = new Size(130, 34);
        btnEmail.TabIndex = 1;
        btnEmail.Text = "Review email";
        btnEmail.Click += btnEmail_Click;
        //
        // btnDismiss
        //
        btnDismiss.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnDismiss.Location = new Point(926, 7);
        btnDismiss.Name = "btnDismiss";
        btnDismiss.Size = new Size(112, 34);
        btnDismiss.TabIndex = 2;
        btnDismiss.Text = "Dismiss";
        btnDismiss.Click += btnDismiss_Click;
        //
        // pnlToolbar
        //
        pnlToolbar.Controls.Add(txtSearch);
        pnlToolbar.Controls.Add(cboStatus);
        pnlToolbar.Controls.Add(cboReason);
        pnlToolbar.Controls.Add(btnAction);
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
        txtSearch.PlaceholderText = "Search athlete";
        txtSearch.Size = new Size(220, 23);
        txtSearch.TabIndex = 0;
        txtSearch.TextChanged += FilterChanged;
        //
        // cboStatus
        //
        cboStatus.DropDownStyle = ComboBoxStyle.DropDownList;
        cboStatus.Location = new Point(241, 12);
        cboStatus.Name = "cboStatus";
        cboStatus.Size = new Size(210, 23);
        cboStatus.TabIndex = 1;
        cboStatus.SelectedIndexChanged += FilterChanged;
        //
        // cboReason
        //
        cboReason.DropDownStyle = ComboBoxStyle.DropDownList;
        cboReason.Location = new Point(469, 12);
        cboReason.Name = "cboReason";
        cboReason.Size = new Size(210, 23);
        cboReason.TabIndex = 2;
        cboReason.SelectedIndexChanged += FilterChanged;
        //
        // btnAction
        //
        btnAction.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnAction.Location = new Point(898, 7);
        btnAction.Name = "btnAction";
        btnAction.Size = new Size(140, 34);
        btnAction.TabIndex = 3;
        btnAction.Text = "Log action";
        btnAction.Click += btnAction_Click;
        //
        // RetentionTab
        //
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        Controls.Add(pnlCard);
        Name = "RetentionTab";
        Size = new Size(1080, 560);
        ((System.ComponentModel.ISupportInitialize)grid).EndInit();
        pnlCard.ResumeLayout(false);
        pnlDetails.ResumeLayout(false);
        pnlDetails.PerformLayout();
        pnlFooter.ResumeLayout(false);
        pnlFooter.PerformLayout();
        pnlActions.ResumeLayout(false);
        pnlToolbar.ResumeLayout(false);
        pnlToolbar.PerformLayout();
        ResumeLayout(false);
    }

    #endregion

    private Panel pnlCard;
    private DataGridView grid;
    private Panel pnlDetails;
    private TextBox txtDetails;
    private Panel pnlFooter;
    private Label lblCount;
    private Panel pnlActions;
    private Button btnProfile;
    private Button btnEmail;
    private Button btnDismiss;
    private Panel pnlToolbar;
    private TextBox txtSearch;
    private ComboBox cboStatus;
    private ComboBox cboReason;
    private Button btnAction;
}
