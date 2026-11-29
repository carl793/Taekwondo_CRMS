namespace NTA_CRMS.Views.Development;

partial class TournamentsTab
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
        grid = new DataGridView();
        flpActions = new FlowLayoutPanel();
        btnAdd = new Button();
        btnCollect = new Button();
        btnSubmit = new Button();
        btnPay = new Button();
        btnAllowUnpaid = new Button();
        btnDiscipline = new Button();
        btnWithdraw = new Button();
        btnWaive = new Button();
        btnRefund = new Button();
        btnReopen = new Button();
        btnEdit = new Button();
        btnCancelEvent = new Button();
        btnPdf = new Button();
        btnExcel = new Button();
        btnInternal = new Button();
        pnlEvent = new Panel();
        lblInfo = new Label();
        lblMoney = new Label();
        lblEvent = new Label();
        pnlGap = new Panel();
        pnlLeft = new Panel();
        gridEvents = new DataGridView();
        pnlToolbar = new Panel();
        lblStatus = new Label();
        cboStatus = new ComboBox();
        btnNew = new Button();
        pnlHeader = new Panel();
        lblTitle = new Label();
        lblSubtitle = new Label();
        ((System.ComponentModel.ISupportInitialize)grid).BeginInit();
        ((System.ComponentModel.ISupportInitialize)gridEvents).BeginInit();
        pnlRight.SuspendLayout();
        flpActions.SuspendLayout();
        pnlEvent.SuspendLayout();
        pnlGap.SuspendLayout();
        pnlLeft.SuspendLayout();
        pnlToolbar.SuspendLayout();
        pnlHeader.SuspendLayout();
        SuspendLayout();
        // 
        // pnlRight
        // 
        pnlRight.Controls.Add(grid);
        pnlRight.Controls.Add(flpActions);
        pnlRight.Controls.Add(pnlEvent);
        pnlRight.Dock = DockStyle.Fill;
        pnlRight.BackColor = Color.White;
        pnlRight.BorderStyle = BorderStyle.FixedSingle;
        pnlRight.Padding = new Padding(16, 12, 16, 8);
        pnlRight.Location = new Point(384, 8);
        pnlRight.Name = "pnlRight";
        pnlRight.Size = new Size(696, 552);
        pnlRight.TabIndex = 0;
        // 
        // grid
        // 
        grid.Dock = DockStyle.Fill;
        grid.Location = new Point(16, 108);
        grid.Name = "grid";
        grid.Size = new Size(662, 340);
        grid.TabIndex = 0;
        grid.CurrentCellChanged += grid_CurrentCellChanged;
        grid.CellDoubleClick += grid_CellDoubleClick;
        // 
        // flpActions
        // 
        flpActions.Controls.Add(btnAdd);
        flpActions.Controls.Add(btnCollect);
        flpActions.Controls.Add(btnSubmit);
        flpActions.Controls.Add(btnPay);
        flpActions.Controls.Add(btnAllowUnpaid);
        flpActions.Controls.Add(btnDiscipline);
        flpActions.Controls.Add(btnWithdraw);
        flpActions.Controls.Add(btnWaive);
        flpActions.Controls.Add(btnRefund);
        flpActions.Controls.Add(btnReopen);
        flpActions.Controls.Add(btnEdit);
        flpActions.Controls.Add(btnCancelEvent);
        flpActions.Controls.Add(btnPdf);
        flpActions.Controls.Add(btnExcel);
        flpActions.Controls.Add(btnInternal);
        flpActions.Dock = DockStyle.Bottom;
        flpActions.Padding = new Padding(0, 10, 0, 0);
        flpActions.AutoSize = true;
        flpActions.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        flpActions.Location = new Point(16, 448);
        flpActions.Name = "flpActions";
        flpActions.Size = new Size(662, 92);
        flpActions.TabIndex = 1;
        // 
        // btnAdd
        // 
        btnAdd.Margin = new Padding(0, 0, 6, 6);
        btnAdd.Name = "btnAdd";
        btnAdd.Size = new Size(110, 30);
        btnAdd.TabIndex = 0;
        btnAdd.Text = "Add athletes...";
        btnAdd.Click += btnAdd_Click;
        // 
        // btnCollect
        // 
        btnCollect.Margin = new Padding(0, 0, 6, 6);
        btnCollect.Name = "btnCollect";
        btnCollect.Size = new Size(110, 30);
        btnCollect.TabIndex = 1;
        btnCollect.Text = "Collect fees...";
        btnCollect.Click += btnCollect_Click;
        // 
        // btnSubmit
        // 
        btnSubmit.Margin = new Padding(0, 0, 6, 6);
        btnSubmit.Name = "btnSubmit";
        btnSubmit.Size = new Size(124, 30);
        btnSubmit.TabIndex = 2;
        btnSubmit.Text = "Submit roster...";
        btnSubmit.Click += btnSubmit_Click;
        // 
        // btnPay
        // 
        btnPay.Margin = new Padding(0, 0, 6, 6);
        btnPay.Name = "btnPay";
        btnPay.Size = new Size(80, 30);
        btnPay.TabIndex = 3;
        btnPay.Text = "Pay...";
        btnPay.Click += btnPay_Click;
        // 
        // btnAllowUnpaid
        // 
        btnAllowUnpaid.Margin = new Padding(0, 0, 6, 6);
        btnAllowUnpaid.Name = "btnAllowUnpaid";
        btnAllowUnpaid.Size = new Size(116, 30);
        btnAllowUnpaid.TabIndex = 4;
        btnAllowUnpaid.Text = "Allow unpaid...";
        btnAllowUnpaid.Click += btnAllowUnpaid_Click;
        // 
        // btnDiscipline
        // 
        btnDiscipline.Margin = new Padding(0, 0, 6, 6);
        btnDiscipline.Name = "btnDiscipline";
        btnDiscipline.Size = new Size(100, 30);
        btnDiscipline.TabIndex = 5;
        btnDiscipline.Text = "Discipline...";
        btnDiscipline.Click += btnDiscipline_Click;
        // 
        // btnWithdraw
        // 
        btnWithdraw.Margin = new Padding(0, 0, 6, 6);
        btnWithdraw.Name = "btnWithdraw";
        btnWithdraw.Size = new Size(100, 30);
        btnWithdraw.TabIndex = 6;
        btnWithdraw.Text = "Withdraw...";
        btnWithdraw.Click += btnWithdraw_Click;
        // 
        // btnWaive
        // 
        btnWaive.Margin = new Padding(0, 0, 6, 6);
        btnWaive.Name = "btnWaive";
        btnWaive.Size = new Size(94, 30);
        btnWaive.TabIndex = 7;
        btnWaive.Text = "Waive fee...";
        btnWaive.Click += btnWaive_Click;
        // 
        // btnRefund
        // 
        btnRefund.Margin = new Padding(0, 0, 6, 6);
        btnRefund.Name = "btnRefund";
        btnRefund.Size = new Size(90, 30);
        btnRefund.TabIndex = 8;
        btnRefund.Text = "Refund...";
        btnRefund.Click += btnRefund_Click;
        // 
        // btnReopen
        // 
        btnReopen.Margin = new Padding(0, 0, 6, 6);
        btnReopen.Name = "btnReopen";
        btnReopen.Size = new Size(92, 30);
        btnReopen.TabIndex = 9;
        btnReopen.Text = "Reopen...";
        btnReopen.Click += btnReopen_Click;
        // 
        // btnEdit
        // 
        btnEdit.Margin = new Padding(0, 0, 6, 6);
        btnEdit.Name = "btnEdit";
        btnEdit.Size = new Size(108, 30);
        btnEdit.TabIndex = 10;
        btnEdit.Text = "Edit event...";
        btnEdit.Click += btnEdit_Click;
        // 
        // btnCancelEvent
        // 
        btnCancelEvent.Margin = new Padding(0, 0, 6, 6);
        btnCancelEvent.Name = "btnCancelEvent";
        btnCancelEvent.Size = new Size(110, 30);
        btnCancelEvent.TabIndex = 11;
        btnCancelEvent.Text = "Cancel event...";
        btnCancelEvent.Click += btnCancelEvent_Click;
        // 
        // btnPdf
        // 
        btnPdf.Margin = new Padding(0, 0, 6, 6);
        btnPdf.Name = "btnPdf";
        btnPdf.Size = new Size(100, 30);
        btnPdf.TabIndex = 12;
        btnPdf.Text = "Roster (PDF)";
        btnPdf.Click += btnPdf_Click;
        // 
        // btnExcel
        // 
        btnExcel.Margin = new Padding(0, 0, 6, 6);
        btnExcel.Name = "btnExcel";
        btnExcel.Size = new Size(104, 30);
        btnExcel.TabIndex = 13;
        btnExcel.Text = "Roster (Excel)";
        btnExcel.Click += btnExcel_Click;
        // 
        // btnInternal
        // 
        btnInternal.Margin = new Padding(0, 0, 6, 6);
        btnInternal.Name = "btnInternal";
        btnInternal.Size = new Size(104, 30);
        btnInternal.TabIndex = 14;
        btnInternal.Text = "Internal copy";
        btnInternal.Click += btnInternal_Click;
        // 
        // pnlEvent
        // 
        pnlEvent.Controls.Add(lblInfo);
        pnlEvent.Controls.Add(lblMoney);
        pnlEvent.Controls.Add(lblEvent);
        pnlEvent.Dock = DockStyle.Top;
        pnlEvent.Location = new Point(16, 12);
        pnlEvent.Name = "pnlEvent";
        pnlEvent.Size = new Size(662, 96);
        pnlEvent.TabIndex = 2;
        // 
        // lblInfo
        // 
        lblInfo.Dock = DockStyle.Fill;
        lblInfo.ForeColor = Color.FromArgb(98, 112, 120);
        lblInfo.Location = new Point(0, 24);
        lblInfo.Name = "lblInfo";
        lblInfo.Size = new Size(662, 42);
        lblInfo.TabIndex = 0;
        lblInfo.Text = "";
        // 
        // lblMoney
        // 
        lblMoney.Dock = DockStyle.Bottom;
        lblMoney.Location = new Point(0, 66);
        lblMoney.Name = "lblMoney";
        lblMoney.Size = new Size(662, 30);
        lblMoney.TabIndex = 1;
        lblMoney.Text = "";
        // 
        // lblEvent
        // 
        lblEvent.Dock = DockStyle.Top;
        lblEvent.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
        lblEvent.AutoEllipsis = true;
        lblEvent.Location = new Point(0, 0);
        lblEvent.Name = "lblEvent";
        lblEvent.Size = new Size(662, 24);
        lblEvent.TabIndex = 2;
        lblEvent.Text = "";
        // 
        // pnlGap
        // 
        pnlGap.Dock = DockStyle.Left;
        pnlGap.Location = new Point(372, 8);
        pnlGap.Name = "pnlGap";
        pnlGap.Size = new Size(12, 552);
        pnlGap.TabIndex = 1;
        // 
        // pnlLeft
        // 
        pnlLeft.Controls.Add(gridEvents);
        pnlLeft.Controls.Add(pnlToolbar);
        pnlLeft.Controls.Add(pnlHeader);
        pnlLeft.Dock = DockStyle.Left;
        pnlLeft.BackColor = Color.White;
        pnlLeft.BorderStyle = BorderStyle.FixedSingle;
        pnlLeft.Padding = new Padding(16, 12, 16, 8);
        pnlLeft.Location = new Point(0, 8);
        pnlLeft.Name = "pnlLeft";
        pnlLeft.Size = new Size(372, 552);
        pnlLeft.TabIndex = 2;
        // 
        // gridEvents
        // 
        gridEvents.Dock = DockStyle.Fill;
        gridEvents.Location = new Point(16, 148);
        gridEvents.Name = "gridEvents";
        gridEvents.Size = new Size(338, 392);
        gridEvents.TabIndex = 0;
        gridEvents.CurrentCellChanged += gridEvents_CurrentCellChanged;
        // 
        // pnlToolbar
        // 
        pnlToolbar.Controls.Add(lblStatus);
        pnlToolbar.Controls.Add(cboStatus);
        pnlToolbar.Controls.Add(btnNew);
        pnlToolbar.Dock = DockStyle.Top;
        pnlToolbar.Location = new Point(16, 92);
        pnlToolbar.Name = "pnlToolbar";
        pnlToolbar.Size = new Size(338, 56);
        pnlToolbar.TabIndex = 1;
        // 
        // lblStatus
        // 
        lblStatus.AutoSize = true;
        lblStatus.ForeColor = Color.FromArgb(98, 112, 120);
        lblStatus.Location = new Point(0, 2);
        lblStatus.Name = "lblStatus";
        lblStatus.TabIndex = 0;
        lblStatus.Text = "Status";
        // 
        // cboStatus
        // 
        cboStatus.DropDownStyle = ComboBoxStyle.DropDownList;
        cboStatus.Location = new Point(0, 22);
        cboStatus.Name = "cboStatus";
        cboStatus.Size = new Size(150, 23);
        cboStatus.TabIndex = 1;
        cboStatus.SelectedIndexChanged += FilterChanged;
        // 
        // btnNew
        // 
        btnNew.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnNew.Location = new Point(198, 19);
        btnNew.Name = "btnNew";
        btnNew.Size = new Size(140, 28);
        btnNew.TabIndex = 2;
        btnNew.Text = "New tournament...";
        btnNew.Click += btnNew_Click;
        // 
        // pnlHeader
        // 
        pnlHeader.Controls.Add(lblTitle);
        pnlHeader.Controls.Add(lblSubtitle);
        pnlHeader.Dock = DockStyle.Top;
        pnlHeader.Location = new Point(16, 12);
        pnlHeader.Name = "pnlHeader";
        pnlHeader.Size = new Size(338, 80);
        pnlHeader.TabIndex = 2;
        // 
        // lblTitle
        // 
        lblTitle.AutoSize = true;
        lblTitle.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
        lblTitle.Location = new Point(0, 0);
        lblTitle.Name = "lblTitle";
        lblTitle.TabIndex = 0;
        lblTitle.Text = "Tournament rosters";
        // 
        // lblSubtitle
        // 
        lblSubtitle.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        lblSubtitle.ForeColor = Color.FromArgb(98, 112, 120);
        lblSubtitle.Location = new Point(1, 26);
        lblSubtitle.Name = "lblSubtitle";
        lblSubtitle.Size = new Size(334, 52);
        lblSubtitle.TabIndex = 1;
        lblSubtitle.Text = "Enlist many athletes at once. Divisions are derived; submit and export the official roster.";
        // 
        // TournamentsTab
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        Size = new Size(1080, 560);
        Controls.Add(pnlRight);
        Controls.Add(pnlGap);
        Controls.Add(pnlLeft);
        Name = "TournamentsTab";
        ((System.ComponentModel.ISupportInitialize)grid).EndInit();
        ((System.ComponentModel.ISupportInitialize)gridEvents).EndInit();
        pnlRight.ResumeLayout(false);
        pnlRight.PerformLayout();
        flpActions.ResumeLayout(false);
        flpActions.PerformLayout();
        pnlEvent.ResumeLayout(false);
        pnlEvent.PerformLayout();
        pnlGap.ResumeLayout(false);
        pnlGap.PerformLayout();
        pnlLeft.ResumeLayout(false);
        pnlLeft.PerformLayout();
        pnlToolbar.ResumeLayout(false);
        pnlToolbar.PerformLayout();
        pnlHeader.ResumeLayout(false);
        pnlHeader.PerformLayout();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Panel pnlRight;
    private DataGridView grid;
    private FlowLayoutPanel flpActions;
    private Button btnAdd;
    private Button btnCollect;
    private Button btnSubmit;
    private Button btnPay;
    private Button btnAllowUnpaid;
    private Button btnDiscipline;
    private Button btnWithdraw;
    private Button btnWaive;
    private Button btnRefund;
    private Button btnReopen;
    private Button btnEdit;
    private Button btnCancelEvent;
    private Button btnPdf;
    private Button btnExcel;
    private Button btnInternal;
    private Panel pnlEvent;
    private Label lblInfo;
    private Label lblMoney;
    private Label lblEvent;
    private Panel pnlGap;
    private Panel pnlLeft;
    private DataGridView gridEvents;
    private Panel pnlToolbar;
    private Label lblStatus;
    private ComboBox cboStatus;
    private Button btnNew;
    private Panel pnlHeader;
    private Label lblTitle;
    private Label lblSubtitle;
}
