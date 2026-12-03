namespace NTA_CRMS.Views.Business;

partial class OperationsTab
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
        pnlRight = new Panel();
        gridFeedback = new DataGridView();
        pnlFeedbackDetails = new Panel();
        txtFeedback = new TextBox();
        pnlFeedbackFooter = new Panel();
        lblFeedbackCount = new Label();
        pnlFeedbackActions = new Panel();
        btnReview = new Button();
        btnResolve = new Button();
        btnDismiss = new Button();
        pnlFeedbackHeader = new Panel();
        lblFeedbackTitle = new Label();
        pnlSplit = new Panel();
        pnlLeft = new Panel();
        gridDenied = new DataGridView();
        pnlDeniedFooter = new Panel();
        lblDeniedCount = new Label();
        pnlDeniedActions = new Panel();
        btnReject = new Button();
        btnApprove = new Button();
        pnlDeniedHeader = new Panel();
        lblDeniedTitle = new Label();
        pnlRight.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)gridFeedback).BeginInit();
        pnlFeedbackDetails.SuspendLayout();
        pnlFeedbackFooter.SuspendLayout();
        pnlFeedbackActions.SuspendLayout();
        pnlFeedbackHeader.SuspendLayout();
        pnlLeft.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)gridDenied).BeginInit();
        pnlDeniedFooter.SuspendLayout();
        pnlDeniedActions.SuspendLayout();
        pnlDeniedHeader.SuspendLayout();
        SuspendLayout();
        //
        // pnlRight
        //
        pnlRight.BackColor = Color.White;
        pnlRight.BorderStyle = BorderStyle.FixedSingle;
        pnlRight.Controls.Add(gridFeedback);
        pnlRight.Controls.Add(pnlFeedbackDetails);
        pnlRight.Controls.Add(pnlFeedbackFooter);
        pnlRight.Controls.Add(pnlFeedbackActions);
        pnlRight.Controls.Add(pnlFeedbackHeader);
        pnlRight.Dock = DockStyle.Fill;
        pnlRight.Location = new Point(546, 8);
        pnlRight.Name = "pnlRight";
        pnlRight.Padding = new Padding(18, 14, 18, 6);
        pnlRight.Size = new Size(534, 552);
        pnlRight.TabIndex = 2;
        //
        // gridFeedback
        //
        gridFeedback.Dock = DockStyle.Fill;
        gridFeedback.Location = new Point(18, 98);
        gridFeedback.Name = "gridFeedback";
        gridFeedback.Size = new Size(496, 312);
        gridFeedback.TabIndex = 2;
        gridFeedback.CurrentCellChanged += gridFeedback_CurrentCellChanged;
        //
        // pnlFeedbackDetails
        //
        pnlFeedbackDetails.Controls.Add(txtFeedback);
        pnlFeedbackDetails.Dock = DockStyle.Bottom;
        pnlFeedbackDetails.Location = new Point(18, 410);
        pnlFeedbackDetails.Name = "pnlFeedbackDetails";
        pnlFeedbackDetails.Padding = new Padding(0, 10, 0, 0);
        pnlFeedbackDetails.Size = new Size(496, 106);
        pnlFeedbackDetails.TabIndex = 3;
        //
        // txtFeedback
        //
        txtFeedback.Dock = DockStyle.Fill;
        txtFeedback.Location = new Point(0, 10);
        txtFeedback.Multiline = true;
        txtFeedback.Name = "txtFeedback";
        txtFeedback.ReadOnly = true;
        txtFeedback.ScrollBars = ScrollBars.Vertical;
        txtFeedback.Size = new Size(496, 96);
        txtFeedback.TabIndex = 0;
        //
        // pnlFeedbackFooter
        //
        pnlFeedbackFooter.Controls.Add(lblFeedbackCount);
        pnlFeedbackFooter.Dock = DockStyle.Bottom;
        pnlFeedbackFooter.Location = new Point(18, 516);
        pnlFeedbackFooter.Name = "pnlFeedbackFooter";
        pnlFeedbackFooter.Size = new Size(496, 30);
        pnlFeedbackFooter.TabIndex = 4;
        //
        // lblFeedbackCount
        //
        lblFeedbackCount.AutoSize = true;
        lblFeedbackCount.ForeColor = Color.FromArgb(98, 112, 120);
        lblFeedbackCount.Location = new Point(2, 8);
        lblFeedbackCount.Name = "lblFeedbackCount";
        lblFeedbackCount.Size = new Size(0, 15);
        lblFeedbackCount.TabIndex = 0;
        //
        // pnlFeedbackActions
        //
        pnlFeedbackActions.Controls.Add(btnReview);
        pnlFeedbackActions.Controls.Add(btnResolve);
        pnlFeedbackActions.Controls.Add(btnDismiss);
        pnlFeedbackActions.Dock = DockStyle.Top;
        pnlFeedbackActions.Location = new Point(18, 50);
        pnlFeedbackActions.Name = "pnlFeedbackActions";
        pnlFeedbackActions.Size = new Size(496, 48);
        pnlFeedbackActions.TabIndex = 1;
        //
        // btnReview
        //
        btnReview.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnReview.Location = new Point(146, 7);
        btnReview.Name = "btnReview";
        btnReview.Size = new Size(126, 34);
        btnReview.TabIndex = 0;
        btnReview.Text = "Under review";
        btnReview.Click += btnReview_Click;
        //
        // btnResolve
        //
        btnResolve.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnResolve.Location = new Point(280, 7);
        btnResolve.Name = "btnResolve";
        btnResolve.Size = new Size(104, 34);
        btnResolve.TabIndex = 1;
        btnResolve.Text = "Resolve";
        btnResolve.Click += btnResolve_Click;
        //
        // btnDismiss
        //
        btnDismiss.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnDismiss.Location = new Point(392, 7);
        btnDismiss.Name = "btnDismiss";
        btnDismiss.Size = new Size(104, 34);
        btnDismiss.TabIndex = 2;
        btnDismiss.Text = "Dismiss";
        btnDismiss.Click += btnDismiss_Click;
        //
        // pnlFeedbackHeader
        //
        pnlFeedbackHeader.Controls.Add(lblFeedbackTitle);
        pnlFeedbackHeader.Dock = DockStyle.Top;
        pnlFeedbackHeader.Location = new Point(18, 14);
        pnlFeedbackHeader.Name = "pnlFeedbackHeader";
        pnlFeedbackHeader.Size = new Size(496, 36);
        pnlFeedbackHeader.TabIndex = 0;
        //
        // lblFeedbackTitle
        //
        lblFeedbackTitle.AutoSize = true;
        lblFeedbackTitle.Font = new Font("Segoe UI", 13F, FontStyle.Bold);
        lblFeedbackTitle.Location = new Point(0, 4);
        lblFeedbackTitle.Name = "lblFeedbackTitle";
        lblFeedbackTitle.Size = new Size(124, 23);
        lblFeedbackTitle.TabIndex = 0;
        lblFeedbackTitle.Text = "Open feedback";
        //
        // pnlSplit
        //
        pnlSplit.Dock = DockStyle.Left;
        pnlSplit.Location = new Point(534, 8);
        pnlSplit.Name = "pnlSplit";
        pnlSplit.Size = new Size(12, 552);
        pnlSplit.TabIndex = 1;
        //
        // pnlLeft
        //
        pnlLeft.BackColor = Color.White;
        pnlLeft.BorderStyle = BorderStyle.FixedSingle;
        pnlLeft.Controls.Add(gridDenied);
        pnlLeft.Controls.Add(pnlDeniedFooter);
        pnlLeft.Controls.Add(pnlDeniedActions);
        pnlLeft.Controls.Add(pnlDeniedHeader);
        pnlLeft.Dock = DockStyle.Left;
        pnlLeft.Location = new Point(0, 8);
        pnlLeft.Name = "pnlLeft";
        pnlLeft.Padding = new Padding(18, 14, 18, 6);
        pnlLeft.Size = new Size(534, 552);
        pnlLeft.TabIndex = 0;
        //
        // gridDenied
        //
        gridDenied.Dock = DockStyle.Fill;
        gridDenied.Location = new Point(18, 98);
        gridDenied.Name = "gridDenied";
        gridDenied.Size = new Size(496, 418);
        gridDenied.TabIndex = 2;
        gridDenied.CurrentCellChanged += gridDenied_CurrentCellChanged;
        gridDenied.CellDoubleClick += gridDenied_CellDoubleClick;
        //
        // pnlDeniedFooter
        //
        pnlDeniedFooter.Controls.Add(lblDeniedCount);
        pnlDeniedFooter.Dock = DockStyle.Bottom;
        pnlDeniedFooter.Location = new Point(18, 516);
        pnlDeniedFooter.Name = "pnlDeniedFooter";
        pnlDeniedFooter.Size = new Size(496, 30);
        pnlDeniedFooter.TabIndex = 3;
        //
        // lblDeniedCount
        //
        lblDeniedCount.AutoSize = true;
        lblDeniedCount.ForeColor = Color.FromArgb(98, 112, 120);
        lblDeniedCount.Location = new Point(2, 8);
        lblDeniedCount.Name = "lblDeniedCount";
        lblDeniedCount.Size = new Size(0, 15);
        lblDeniedCount.TabIndex = 0;
        //
        // pnlDeniedActions
        //
        pnlDeniedActions.Controls.Add(btnReject);
        pnlDeniedActions.Controls.Add(btnApprove);
        pnlDeniedActions.Dock = DockStyle.Top;
        pnlDeniedActions.Location = new Point(18, 50);
        pnlDeniedActions.Name = "pnlDeniedActions";
        pnlDeniedActions.Size = new Size(496, 48);
        pnlDeniedActions.TabIndex = 1;
        //
        // btnReject
        //
        btnReject.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnReject.Location = new Point(284, 7);
        btnReject.Name = "btnReject";
        btnReject.Size = new Size(100, 34);
        btnReject.TabIndex = 0;
        btnReject.Text = "Reject";
        btnReject.Click += btnReject_Click;
        //
        // btnApprove
        //
        btnApprove.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnApprove.Location = new Point(392, 7);
        btnApprove.Name = "btnApprove";
        btnApprove.Size = new Size(104, 34);
        btnApprove.TabIndex = 1;
        btnApprove.Text = "Approve";
        btnApprove.Click += btnApprove_Click;
        //
        // pnlDeniedHeader
        //
        pnlDeniedHeader.Controls.Add(lblDeniedTitle);
        pnlDeniedHeader.Dock = DockStyle.Top;
        pnlDeniedHeader.Location = new Point(18, 14);
        pnlDeniedHeader.Name = "pnlDeniedHeader";
        pnlDeniedHeader.Size = new Size(496, 36);
        pnlDeniedHeader.TabIndex = 0;
        //
        // lblDeniedTitle
        //
        lblDeniedTitle.AutoSize = true;
        lblDeniedTitle.Font = new Font("Segoe UI", 13F, FontStyle.Bold);
        lblDeniedTitle.Location = new Point(0, 4);
        lblDeniedTitle.Name = "lblDeniedTitle";
        lblDeniedTitle.Size = new Size(150, 23);
        lblDeniedTitle.TabIndex = 0;
        lblDeniedTitle.Text = "Override requests";
        //
        // OperationsTab
        //
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        Controls.Add(pnlRight);
        Controls.Add(pnlSplit);
        Controls.Add(pnlLeft);
        Name = "OperationsTab";
        Size = new Size(1080, 560);
        pnlRight.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)gridFeedback).EndInit();
        pnlFeedbackDetails.ResumeLayout(false);
        pnlFeedbackDetails.PerformLayout();
        pnlFeedbackFooter.ResumeLayout(false);
        pnlFeedbackFooter.PerformLayout();
        pnlFeedbackActions.ResumeLayout(false);
        pnlFeedbackHeader.ResumeLayout(false);
        pnlFeedbackHeader.PerformLayout();
        pnlLeft.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)gridDenied).EndInit();
        pnlDeniedFooter.ResumeLayout(false);
        pnlDeniedFooter.PerformLayout();
        pnlDeniedActions.ResumeLayout(false);
        pnlDeniedHeader.ResumeLayout(false);
        pnlDeniedHeader.PerformLayout();
        ResumeLayout(false);
    }

    #endregion

    private Panel pnlRight;
    private DataGridView gridFeedback;
    private Panel pnlFeedbackDetails;
    private TextBox txtFeedback;
    private Panel pnlFeedbackFooter;
    private Label lblFeedbackCount;
    private Panel pnlFeedbackActions;
    private Button btnReview;
    private Button btnResolve;
    private Button btnDismiss;
    private Panel pnlFeedbackHeader;
    private Label lblFeedbackTitle;
    private Panel pnlSplit;
    private Panel pnlLeft;
    private DataGridView gridDenied;
    private Panel pnlDeniedFooter;
    private Label lblDeniedCount;
    private Panel pnlDeniedActions;
    private Button btnReject;
    private Button btnApprove;
    private Panel pnlDeniedHeader;
    private Label lblDeniedTitle;
}
