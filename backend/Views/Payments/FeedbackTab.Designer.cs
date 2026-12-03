namespace NTA_CRMS.Views.Payments;

partial class FeedbackTab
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
        pnlToolbar = new Panel();
        cboType = new ComboBox();
        cboStatus = new ComboBox();
        btnReview = new Button();
        btnResolve = new Button();
        btnDismiss = new Button();
        btnLog = new Button();
        ((System.ComponentModel.ISupportInitialize)grid).BeginInit();
        pnlCard.SuspendLayout();
        pnlDetails.SuspendLayout();
        pnlFooter.SuspendLayout();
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
        grid.Location = new Point(20, 60);
        grid.Name = "grid";
        grid.Size = new Size(1038, 348);
        grid.TabIndex = 1;
        grid.SelectionChanged += grid_SelectionChanged;
        //
        // pnlDetails
        //
        pnlDetails.Controls.Add(txtDetails);
        pnlDetails.Dock = DockStyle.Bottom;
        pnlDetails.Location = new Point(20, 408);
        pnlDetails.Name = "pnlDetails";
        pnlDetails.Padding = new Padding(0, 10, 0, 0);
        pnlDetails.Size = new Size(1038, 106);
        pnlDetails.TabIndex = 2;
        //
        // txtDetails
        //
        txtDetails.BackColor = Color.FromArgb(244, 246, 246);
        txtDetails.Dock = DockStyle.Fill;
        txtDetails.Location = new Point(0, 10);
        txtDetails.Multiline = true;
        txtDetails.Name = "txtDetails";
        txtDetails.ReadOnly = true;
        txtDetails.ScrollBars = ScrollBars.Vertical;
        txtDetails.Size = new Size(1038, 96);
        txtDetails.TabIndex = 0;
        //
        // pnlFooter
        //
        pnlFooter.Controls.Add(lblCount);
        pnlFooter.Dock = DockStyle.Bottom;
        pnlFooter.Location = new Point(20, 514);
        pnlFooter.Name = "pnlFooter";
        pnlFooter.Size = new Size(1038, 30);
        pnlFooter.TabIndex = 3;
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
        // pnlToolbar
        //
        pnlToolbar.Controls.Add(cboType);
        pnlToolbar.Controls.Add(cboStatus);
        pnlToolbar.Controls.Add(btnReview);
        pnlToolbar.Controls.Add(btnResolve);
        pnlToolbar.Controls.Add(btnDismiss);
        pnlToolbar.Controls.Add(btnLog);
        pnlToolbar.Dock = DockStyle.Top;
        pnlToolbar.Location = new Point(20, 12);
        pnlToolbar.Name = "pnlToolbar";
        pnlToolbar.Size = new Size(1038, 48);
        pnlToolbar.TabIndex = 0;
        //
        // cboType
        //
        cboType.DropDownStyle = ComboBoxStyle.DropDownList;
        cboType.Location = new Point(3, 12);
        cboType.Name = "cboType";
        cboType.Size = new Size(160, 23);
        cboType.TabIndex = 0;
        cboType.SelectedIndexChanged += FilterChanged;
        //
        // cboStatus
        //
        cboStatus.DropDownStyle = ComboBoxStyle.DropDownList;
        cboStatus.Location = new Point(181, 12);
        cboStatus.Name = "cboStatus";
        cboStatus.Size = new Size(170, 23);
        cboStatus.TabIndex = 1;
        cboStatus.SelectedIndexChanged += FilterChanged;
        //
        // btnReview
        //
        btnReview.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnReview.Location = new Point(520, 7);
        btnReview.Name = "btnReview";
        btnReview.Size = new Size(126, 34);
        btnReview.TabIndex = 2;
        btnReview.Text = "Under review";
        btnReview.Click += btnReview_Click;
        //
        // btnResolve
        //
        btnResolve.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnResolve.Location = new Point(652, 7);
        btnResolve.Name = "btnResolve";
        btnResolve.Size = new Size(104, 34);
        btnResolve.TabIndex = 3;
        btnResolve.Text = "Resolve";
        btnResolve.Click += btnResolve_Click;
        //
        // btnDismiss
        //
        btnDismiss.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnDismiss.Location = new Point(762, 7);
        btnDismiss.Name = "btnDismiss";
        btnDismiss.Size = new Size(104, 34);
        btnDismiss.TabIndex = 4;
        btnDismiss.Text = "Dismiss";
        btnDismiss.Click += btnDismiss_Click;
        //
        // btnLog
        //
        btnLog.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnLog.Location = new Point(884, 7);
        btnLog.Name = "btnLog";
        btnLog.Size = new Size(154, 34);
        btnLog.TabIndex = 5;
        btnLog.Text = "Log feedback";
        btnLog.Click += btnLog_Click;
        //
        // FeedbackTab
        //
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        Controls.Add(pnlCard);
        Name = "FeedbackTab";
        Size = new Size(1080, 560);
        ((System.ComponentModel.ISupportInitialize)grid).EndInit();
        pnlCard.ResumeLayout(false);
        pnlDetails.ResumeLayout(false);
        pnlDetails.PerformLayout();
        pnlFooter.ResumeLayout(false);
        pnlFooter.PerformLayout();
        pnlToolbar.ResumeLayout(false);
        ResumeLayout(false);
    }

    #endregion

    private Panel pnlCard;
    private DataGridView grid;
    private Panel pnlDetails;
    private TextBox txtDetails;
    private Panel pnlFooter;
    private Label lblCount;
    private Panel pnlToolbar;
    private ComboBox cboType;
    private ComboBox cboStatus;
    private Button btnReview;
    private Button btnResolve;
    private Button btnDismiss;
    private Button btnLog;
}
