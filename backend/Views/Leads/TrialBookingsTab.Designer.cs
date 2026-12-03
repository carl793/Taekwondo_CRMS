namespace NTA_CRMS.Views.Leads;

partial class TrialBookingsTab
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
        pnlFooter = new Panel();
        lblCount = new Label();
        pnlActions = new Panel();
        btnOpenLead = new Button();
        btnCancelTrial = new Button();
        btnReschedule = new Button();
        btnNoShow = new Button();
        btnAttended = new Button();
        pnlToolbar = new Panel();
        txtSearch = new TextBox();
        cboStatus = new ComboBox();
        btnDates = new Button();
        ((System.ComponentModel.ISupportInitialize)grid).BeginInit();
        pnlCard.SuspendLayout();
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
        grid.Size = new Size(1038, 404);
        grid.TabIndex = 2;
        grid.CellDoubleClick += grid_CellDoubleClick;
        grid.SelectionChanged += grid_SelectionChanged;
        //
        // pnlFooter
        //
        pnlFooter.Controls.Add(lblCount);
        pnlFooter.Dock = DockStyle.Bottom;
        pnlFooter.Location = new Point(20, 512);
        pnlFooter.Name = "pnlFooter";
        pnlFooter.Size = new Size(1038, 32);
        pnlFooter.TabIndex = 3;
        //
        // lblCount
        //
        lblCount.AutoSize = true;
        lblCount.ForeColor = Color.FromArgb(98, 112, 120);
        lblCount.Location = new Point(2, 9);
        lblCount.Name = "lblCount";
        lblCount.Size = new Size(0, 15);
        lblCount.TabIndex = 0;
        //
        // pnlActions
        //
        pnlActions.Controls.Add(btnOpenLead);
        pnlActions.Controls.Add(btnCancelTrial);
        pnlActions.Controls.Add(btnReschedule);
        pnlActions.Controls.Add(btnNoShow);
        pnlActions.Controls.Add(btnAttended);
        pnlActions.Dock = DockStyle.Top;
        pnlActions.Location = new Point(20, 60);
        pnlActions.Name = "pnlActions";
        pnlActions.Size = new Size(1038, 48);
        pnlActions.TabIndex = 1;
        //
        // btnOpenLead
        //
        btnOpenLead.Location = new Point(3, 7);
        btnOpenLead.Name = "btnOpenLead";
        btnOpenLead.Size = new Size(116, 34);
        btnOpenLead.TabIndex = 0;
        btnOpenLead.Text = "Open lead";
        btnOpenLead.Click += btnOpenLead_Click;
        //
        // btnCancelTrial
        //
        btnCancelTrial.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnCancelTrial.Location = new Point(538, 7);
        btnCancelTrial.Name = "btnCancelTrial";
        btnCancelTrial.Size = new Size(124, 34);
        btnCancelTrial.TabIndex = 1;
        btnCancelTrial.Text = "Cancel trial";
        btnCancelTrial.Click += btnCancelTrial_Click;
        //
        // btnReschedule
        //
        btnReschedule.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnReschedule.Location = new Point(668, 7);
        btnReschedule.Name = "btnReschedule";
        btnReschedule.Size = new Size(122, 34);
        btnReschedule.TabIndex = 2;
        btnReschedule.Text = "Reschedule...";
        btnReschedule.Click += btnReschedule_Click;
        //
        // btnNoShow
        //
        btnNoShow.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnNoShow.Location = new Point(796, 7);
        btnNoShow.Name = "btnNoShow";
        btnNoShow.Size = new Size(112, 34);
        btnNoShow.TabIndex = 3;
        btnNoShow.Text = "No-show";
        btnNoShow.Click += btnNoShow_Click;
        //
        // btnAttended
        //
        btnAttended.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnAttended.Location = new Point(914, 7);
        btnAttended.Name = "btnAttended";
        btnAttended.Size = new Size(124, 34);
        btnAttended.TabIndex = 4;
        btnAttended.Text = "Mark attended";
        btnAttended.Click += btnAttended_Click;
        //
        // pnlToolbar
        //
        pnlToolbar.Controls.Add(txtSearch);
        pnlToolbar.Controls.Add(cboStatus);
        pnlToolbar.Controls.Add(btnDates);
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
        txtSearch.PlaceholderText = "Search lead";
        txtSearch.Size = new Size(220, 23);
        txtSearch.TabIndex = 0;
        txtSearch.TextChanged += FilterChanged;
        //
        // cboStatus
        //
        cboStatus.DropDownStyle = ComboBoxStyle.DropDownList;
        cboStatus.Location = new Point(239, 12);
        cboStatus.Name = "cboStatus";
        cboStatus.Size = new Size(200, 23);
        cboStatus.TabIndex = 1;
        cboStatus.SelectedIndexChanged += FilterChanged;
        //
        // btnDates
        //
        btnDates.Location = new Point(457, 12);
        btnDates.Name = "btnDates";
        btnDates.Size = new Size(180, 23);
        btnDates.TabIndex = 2;
        btnDates.Text = "Any date";
        btnDates.TextAlign = ContentAlignment.MiddleLeft;
        //
        // TrialBookingsTab
        //
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        Controls.Add(pnlCard);
        Name = "TrialBookingsTab";
        Size = new Size(1080, 560);
        ((System.ComponentModel.ISupportInitialize)grid).EndInit();
        pnlCard.ResumeLayout(false);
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
    private Panel pnlFooter;
    private Label lblCount;
    private Panel pnlActions;
    private Button btnOpenLead;
    private Button btnCancelTrial;
    private Button btnReschedule;
    private Button btnNoShow;
    private Button btnAttended;
    private Panel pnlToolbar;
    private TextBox txtSearch;
    private ComboBox cboStatus;
    private Button btnDates;
}
