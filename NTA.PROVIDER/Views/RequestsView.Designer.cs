namespace NTA.PROVIDER.Views;

partial class RequestsView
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
        pnlTop = new Panel();
        lblIntro = new Label();
        chkPendingOnly = new CheckBox();
        btnRefresh = new Button();
        btnDecline = new Button();
        btnApprove = new Button();
        grid = new DataGridView();
        txtDetails = new TextBox();
        lblStatus = new Label();
        ((System.ComponentModel.ISupportInitialize)grid).BeginInit();
        pnlTop.SuspendLayout();
        SuspendLayout();
        //
        // pnlTop
        //
        pnlTop.Controls.Add(lblIntro);
        pnlTop.Controls.Add(chkPendingOnly);
        pnlTop.Controls.Add(btnRefresh);
        pnlTop.Controls.Add(btnDecline);
        pnlTop.Controls.Add(btnApprove);
        pnlTop.Dock = DockStyle.Top;
        pnlTop.Location = new Point(12, 12);
        pnlTop.Name = "pnlTop";
        pnlTop.Size = new Size(1248, 64);
        pnlTop.TabIndex = 0;
        //
        // lblIntro
        //
        lblIntro.Location = new Point(0, 2);
        lblIntro.Name = "lblIntro";
        lblIntro.Size = new Size(760, 36);
        lblIntro.TabIndex = 0;
        lblIntro.Text = "Premium clubs ask for new branches from their Branch Management tab. Approving creates the branch and its key (within the plan's branch limit) and publishes Master to the cloud; declining needs a reason the club will see.";
        //
        // chkPendingOnly
        //
        chkPendingOnly.AutoSize = true;
        chkPendingOnly.Checked = true;
        chkPendingOnly.CheckState = CheckState.Checked;
        chkPendingOnly.Location = new Point(0, 40);
        chkPendingOnly.Name = "chkPendingOnly";
        chkPendingOnly.TabIndex = 1;
        chkPendingOnly.Text = "Waiting for a decision only";
        chkPendingOnly.CheckedChanged += chkPendingOnly_CheckedChanged;
        //
        // btnRefresh
        //
        btnRefresh.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnRefresh.Location = new Point(886, 14);
        btnRefresh.Name = "btnRefresh";
        btnRefresh.Size = new Size(110, 34);
        btnRefresh.TabIndex = 2;
        btnRefresh.Text = "Refresh";
        btnRefresh.Click += btnRefresh_Click;
        //
        // btnDecline
        //
        btnDecline.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnDecline.Location = new Point(1004, 14);
        btnDecline.Name = "btnDecline";
        btnDecline.Size = new Size(110, 34);
        btnDecline.TabIndex = 3;
        btnDecline.Text = "Decline...";
        btnDecline.Click += btnDecline_Click;
        //
        // btnApprove
        //
        btnApprove.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnApprove.Location = new Point(1122, 14);
        btnApprove.Name = "btnApprove";
        btnApprove.Size = new Size(126, 34);
        btnApprove.TabIndex = 4;
        btnApprove.Text = "Approve...";
        btnApprove.Click += btnApprove_Click;
        //
        // grid
        //
        grid.Dock = DockStyle.Fill;
        grid.Location = new Point(12, 76);
        grid.Name = "grid";
        grid.Size = new Size(1248, 390);
        grid.TabIndex = 1;
        grid.CurrentCellChanged += grid_CurrentCellChanged;
        //
        // txtDetails
        //
        txtDetails.Dock = DockStyle.Bottom;
        txtDetails.Location = new Point(12, 466);
        txtDetails.Multiline = true;
        txtDetails.Name = "txtDetails";
        txtDetails.ReadOnly = true;
        txtDetails.ScrollBars = ScrollBars.Vertical;
        txtDetails.Size = new Size(1248, 160);
        txtDetails.TabIndex = 2;
        //
        // lblStatus
        //
        lblStatus.Dock = DockStyle.Bottom;
        lblStatus.Location = new Point(12, 626);
        lblStatus.Name = "lblStatus";
        lblStatus.Size = new Size(1248, 32);
        lblStatus.TabIndex = 3;
        lblStatus.TextAlign = ContentAlignment.MiddleLeft;
        //
        // RequestsView
        //
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        BackColor = Color.White;
        Controls.Add(grid);
        Controls.Add(txtDetails);
        Controls.Add(lblStatus);
        Controls.Add(pnlTop);
        Name = "RequestsView";
        Padding = new Padding(12);
        Size = new Size(1272, 670);
        ((System.ComponentModel.ISupportInitialize)grid).EndInit();
        pnlTop.ResumeLayout(false);
        pnlTop.PerformLayout();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Panel pnlTop;
    private Label lblIntro;
    private CheckBox chkPendingOnly;
    private Button btnRefresh;
    private Button btnDecline;
    private Button btnApprove;
    private DataGridView grid;
    private TextBox txtDetails;
    private Label lblStatus;
}
