namespace NTA.PROVIDER;

partial class ProviderMainForm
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

    #region Windows Form Designer generated code

    private void InitializeComponent()
    {
        tabMain = new TabControl();
        pageLibrary = new TabPage();
        pageTenants = new TabPage();
        pageRequests = new TabPage();
        pnlTop = new Panel();
        lblTitle = new Label();
        lblUser = new Label();
        lblSync = new Label();
        btnSync = new Button();
        btnLogout = new Button();
        tabMain.SuspendLayout();
        pageLibrary.SuspendLayout();
        pageTenants.SuspendLayout();
        pageRequests.SuspendLayout();
        pnlTop.SuspendLayout();
        SuspendLayout();
        // 
        // tabMain
        // 
        tabMain.Controls.Add(pageLibrary);
        tabMain.Controls.Add(pageTenants);
        tabMain.Controls.Add(pageRequests);
        tabMain.Dock = DockStyle.Fill;
        tabMain.Font = new Font("Segoe UI", 9.75F);
        tabMain.Padding = new Point(14, 6);
        tabMain.Location = new Point(0, 56);
        tabMain.Name = "tabMain";
        tabMain.Size = new Size(1280, 704);
        tabMain.TabIndex = 0;
        // 
        // pageLibrary
        // 
        pageLibrary.BackColor = Color.White;
        pageLibrary.Location = new Point(4, 30);
        pageLibrary.Name = "pageLibrary";
        pageLibrary.Size = new Size(1272, 670);
        pageLibrary.TabIndex = 0;
        pageLibrary.Text = "Library";
        // 
        // pageTenants
        // 
        pageTenants.BackColor = Color.White;
        pageTenants.Location = new Point(4, 30);
        pageTenants.Name = "pageTenants";
        pageTenants.Size = new Size(1272, 670);
        pageTenants.TabIndex = 1;
        pageTenants.Text = "Tenants";
        // 
        // pageRequests
        // 
        pageRequests.BackColor = Color.White;
        pageRequests.Location = new Point(4, 30);
        pageRequests.Name = "pageRequests";
        pageRequests.Size = new Size(1272, 670);
        pageRequests.TabIndex = 2;
        pageRequests.Text = "Branch requests";
        // 
        // pnlTop
        // 
        pnlTop.Controls.Add(lblTitle);
        pnlTop.Controls.Add(lblUser);
        pnlTop.Controls.Add(lblSync);
        pnlTop.Controls.Add(btnSync);
        pnlTop.Controls.Add(btnLogout);
        pnlTop.Dock = DockStyle.Top;
        pnlTop.BackColor = Color.FromArgb(22, 50, 56);
        pnlTop.Location = new Point(0, 0);
        pnlTop.Name = "pnlTop";
        pnlTop.Size = new Size(1280, 56);
        pnlTop.TabIndex = 1;
        // 
        // lblTitle
        // 
        lblTitle.AutoSize = true;
        lblTitle.Font = new Font("Segoe UI", 13F, FontStyle.Bold);
        lblTitle.ForeColor = Color.White;
        lblTitle.Location = new Point(18, 15);
        lblTitle.Name = "lblTitle";
        lblTitle.TabIndex = 0;
        lblTitle.Text = "NTA CRMS · Provider Console";
        // 
        // lblUser
        // 
        lblUser.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        lblUser.ForeColor = Color.FromArgb(214, 225, 226);
        lblUser.TextAlign = ContentAlignment.MiddleRight;
        lblUser.Location = new Point(330, 12);
        lblUser.Name = "lblUser";
        lblUser.Size = new Size(360, 32);
        lblUser.TabIndex = 1;
        lblUser.Text = "Signed in as";
        // 
        // lblSync
        // 
        lblSync.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        lblSync.ForeColor = Color.FromArgb(214, 225, 226);
        lblSync.TextAlign = ContentAlignment.MiddleRight;
        lblSync.Location = new Point(700, 12);
        lblSync.Name = "lblSync";
        lblSync.Size = new Size(316, 32);
        lblSync.TabIndex = 2;
        lblSync.Text = "Cloud Master: checking...";
        // 
        // btnSync
        // 
        btnSync.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnSync.Location = new Point(1026, 12);
        btnSync.Name = "btnSync";
        btnSync.Size = new Size(154, 32);
        btnSync.TabIndex = 3;
        btnSync.Text = "Sync Master to cloud";
        btnSync.Click += btnSync_Click;
        // 
        // btnLogout
        // 
        btnLogout.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnLogout.Location = new Point(1186, 12);
        btnLogout.Name = "btnLogout";
        btnLogout.Size = new Size(80, 32);
        btnLogout.TabIndex = 4;
        btnLogout.Text = "Log out";
        btnLogout.Click += btnLogout_Click;
        // 
        // ProviderMainForm
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(1280, 760);
        MinimumSize = new Size(1100, 640);
        StartPosition = FormStartPosition.CenterScreen;
        Text = "NTA CRMS — Provider Console";
        WindowState = FormWindowState.Maximized;
        Controls.Add(tabMain);
        Controls.Add(pnlTop);
        Name = "ProviderMainForm";
        tabMain.ResumeLayout(false);
        tabMain.PerformLayout();
        pageLibrary.ResumeLayout(false);
        pageLibrary.PerformLayout();
        pageTenants.ResumeLayout(false);
        pageTenants.PerformLayout();
        pageRequests.ResumeLayout(false);
        pageRequests.PerformLayout();
        pnlTop.ResumeLayout(false);
        pnlTop.PerformLayout();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private TabControl tabMain;
    private TabPage pageLibrary;
    private TabPage pageTenants;
    private TabPage pageRequests;
    private Panel pnlTop;
    private Label lblTitle;
    private Label lblUser;
    private Label lblSync;
    private Button btnSync;
    private Button btnLogout;
}
