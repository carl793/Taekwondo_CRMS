namespace NTA.PROVIDER.Views;

partial class TenantsView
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
        pnlDetail = new Panel();
        tabDetail = new TabControl();
        pageBranches = new TabPage();
        gridBranches = new DataGridView();
        pnlBranchActions = new Panel();
        btnAddBranch = new Button();
        btnIssueKey = new Button();
        btnToggleBranch = new Button();
        pageKeys = new TabPage();
        gridKeys = new DataGridView();
        pnlKeyActions = new Panel();
        btnRevokeKey = new Button();
        pageHistory = new TabPage();
        gridHistory = new DataGridView();
        pnlDetailHeader = new Panel();
        lblName = new Label();
        lblCode = new Label();
        lblPlan = new Label();
        lblCloud = new Label();
        btnSubscription = new Button();
        btnSuspend = new Button();
        btnApplySchema = new Button();
        btnContactEmail = new Button();
        pnlList = new Panel();
        gridTenants = new DataGridView();
        pnlListHeader = new Panel();
        lblTenants = new Label();
        btnNewTenant = new Button();
        ((System.ComponentModel.ISupportInitialize)gridBranches).BeginInit();
        ((System.ComponentModel.ISupportInitialize)gridKeys).BeginInit();
        ((System.ComponentModel.ISupportInitialize)gridHistory).BeginInit();
        ((System.ComponentModel.ISupportInitialize)gridTenants).BeginInit();
        pnlDetail.SuspendLayout();
        tabDetail.SuspendLayout();
        pageBranches.SuspendLayout();
        pnlBranchActions.SuspendLayout();
        pageKeys.SuspendLayout();
        pnlKeyActions.SuspendLayout();
        pageHistory.SuspendLayout();
        pnlDetailHeader.SuspendLayout();
        pnlList.SuspendLayout();
        pnlListHeader.SuspendLayout();
        SuspendLayout();
        // 
        // pnlDetail
        // 
        pnlDetail.Controls.Add(tabDetail);
        pnlDetail.Controls.Add(pnlDetailHeader);
        pnlDetail.Dock = DockStyle.Fill;
        pnlDetail.Padding = new Padding(12);
        pnlDetail.Location = new Point(520, 0);
        pnlDetail.Name = "pnlDetail";
        pnlDetail.Size = new Size(720, 660);
        pnlDetail.TabIndex = 0;
        // 
        // tabDetail
        // 
        tabDetail.Controls.Add(pageBranches);
        tabDetail.Controls.Add(pageKeys);
        tabDetail.Controls.Add(pageHistory);
        tabDetail.Dock = DockStyle.Fill;
        tabDetail.Location = new Point(12, 162);
        tabDetail.Name = "tabDetail";
        tabDetail.Size = new Size(696, 486);
        tabDetail.TabIndex = 0;
        // 
        // pageBranches
        // 
        pageBranches.Controls.Add(gridBranches);
        pageBranches.Controls.Add(pnlBranchActions);
        pageBranches.BackColor = Color.White;
        pageBranches.Location = new Point(4, 24);
        pageBranches.Name = "pageBranches";
        pageBranches.Size = new Size(688, 458);
        pageBranches.TabIndex = 0;
        pageBranches.Text = "Branches";
        // 
        // gridBranches
        // 
        gridBranches.Dock = DockStyle.Fill;
        gridBranches.Location = new Point(0, 0);
        gridBranches.Name = "gridBranches";
        gridBranches.Size = new Size(688, 414);
        gridBranches.TabIndex = 0;
        // 
        // pnlBranchActions
        // 
        pnlBranchActions.Controls.Add(btnAddBranch);
        pnlBranchActions.Controls.Add(btnIssueKey);
        pnlBranchActions.Controls.Add(btnToggleBranch);
        pnlBranchActions.Dock = DockStyle.Bottom;
        pnlBranchActions.Location = new Point(0, 414);
        pnlBranchActions.Name = "pnlBranchActions";
        pnlBranchActions.Size = new Size(688, 44);
        pnlBranchActions.TabIndex = 1;
        // 
        // btnAddBranch
        // 
        btnAddBranch.Location = new Point(0, 7);
        btnAddBranch.Name = "btnAddBranch";
        btnAddBranch.Size = new Size(130, 30);
        btnAddBranch.TabIndex = 0;
        btnAddBranch.Text = "Add branch...";
        btnAddBranch.Click += btnAddBranch_Click;
        // 
        // btnIssueKey
        // 
        btnIssueKey.Location = new Point(136, 7);
        btnIssueKey.Name = "btnIssueKey";
        btnIssueKey.Size = new Size(150, 30);
        btnIssueKey.TabIndex = 1;
        btnIssueKey.Text = "Issue new key...";
        btnIssueKey.Click += btnIssueKey_Click;
        // 
        // btnToggleBranch
        // 
        btnToggleBranch.Location = new Point(292, 7);
        btnToggleBranch.Name = "btnToggleBranch";
        btnToggleBranch.Size = new Size(160, 30);
        btnToggleBranch.TabIndex = 2;
        btnToggleBranch.Text = "Deactivate branch";
        btnToggleBranch.Click += btnToggleBranch_Click;
        // 
        // pageKeys
        // 
        pageKeys.Controls.Add(gridKeys);
        pageKeys.Controls.Add(pnlKeyActions);
        pageKeys.BackColor = Color.White;
        pageKeys.Location = new Point(4, 24);
        pageKeys.Name = "pageKeys";
        pageKeys.Size = new Size(688, 458);
        pageKeys.TabIndex = 1;
        pageKeys.Text = "Branch keys";
        // 
        // gridKeys
        // 
        gridKeys.Dock = DockStyle.Fill;
        gridKeys.Location = new Point(0, 0);
        gridKeys.Name = "gridKeys";
        gridKeys.Size = new Size(688, 414);
        gridKeys.TabIndex = 0;
        // 
        // pnlKeyActions
        // 
        pnlKeyActions.Controls.Add(btnRevokeKey);
        pnlKeyActions.Dock = DockStyle.Bottom;
        pnlKeyActions.Location = new Point(0, 414);
        pnlKeyActions.Name = "pnlKeyActions";
        pnlKeyActions.Size = new Size(688, 44);
        pnlKeyActions.TabIndex = 1;
        // 
        // btnRevokeKey
        // 
        btnRevokeKey.Location = new Point(0, 7);
        btnRevokeKey.Name = "btnRevokeKey";
        btnRevokeKey.Size = new Size(130, 30);
        btnRevokeKey.TabIndex = 0;
        btnRevokeKey.Text = "Revoke key";
        btnRevokeKey.Click += btnRevokeKey_Click;
        // 
        // pageHistory
        // 
        pageHistory.Controls.Add(gridHistory);
        pageHistory.BackColor = Color.White;
        pageHistory.Location = new Point(4, 24);
        pageHistory.Name = "pageHistory";
        pageHistory.Size = new Size(688, 458);
        pageHistory.TabIndex = 2;
        pageHistory.Text = "Subscription history";
        // 
        // gridHistory
        // 
        gridHistory.Dock = DockStyle.Fill;
        gridHistory.Location = new Point(0, 0);
        gridHistory.Name = "gridHistory";
        gridHistory.Size = new Size(688, 458);
        gridHistory.TabIndex = 0;
        // 
        // pnlDetailHeader
        // 
        pnlDetailHeader.Controls.Add(lblName);
        pnlDetailHeader.Controls.Add(lblCode);
        pnlDetailHeader.Controls.Add(lblPlan);
        pnlDetailHeader.Controls.Add(lblCloud);
        pnlDetailHeader.Controls.Add(btnSubscription);
        pnlDetailHeader.Controls.Add(btnSuspend);
        pnlDetailHeader.Controls.Add(btnApplySchema);
        pnlDetailHeader.Controls.Add(btnContactEmail);
        pnlDetailHeader.Dock = DockStyle.Top;
        pnlDetailHeader.Location = new Point(12, 12);
        pnlDetailHeader.Name = "pnlDetailHeader";
        pnlDetailHeader.Size = new Size(696, 150);
        pnlDetailHeader.TabIndex = 1;
        // 
        // lblName
        // 
        lblName.AutoSize = true;
        lblName.Font = new Font("Segoe UI", 14F, FontStyle.Bold);
        lblName.Location = new Point(0, 4);
        lblName.Name = "lblName";
        lblName.TabIndex = 0;
        lblName.Text = "Select a tenant";
        // 
        // lblCode
        // 
        lblCode.ForeColor = Color.FromArgb(98, 112, 120);
        lblCode.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        lblCode.Location = new Point(2, 36);
        lblCode.Name = "lblCode";
        lblCode.Size = new Size(690, 20);
        lblCode.TabIndex = 1;
        lblCode.Text = "";
        // 
        // lblPlan
        // 
        lblPlan.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        lblPlan.Location = new Point(2, 60);
        lblPlan.Name = "lblPlan";
        lblPlan.Size = new Size(690, 20);
        lblPlan.TabIndex = 2;
        lblPlan.Text = "";
        // 
        // lblCloud
        // 
        lblCloud.ForeColor = Color.FromArgb(98, 112, 120);
        lblCloud.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        lblCloud.Location = new Point(2, 84);
        lblCloud.Name = "lblCloud";
        lblCloud.Size = new Size(690, 20);
        lblCloud.TabIndex = 3;
        lblCloud.Text = "";
        // 
        // btnSubscription
        // 
        btnSubscription.Location = new Point(0, 112);
        btnSubscription.Name = "btnSubscription";
        btnSubscription.Size = new Size(170, 30);
        btnSubscription.TabIndex = 4;
        btnSubscription.Text = "Change plan / renew...";
        btnSubscription.Click += btnSubscription_Click;
        // 
        // btnSuspend
        // 
        btnSuspend.Location = new Point(176, 112);
        btnSuspend.Name = "btnSuspend";
        btnSuspend.Size = new Size(120, 30);
        btnSuspend.TabIndex = 5;
        btnSuspend.Text = "Suspend";
        btnSuspend.Click += btnSuspend_Click;
        // 
        // btnApplySchema
        // 
        btnApplySchema.Location = new Point(302, 112);
        btnApplySchema.Name = "btnApplySchema";
        btnApplySchema.Size = new Size(170, 30);
        btnApplySchema.TabIndex = 6;
        btnApplySchema.Text = "Apply cloud schema";
        btnApplySchema.Click += btnApplySchema_Click;
        // 
        // btnContactEmail
        // 
        btnContactEmail.Location = new Point(478, 112);
        btnContactEmail.Name = "btnContactEmail";
        btnContactEmail.Size = new Size(140, 30);
        btnContactEmail.TabIndex = 7;
        btnContactEmail.Text = "Contact email...";
        btnContactEmail.Click += btnContactEmail_Click;
        // 
        // pnlList
        // 
        pnlList.Controls.Add(gridTenants);
        pnlList.Controls.Add(pnlListHeader);
        pnlList.Dock = DockStyle.Left;
        pnlList.Padding = new Padding(12);
        pnlList.Location = new Point(0, 0);
        pnlList.Name = "pnlList";
        pnlList.Size = new Size(520, 660);
        pnlList.TabIndex = 1;
        // 
        // gridTenants
        // 
        gridTenants.Dock = DockStyle.Fill;
        gridTenants.Location = new Point(12, 56);
        gridTenants.Name = "gridTenants";
        gridTenants.Size = new Size(496, 592);
        gridTenants.TabIndex = 0;
        gridTenants.CurrentCellChanged += gridTenants_CurrentCellChanged;
        // 
        // pnlListHeader
        // 
        pnlListHeader.Controls.Add(lblTenants);
        pnlListHeader.Controls.Add(btnNewTenant);
        pnlListHeader.Dock = DockStyle.Top;
        pnlListHeader.Location = new Point(12, 12);
        pnlListHeader.Name = "pnlListHeader";
        pnlListHeader.Size = new Size(496, 44);
        pnlListHeader.TabIndex = 1;
        // 
        // lblTenants
        // 
        lblTenants.AutoSize = true;
        lblTenants.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        lblTenants.Location = new Point(0, 12);
        lblTenants.Name = "lblTenants";
        lblTenants.TabIndex = 0;
        lblTenants.Text = "TENANTS";
        // 
        // btnNewTenant
        // 
        btnNewTenant.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnNewTenant.Location = new Point(368, 6);
        btnNewTenant.Name = "btnNewTenant";
        btnNewTenant.Size = new Size(128, 30);
        btnNewTenant.TabIndex = 1;
        btnNewTenant.Text = "New tenant...";
        btnNewTenant.Click += btnNewTenant_Click;
        // 
        // TenantsView
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        Size = new Size(1240, 660);
        Controls.Add(pnlDetail);
        Controls.Add(pnlList);
        Name = "TenantsView";
        ((System.ComponentModel.ISupportInitialize)gridBranches).EndInit();
        ((System.ComponentModel.ISupportInitialize)gridKeys).EndInit();
        ((System.ComponentModel.ISupportInitialize)gridHistory).EndInit();
        ((System.ComponentModel.ISupportInitialize)gridTenants).EndInit();
        pnlDetail.ResumeLayout(false);
        pnlDetail.PerformLayout();
        tabDetail.ResumeLayout(false);
        tabDetail.PerformLayout();
        pageBranches.ResumeLayout(false);
        pageBranches.PerformLayout();
        pnlBranchActions.ResumeLayout(false);
        pnlBranchActions.PerformLayout();
        pageKeys.ResumeLayout(false);
        pageKeys.PerformLayout();
        pnlKeyActions.ResumeLayout(false);
        pnlKeyActions.PerformLayout();
        pageHistory.ResumeLayout(false);
        pageHistory.PerformLayout();
        pnlDetailHeader.ResumeLayout(false);
        pnlDetailHeader.PerformLayout();
        pnlList.ResumeLayout(false);
        pnlList.PerformLayout();
        pnlListHeader.ResumeLayout(false);
        pnlListHeader.PerformLayout();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Panel pnlDetail;
    private TabControl tabDetail;
    private TabPage pageBranches;
    private DataGridView gridBranches;
    private Panel pnlBranchActions;
    private Button btnAddBranch;
    private Button btnIssueKey;
    private Button btnToggleBranch;
    private TabPage pageKeys;
    private DataGridView gridKeys;
    private Panel pnlKeyActions;
    private Button btnRevokeKey;
    private TabPage pageHistory;
    private DataGridView gridHistory;
    private Panel pnlDetailHeader;
    private Label lblName;
    private Label lblCode;
    private Label lblPlan;
    private Label lblCloud;
    private Button btnSubscription;
    private Button btnSuspend;
    private Button btnApplySchema;
    private Button btnContactEmail;
    private Panel pnlList;
    private DataGridView gridTenants;
    private Panel pnlListHeader;
    private Label lblTenants;
    private Button btnNewTenant;
}
