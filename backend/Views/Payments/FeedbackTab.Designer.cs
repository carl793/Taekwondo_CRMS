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
        pnlToolbar = new Panel();
        pnlHeader = new Panel();
        lblTitle = new Label();
        lblSubtitle = new Label();
        cboType = new ComboBox();
        cboStatus = new ComboBox();
        btnLog = new Button();
        lblCount = new Label();
        lblAdminNote = new Label();
        ((System.ComponentModel.ISupportInitialize)grid).BeginInit();
        pnlCard.SuspendLayout();
        pnlDetails.SuspendLayout();
        pnlFooter.SuspendLayout();
        pnlToolbar.SuspendLayout();
        pnlHeader.SuspendLayout();
        SuspendLayout();
        // 
        // pnlCard
        // 
        pnlCard.Controls.Add(grid);
        pnlCard.Controls.Add(pnlDetails);
        pnlCard.Controls.Add(pnlFooter);
        pnlCard.Controls.Add(pnlToolbar);
        pnlCard.Controls.Add(pnlHeader);
        pnlCard.Dock = DockStyle.Fill;
        pnlCard.BackColor = Color.White;
        pnlCard.BorderStyle = BorderStyle.FixedSingle;
        pnlCard.Padding = new Padding(16, 12, 16, 6);
        pnlCard.Location = new Point(0, 8);
        pnlCard.Name = "pnlCard";
        pnlCard.Size = new Size(1080, 552);
        pnlCard.TabIndex = 0;
        // 
        // grid
        // 
        grid.Dock = DockStyle.Fill;
        grid.Location = new Point(16, 120);
        grid.Name = "grid";
        grid.Size = new Size(1046, 300);
        grid.TabIndex = 0;
        grid.CellDoubleClick += grid_CellDoubleClick;
        grid.SelectionChanged += grid_SelectionChanged;
        grid.CellContentClick += grid_CellContentClick;
        // 
        // pnlDetails
        // 
        pnlDetails.Controls.Add(txtDetails);
        pnlDetails.Dock = DockStyle.Bottom;
        pnlDetails.Padding = new Padding(0, 8, 0, 0);
        pnlDetails.Location = new Point(16, 420);
        pnlDetails.Name = "pnlDetails";
        pnlDetails.Size = new Size(1046, 96);
        pnlDetails.TabIndex = 1;
        // 
        // txtDetails
        // 
        txtDetails.Dock = DockStyle.Fill;
        txtDetails.Multiline = true;
        txtDetails.ReadOnly = true;
        txtDetails.ScrollBars = ScrollBars.Vertical;
        txtDetails.BackColor = Color.FromArgb(244, 246, 246);
        txtDetails.BorderStyle = BorderStyle.FixedSingle;
        txtDetails.Location = new Point(0, 8);
        txtDetails.Name = "txtDetails";
        txtDetails.Size = new Size(1046, 88);
        txtDetails.TabIndex = 0;
        // 
        // pnlFooter
        // 
        pnlFooter.Controls.Add(lblCount);
        pnlFooter.Controls.Add(lblAdminNote);
        pnlFooter.Dock = DockStyle.Bottom;
        pnlFooter.Location = new Point(16, 500);
        pnlFooter.Name = "pnlFooter";
        pnlFooter.Size = new Size(1046, 44);
        pnlFooter.TabIndex = 2;
        // 
        // pnlToolbar
        // 
        pnlToolbar.Controls.Add(cboType);
        pnlToolbar.Controls.Add(cboStatus);
        pnlToolbar.Controls.Add(btnLog);
        pnlToolbar.Dock = DockStyle.Top;
        pnlToolbar.Location = new Point(16, 70);
        pnlToolbar.Name = "pnlToolbar";
        pnlToolbar.Size = new Size(1046, 44);
        pnlToolbar.TabIndex = 3;
        // 
        // pnlHeader
        // 
        pnlHeader.Controls.Add(lblTitle);
        pnlHeader.Controls.Add(lblSubtitle);
        pnlHeader.Dock = DockStyle.Top;
        pnlHeader.Location = new Point(16, 12);
        pnlHeader.Name = "pnlHeader";
        pnlHeader.Size = new Size(1046, 56);
        pnlHeader.TabIndex = 4;
        // 
        // lblTitle
        // 
        lblTitle.AutoSize = true;
        lblTitle.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
        lblTitle.Location = new Point(0, 0);
        lblTitle.Name = "lblTitle";
        lblTitle.TabIndex = 0;
        lblTitle.Text = "Feedback && complaints";
        // 
        // lblSubtitle
        // 
        lblSubtitle.ForeColor = Color.FromArgb(98, 112, 120);
        lblSubtitle.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        lblSubtitle.Location = new Point(1, 28);
        lblSubtitle.Name = "lblSubtitle";
        lblSubtitle.Size = new Size(1040, 24);
        lblSubtitle.TabIndex = 1;
        lblSubtitle.Text = "The optional athlete identifies the filer; \"About\" identifies the Staff or Manager subject. Only an Admin can resolve or dismiss; Admins are never in the subject list.";
        // 
        // cboType
        // 
        cboType.DropDownStyle = ComboBoxStyle.DropDownList;
        cboType.Location = new Point(0, 8);
        cboType.Name = "cboType";
        cboType.Size = new Size(160, 23);
        cboType.TabIndex = 0;
        cboType.SelectedIndexChanged += FilterChanged;
        // 
        // cboStatus
        // 
        cboStatus.DropDownStyle = ComboBoxStyle.DropDownList;
        cboStatus.Location = new Point(170, 8);
        cboStatus.Name = "cboStatus";
        cboStatus.Size = new Size(170, 23);
        cboStatus.TabIndex = 1;
        cboStatus.SelectedIndexChanged += FilterChanged;
        // 
        // btnLog
        // 
        btnLog.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnLog.Location = new Point(836, 4);
        btnLog.Name = "btnLog";
        btnLog.Size = new Size(210, 32);
        btnLog.TabIndex = 2;
        btnLog.Text = "Log feedback / complaint";
        btnLog.Click += btnLog_Click;
        // 
        // lblCount
        // 
        lblCount.AutoSize = true;
        lblCount.ForeColor = Color.FromArgb(98, 112, 120);
        lblCount.Location = new Point(0, 12);
        lblCount.Name = "lblCount";
        lblCount.TabIndex = 0;
        lblCount.Text = "";
        // 
        // lblAdminNote
        // 
        lblAdminNote.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        lblAdminNote.ForeColor = Color.FromArgb(98, 112, 120);
        lblAdminNote.TextAlign = ContentAlignment.TopRight;
        lblAdminNote.Location = new Point(446, 12);
        lblAdminNote.Name = "lblAdminNote";
        lblAdminNote.Size = new Size(600, 20);
        lblAdminNote.TabIndex = 1;
        lblAdminNote.Text = "";
        // 
        // FeedbackTab
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        Size = new Size(1080, 560);
        Controls.Add(pnlCard);
        Name = "FeedbackTab";
        ((System.ComponentModel.ISupportInitialize)grid).EndInit();
        pnlCard.ResumeLayout(false);
        pnlCard.PerformLayout();
        pnlDetails.ResumeLayout(false);
        pnlDetails.PerformLayout();
        pnlFooter.ResumeLayout(false);
        pnlFooter.PerformLayout();
        pnlToolbar.ResumeLayout(false);
        pnlToolbar.PerformLayout();
        pnlHeader.ResumeLayout(false);
        pnlHeader.PerformLayout();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Panel pnlCard;
    private DataGridView grid;
    private Panel pnlDetails;
    private TextBox txtDetails;
    private Panel pnlFooter;
    private Panel pnlToolbar;
    private Panel pnlHeader;
    private Label lblTitle;
    private Label lblSubtitle;
    private ComboBox cboType;
    private ComboBox cboStatus;
    private Button btnLog;
    private Label lblCount;
    private Label lblAdminNote;
}
