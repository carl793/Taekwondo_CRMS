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
        txtFeedback = new TextBox();
        pnlFeedbackFooter = new Panel();
        lblFeedbackCount = new Label();
        pnlFeedbackHeader = new Panel();
        lblFeedbackTitle = new Label();
        lblFeedbackHint = new Label();
        pnlSplit = new Panel();
        pnlLeft = new Panel();
        gridDenied = new DataGridView();
        pnlDeniedFooter = new Panel();
        lblDeniedCount = new Label();
        pnlDeniedHeader = new Panel();
        lblDeniedTitle = new Label();
        lblDeniedHint = new Label();
        ((System.ComponentModel.ISupportInitialize)gridFeedback).BeginInit();
        ((System.ComponentModel.ISupportInitialize)gridDenied).BeginInit();
        pnlRight.SuspendLayout();
        pnlFeedbackFooter.SuspendLayout();
        pnlFeedbackHeader.SuspendLayout();
        pnlSplit.SuspendLayout();
        pnlLeft.SuspendLayout();
        pnlDeniedFooter.SuspendLayout();
        pnlDeniedHeader.SuspendLayout();
        SuspendLayout();
        // 
        // pnlRight
        // 
        pnlRight.Controls.Add(gridFeedback);
        pnlRight.Controls.Add(txtFeedback);
        pnlRight.Controls.Add(pnlFeedbackFooter);
        pnlRight.Controls.Add(pnlFeedbackHeader);
        pnlRight.Dock = DockStyle.Fill;
        pnlRight.BackColor = Color.White;
        pnlRight.BorderStyle = BorderStyle.FixedSingle;
        pnlRight.Padding = new Padding(16, 12, 16, 8);
        pnlRight.Location = new Point(546, 8);
        pnlRight.Name = "pnlRight";
        pnlRight.Size = new Size(534, 552);
        pnlRight.TabIndex = 0;
        // 
        // gridFeedback
        // 
        gridFeedback.Dock = DockStyle.Fill;
        gridFeedback.Location = new Point(16, 80);
        gridFeedback.Name = "gridFeedback";
        gridFeedback.Size = new Size(500, 330);
        gridFeedback.TabIndex = 0;
        gridFeedback.CellContentClick += gridFeedback_CellContentClick;
        gridFeedback.CurrentCellChanged += gridFeedback_CurrentCellChanged;
        // 
        // txtFeedback
        // 
        txtFeedback.Dock = DockStyle.Bottom;
        txtFeedback.Multiline = true;
        txtFeedback.ReadOnly = true;
        txtFeedback.ScrollBars = ScrollBars.Vertical;
        txtFeedback.BackColor = Color.FromArgb(244, 246, 246);
        txtFeedback.BorderStyle = BorderStyle.FixedSingle;
        txtFeedback.Location = new Point(16, 410);
        txtFeedback.Name = "txtFeedback";
        txtFeedback.Size = new Size(500, 100);
        txtFeedback.TabIndex = 1;
        // 
        // pnlFeedbackFooter
        // 
        pnlFeedbackFooter.Controls.Add(lblFeedbackCount);
        pnlFeedbackFooter.Dock = DockStyle.Bottom;
        pnlFeedbackFooter.Location = new Point(16, 510);
        pnlFeedbackFooter.Name = "pnlFeedbackFooter";
        pnlFeedbackFooter.Size = new Size(500, 32);
        pnlFeedbackFooter.TabIndex = 2;
        // 
        // lblFeedbackCount
        // 
        lblFeedbackCount.AutoSize = true;
        lblFeedbackCount.ForeColor = Color.FromArgb(98, 112, 120);
        lblFeedbackCount.Location = new Point(0, 10);
        lblFeedbackCount.Name = "lblFeedbackCount";
        lblFeedbackCount.TabIndex = 0;
        lblFeedbackCount.Text = "";
        // 
        // pnlFeedbackHeader
        // 
        pnlFeedbackHeader.Controls.Add(lblFeedbackTitle);
        pnlFeedbackHeader.Controls.Add(lblFeedbackHint);
        pnlFeedbackHeader.Dock = DockStyle.Top;
        pnlFeedbackHeader.Location = new Point(16, 12);
        pnlFeedbackHeader.Name = "pnlFeedbackHeader";
        pnlFeedbackHeader.Size = new Size(500, 68);
        pnlFeedbackHeader.TabIndex = 3;
        // 
        // lblFeedbackTitle
        // 
        lblFeedbackTitle.AutoSize = true;
        lblFeedbackTitle.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
        lblFeedbackTitle.Location = new Point(0, 0);
        lblFeedbackTitle.Name = "lblFeedbackTitle";
        lblFeedbackTitle.TabIndex = 0;
        lblFeedbackTitle.Text = "Open feedback && complaints";
        // 
        // lblFeedbackHint
        // 
        lblFeedbackHint.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        lblFeedbackHint.ForeColor = Color.FromArgb(98, 112, 120);
        lblFeedbackHint.Location = new Point(1, 26);
        lblFeedbackHint.Name = "lblFeedbackHint";
        lblFeedbackHint.Size = new Size(496, 38);
        lblFeedbackHint.TabIndex = 1;
        lblFeedbackHint.Text = "Pending and under-review entries. Resolving or dismissing needs resolution notes.";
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
        pnlLeft.Controls.Add(gridDenied);
        pnlLeft.Controls.Add(pnlDeniedFooter);
        pnlLeft.Controls.Add(pnlDeniedHeader);
        pnlLeft.Dock = DockStyle.Left;
        pnlLeft.BackColor = Color.White;
        pnlLeft.BorderStyle = BorderStyle.FixedSingle;
        pnlLeft.Padding = new Padding(16, 12, 16, 8);
        pnlLeft.Location = new Point(0, 8);
        pnlLeft.Name = "pnlLeft";
        pnlLeft.Size = new Size(534, 552);
        pnlLeft.TabIndex = 2;
        // 
        // gridDenied
        // 
        gridDenied.Dock = DockStyle.Fill;
        gridDenied.Location = new Point(16, 80);
        gridDenied.Name = "gridDenied";
        gridDenied.Size = new Size(500, 430);
        gridDenied.TabIndex = 0;
        gridDenied.CellContentClick += gridDenied_CellContentClick;
        // 
        // pnlDeniedFooter
        // 
        pnlDeniedFooter.Controls.Add(lblDeniedCount);
        pnlDeniedFooter.Dock = DockStyle.Bottom;
        pnlDeniedFooter.Location = new Point(16, 510);
        pnlDeniedFooter.Name = "pnlDeniedFooter";
        pnlDeniedFooter.Size = new Size(500, 32);
        pnlDeniedFooter.TabIndex = 1;
        // 
        // lblDeniedCount
        // 
        lblDeniedCount.AutoSize = true;
        lblDeniedCount.ForeColor = Color.FromArgb(98, 112, 120);
        lblDeniedCount.Location = new Point(0, 10);
        lblDeniedCount.Name = "lblDeniedCount";
        lblDeniedCount.TabIndex = 0;
        lblDeniedCount.Text = "";
        // 
        // pnlDeniedHeader
        // 
        pnlDeniedHeader.Controls.Add(lblDeniedTitle);
        pnlDeniedHeader.Controls.Add(lblDeniedHint);
        pnlDeniedHeader.Dock = DockStyle.Top;
        pnlDeniedHeader.Location = new Point(16, 12);
        pnlDeniedHeader.Name = "pnlDeniedHeader";
        pnlDeniedHeader.Size = new Size(500, 68);
        pnlDeniedHeader.TabIndex = 2;
        // 
        // lblDeniedTitle
        // 
        lblDeniedTitle.AutoSize = true;
        lblDeniedTitle.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
        lblDeniedTitle.Location = new Point(0, 0);
        lblDeniedTitle.Name = "lblDeniedTitle";
        lblDeniedTitle.TabIndex = 0;
        lblDeniedTitle.Text = "Override requests";
        // 
        // lblDeniedHint
        // 
        lblDeniedHint.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        lblDeniedHint.ForeColor = Color.FromArgb(98, 112, 120);
        lblDeniedHint.Location = new Point(1, 26);
        lblDeniedHint.Name = "lblDeniedHint";
        lblDeniedHint.Size = new Size(496, 38);
        lblDeniedHint.TabIndex = 1;
        lblDeniedHint.Text = "Denied check-ins that staff asked an Admin to let in. Approve lets the athlete in; Reject keeps them out. The entry itself stays Denied.";
        // 
        // OperationsTab
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        Size = new Size(1080, 560);
        Controls.Add(pnlRight);
        Controls.Add(pnlSplit);
        Controls.Add(pnlLeft);
        Name = "OperationsTab";
        ((System.ComponentModel.ISupportInitialize)gridFeedback).EndInit();
        ((System.ComponentModel.ISupportInitialize)gridDenied).EndInit();
        pnlRight.ResumeLayout(false);
        pnlRight.PerformLayout();
        pnlFeedbackFooter.ResumeLayout(false);
        pnlFeedbackFooter.PerformLayout();
        pnlFeedbackHeader.ResumeLayout(false);
        pnlFeedbackHeader.PerformLayout();
        pnlSplit.ResumeLayout(false);
        pnlSplit.PerformLayout();
        pnlLeft.ResumeLayout(false);
        pnlLeft.PerformLayout();
        pnlDeniedFooter.ResumeLayout(false);
        pnlDeniedFooter.PerformLayout();
        pnlDeniedHeader.ResumeLayout(false);
        pnlDeniedHeader.PerformLayout();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Panel pnlRight;
    private DataGridView gridFeedback;
    private TextBox txtFeedback;
    private Panel pnlFeedbackFooter;
    private Label lblFeedbackCount;
    private Panel pnlFeedbackHeader;
    private Label lblFeedbackTitle;
    private Label lblFeedbackHint;
    private Panel pnlSplit;
    private Panel pnlLeft;
    private DataGridView gridDenied;
    private Panel pnlDeniedFooter;
    private Label lblDeniedCount;
    private Panel pnlDeniedHeader;
    private Label lblDeniedTitle;
    private Label lblDeniedHint;
}
