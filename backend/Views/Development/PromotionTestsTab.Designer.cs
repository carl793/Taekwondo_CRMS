namespace NTA_CRMS.Views.Development;

partial class PromotionTestsTab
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
        components = new System.ComponentModel.Container();
        pnlRight = new Panel();
        grid = new DataGridView();
        flpRow = new FlowLayoutPanel();
        btnPay = new Button();
        btnAllowUnpaid = new Button();
        btnWithdraw = new Button();
        btnWaive = new Button();
        btnRefund = new Button();
        btnCorrect = new Button();
        pnlSteps = new Panel();
        btnAdd = new Button();
        btnCollect = new Button();
        btnResults = new Button();
        pnlMore = new Panel();
        btnMore = new Button();
        pnlEvent = new Panel();
        lblInfo = new Label();
        lblMoney = new Label();
        lblEvent = new Label();
        pnlGap = new Panel();
        pnlLeft = new Panel();
        gridEvents = new DataGridView();
        pnlToolbar = new Panel();
        cboStatus = new ComboBox();
        pnlHeader = new Panel();
        lblTitle = new Label();
        btnNew = new Button();
        mnuMore = new ContextMenuStrip(components);
        mnuEdit = new ToolStripMenuItem();
        mnuPdf = new ToolStripMenuItem();
        mnuExcel = new ToolStripMenuItem();
        mnuSeparator = new ToolStripSeparator();
        mnuCancelEvent = new ToolStripMenuItem();
        pnlRight.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)grid).BeginInit();
        flpRow.SuspendLayout();
        pnlSteps.SuspendLayout();
        pnlMore.SuspendLayout();
        pnlEvent.SuspendLayout();
        pnlLeft.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)gridEvents).BeginInit();
        pnlToolbar.SuspendLayout();
        pnlHeader.SuspendLayout();
        mnuMore.SuspendLayout();
        SuspendLayout();
        //
        // pnlRight
        //
        pnlRight.BackColor = Color.White;
        pnlRight.BorderStyle = BorderStyle.FixedSingle;
        pnlRight.Controls.Add(grid);
        pnlRight.Controls.Add(flpRow);
        pnlRight.Controls.Add(pnlSteps);
        pnlRight.Controls.Add(pnlEvent);
        pnlRight.Dock = DockStyle.Fill;
        pnlRight.Location = new Point(412, 8);
        pnlRight.Name = "pnlRight";
        pnlRight.Padding = new Padding(18, 14, 18, 8);
        pnlRight.Size = new Size(668, 552);
        pnlRight.TabIndex = 2;
        //
        // grid
        //
        grid.Dock = DockStyle.Fill;
        grid.Location = new Point(18, 148);
        grid.Name = "grid";
        grid.Size = new Size(632, 346);
        grid.TabIndex = 2;
        grid.CurrentCellChanged += grid_CurrentCellChanged;
        grid.CellDoubleClick += grid_CellDoubleClick;
        //
        // flpRow
        //
        flpRow.AutoSize = true;
        flpRow.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        flpRow.Controls.Add(btnPay);
        flpRow.Controls.Add(btnAllowUnpaid);
        flpRow.Controls.Add(btnWithdraw);
        flpRow.Controls.Add(btnWaive);
        flpRow.Controls.Add(btnRefund);
        flpRow.Controls.Add(btnCorrect);
        flpRow.Dock = DockStyle.Bottom;
        flpRow.Location = new Point(18, 494);
        flpRow.Name = "flpRow";
        flpRow.Padding = new Padding(0, 10, 0, 0);
        flpRow.Size = new Size(632, 50);
        flpRow.TabIndex = 3;
        //
        // btnPay
        //
        btnPay.Margin = new Padding(0, 0, 8, 6);
        btnPay.Name = "btnPay";
        btnPay.Size = new Size(62, 34);
        btnPay.TabIndex = 0;
        btnPay.Text = "Pay";
        btnPay.Click += btnPay_Click;
        //
        // btnAllowUnpaid
        //
        btnAllowUnpaid.Margin = new Padding(0, 0, 8, 6);
        btnAllowUnpaid.Name = "btnAllowUnpaid";
        btnAllowUnpaid.Size = new Size(112, 34);
        btnAllowUnpaid.TabIndex = 1;
        btnAllowUnpaid.Text = "Allow unpaid";
        btnAllowUnpaid.Click += btnAllowUnpaid_Click;
        //
        // btnWithdraw
        //
        btnWithdraw.Margin = new Padding(0, 0, 8, 6);
        btnWithdraw.Name = "btnWithdraw";
        btnWithdraw.Size = new Size(96, 34);
        btnWithdraw.TabIndex = 2;
        btnWithdraw.Text = "Withdraw";
        btnWithdraw.Click += btnWithdraw_Click;
        //
        // btnWaive
        //
        btnWaive.Margin = new Padding(0, 0, 8, 6);
        btnWaive.Name = "btnWaive";
        btnWaive.Size = new Size(96, 34);
        btnWaive.TabIndex = 3;
        btnWaive.Text = "Waive fee";
        btnWaive.Click += btnWaive_Click;
        //
        // btnRefund
        //
        btnRefund.Margin = new Padding(0, 0, 8, 6);
        btnRefund.Name = "btnRefund";
        btnRefund.Size = new Size(84, 34);
        btnRefund.TabIndex = 4;
        btnRefund.Text = "Refund";
        btnRefund.Click += btnRefund_Click;
        //
        // btnCorrect
        //
        btnCorrect.Margin = new Padding(0, 0, 8, 6);
        btnCorrect.Name = "btnCorrect";
        btnCorrect.Size = new Size(122, 34);
        btnCorrect.TabIndex = 5;
        btnCorrect.Text = "Correct result";
        btnCorrect.Click += btnCorrect_Click;
        //
        // pnlSteps
        //
        pnlSteps.Controls.Add(btnAdd);
        pnlSteps.Controls.Add(btnCollect);
        pnlSteps.Controls.Add(btnResults);
        pnlSteps.Controls.Add(pnlMore);
        pnlSteps.Dock = DockStyle.Top;
        pnlSteps.Location = new Point(18, 98);
        pnlSteps.Name = "pnlSteps";
        pnlSteps.Size = new Size(632, 50);
        pnlSteps.TabIndex = 1;
        //
        // btnAdd
        //
        btnAdd.Location = new Point(0, 6);
        btnAdd.Name = "btnAdd";
        btnAdd.Size = new Size(126, 34);
        btnAdd.TabIndex = 0;
        btnAdd.Text = "Add athletes";
        btnAdd.Click += btnAdd_Click;
        //
        // btnCollect
        //
        btnCollect.Location = new Point(134, 6);
        btnCollect.Name = "btnCollect";
        btnCollect.Size = new Size(118, 34);
        btnCollect.TabIndex = 1;
        btnCollect.Text = "Collect fees";
        btnCollect.Click += btnCollect_Click;
        //
        // btnResults
        //
        btnResults.Location = new Point(260, 6);
        btnResults.Name = "btnResults";
        btnResults.Size = new Size(134, 34);
        btnResults.TabIndex = 2;
        btnResults.Text = "Record results";
        btnResults.Click += btnResults_Click;
        //
        // pnlMore
        //
        pnlMore.Controls.Add(btnMore);
        pnlMore.Dock = DockStyle.Right;
        pnlMore.Location = new Point(540, 0);
        pnlMore.Name = "pnlMore";
        pnlMore.Padding = new Padding(0, 6, 0, 10);
        pnlMore.Size = new Size(92, 50);
        pnlMore.TabIndex = 3;
        //
        // btnMore
        //
        btnMore.Dock = DockStyle.Fill;
        btnMore.Location = new Point(0, 6);
        btnMore.Name = "btnMore";
        btnMore.Size = new Size(92, 34);
        btnMore.TabIndex = 0;
        btnMore.Text = "More";
        btnMore.TextImageRelation = TextImageRelation.TextBeforeImage;
        btnMore.Click += btnMore_Click;
        //
        // pnlEvent
        //
        pnlEvent.Controls.Add(lblInfo);
        pnlEvent.Controls.Add(lblMoney);
        pnlEvent.Controls.Add(lblEvent);
        pnlEvent.Dock = DockStyle.Top;
        pnlEvent.Location = new Point(18, 14);
        pnlEvent.Name = "pnlEvent";
        pnlEvent.Size = new Size(632, 84);
        pnlEvent.TabIndex = 0;
        //
        // lblInfo
        //
        lblInfo.Dock = DockStyle.Fill;
        lblInfo.ForeColor = Color.FromArgb(98, 112, 120);
        lblInfo.Location = new Point(0, 28);
        lblInfo.Name = "lblInfo";
        lblInfo.Size = new Size(632, 30);
        lblInfo.TabIndex = 1;
        lblInfo.UseMnemonic = false;
        //
        // lblMoney
        //
        lblMoney.Dock = DockStyle.Bottom;
        lblMoney.Location = new Point(0, 58);
        lblMoney.Name = "lblMoney";
        lblMoney.Size = new Size(632, 26);
        lblMoney.TabIndex = 2;
        lblMoney.UseMnemonic = false;
        //
        // lblEvent
        //
        lblEvent.AutoEllipsis = true;
        lblEvent.Dock = DockStyle.Top;
        lblEvent.Font = new Font("Segoe UI", 13F, FontStyle.Bold);
        lblEvent.Location = new Point(0, 0);
        lblEvent.Name = "lblEvent";
        lblEvent.Size = new Size(632, 28);
        lblEvent.TabIndex = 0;
        lblEvent.UseMnemonic = false;
        //
        // pnlGap
        //
        pnlGap.Dock = DockStyle.Left;
        pnlGap.Location = new Point(400, 8);
        pnlGap.Name = "pnlGap";
        pnlGap.Size = new Size(12, 552);
        pnlGap.TabIndex = 1;
        //
        // pnlLeft
        //
        pnlLeft.BackColor = Color.White;
        pnlLeft.BorderStyle = BorderStyle.FixedSingle;
        pnlLeft.Controls.Add(gridEvents);
        pnlLeft.Controls.Add(pnlToolbar);
        pnlLeft.Controls.Add(pnlHeader);
        pnlLeft.Dock = DockStyle.Left;
        pnlLeft.Location = new Point(0, 8);
        pnlLeft.Name = "pnlLeft";
        pnlLeft.Padding = new Padding(18, 14, 18, 8);
        pnlLeft.Size = new Size(400, 552);
        pnlLeft.TabIndex = 0;
        //
        // gridEvents
        //
        gridEvents.Dock = DockStyle.Fill;
        gridEvents.Location = new Point(18, 104);
        gridEvents.Name = "gridEvents";
        gridEvents.Size = new Size(364, 438);
        gridEvents.TabIndex = 2;
        gridEvents.CurrentCellChanged += gridEvents_CurrentCellChanged;
        //
        // pnlToolbar
        //
        pnlToolbar.Controls.Add(cboStatus);
        pnlToolbar.Dock = DockStyle.Top;
        pnlToolbar.Location = new Point(18, 58);
        pnlToolbar.Name = "pnlToolbar";
        pnlToolbar.Size = new Size(364, 46);
        pnlToolbar.TabIndex = 1;
        //
        // cboStatus
        //
        cboStatus.DropDownStyle = ComboBoxStyle.DropDownList;
        cboStatus.Location = new Point(3, 10);
        cboStatus.Name = "cboStatus";
        cboStatus.Size = new Size(180, 23);
        cboStatus.TabIndex = 0;
        cboStatus.SelectedIndexChanged += FilterChanged;
        //
        // pnlHeader
        //
        pnlHeader.Controls.Add(lblTitle);
        pnlHeader.Controls.Add(btnNew);
        pnlHeader.Dock = DockStyle.Top;
        pnlHeader.Location = new Point(18, 14);
        pnlHeader.Name = "pnlHeader";
        pnlHeader.Size = new Size(364, 44);
        pnlHeader.TabIndex = 0;
        //
        // lblTitle
        //
        lblTitle.AutoSize = true;
        lblTitle.Font = new Font("Segoe UI", 13F, FontStyle.Bold);
        lblTitle.Location = new Point(0, 7);
        lblTitle.Name = "lblTitle";
        lblTitle.Size = new Size(139, 23);
        lblTitle.TabIndex = 0;
        lblTitle.Text = "Promotion tests";
        //
        // btnNew
        //
        btnNew.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnNew.Location = new Point(250, 2);
        btnNew.Name = "btnNew";
        btnNew.Size = new Size(114, 34);
        btnNew.TabIndex = 1;
        btnNew.Text = "New test";
        btnNew.Click += btnNew_Click;
        //
        // mnuMore
        //
        mnuMore.Items.AddRange(new ToolStripItem[] { mnuEdit, mnuPdf, mnuExcel, mnuSeparator, mnuCancelEvent });
        mnuMore.Name = "mnuMore";
        mnuMore.Size = new Size(181, 98);
        //
        // mnuEdit
        //
        mnuEdit.Name = "mnuEdit";
        mnuEdit.Size = new Size(180, 22);
        mnuEdit.Text = "Edit test...";
        mnuEdit.Click += mnuEdit_Click;
        //
        // mnuPdf
        //
        mnuPdf.Name = "mnuPdf";
        mnuPdf.Size = new Size(180, 22);
        mnuPdf.Text = "Participant list (PDF)";
        mnuPdf.Click += mnuPdf_Click;
        //
        // mnuExcel
        //
        mnuExcel.Name = "mnuExcel";
        mnuExcel.Size = new Size(180, 22);
        mnuExcel.Text = "Participant list (Excel)";
        mnuExcel.Click += mnuExcel_Click;
        //
        // mnuSeparator
        //
        mnuSeparator.Name = "mnuSeparator";
        mnuSeparator.Size = new Size(177, 6);
        //
        // mnuCancelEvent
        //
        mnuCancelEvent.ForeColor = Color.FromArgb(181, 59, 67);
        mnuCancelEvent.Name = "mnuCancelEvent";
        mnuCancelEvent.Size = new Size(180, 22);
        mnuCancelEvent.Text = "Cancel test...";
        mnuCancelEvent.Click += mnuCancelEvent_Click;
        //
        // PromotionTestsTab
        //
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        Controls.Add(pnlRight);
        Controls.Add(pnlGap);
        Controls.Add(pnlLeft);
        Name = "PromotionTestsTab";
        Size = new Size(1080, 560);
        pnlRight.ResumeLayout(false);
        pnlRight.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)grid).EndInit();
        flpRow.ResumeLayout(false);
        pnlSteps.ResumeLayout(false);
        pnlMore.ResumeLayout(false);
        pnlEvent.ResumeLayout(false);
        pnlLeft.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)gridEvents).EndInit();
        pnlToolbar.ResumeLayout(false);
        pnlHeader.ResumeLayout(false);
        pnlHeader.PerformLayout();
        mnuMore.ResumeLayout(false);
        ResumeLayout(false);
    }

    #endregion

    private Panel pnlRight;
    private DataGridView grid;
    private FlowLayoutPanel flpRow;
    private Button btnPay;
    private Button btnAllowUnpaid;
    private Button btnWithdraw;
    private Button btnWaive;
    private Button btnRefund;
    private Button btnCorrect;
    private Panel pnlSteps;
    private Button btnAdd;
    private Button btnCollect;
    private Button btnResults;
    private Panel pnlMore;
    private Button btnMore;
    private Panel pnlEvent;
    private Label lblInfo;
    private Label lblMoney;
    private Label lblEvent;
    private Panel pnlGap;
    private Panel pnlLeft;
    private DataGridView gridEvents;
    private Panel pnlToolbar;
    private ComboBox cboStatus;
    private Panel pnlHeader;
    private Label lblTitle;
    private Button btnNew;
    private ContextMenuStrip mnuMore;
    private ToolStripMenuItem mnuEdit;
    private ToolStripMenuItem mnuPdf;
    private ToolStripMenuItem mnuExcel;
    private ToolStripSeparator mnuSeparator;
    private ToolStripMenuItem mnuCancelEvent;
}
