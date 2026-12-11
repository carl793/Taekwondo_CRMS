namespace NTA_CRMS.Dialogs;

partial class AthleteProfileForm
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
        tabs = new TabControl();
        pageOverview = new TabPage();
        pnlOverview = new Panel();
        pnlIdentity = new Panel();
        portrait = new NTA_CRMS.UI.Camera.AthletePortrait();
        lblIdentity = new Label();
        btnShowCode = new Button();
        btnPhotoAction = new Button();
        btnReplaceCode = new Button();
        pageAttendance = new TabPage();
        gridCheckIns = new DataGridView();
        lblAttendance = new Label();
        pageDevelopment = new TabPage();
        pnlDevelopment = new Panel();
        pnlFooter = new Panel();
        lblFooterNote = new Label();
        btnClose = new Button();
        pnlHeader = new Panel();
        lblName = new Label();
        lblSummary = new Label();
        btnEdit = new Button();
        ((System.ComponentModel.ISupportInitialize)gridCheckIns).BeginInit();
        tabs.SuspendLayout();
        pageOverview.SuspendLayout();
        pnlOverview.SuspendLayout();
        pnlIdentity.SuspendLayout();
        pageAttendance.SuspendLayout();
        pageDevelopment.SuspendLayout();
        pnlDevelopment.SuspendLayout();
        pnlFooter.SuspendLayout();
        pnlHeader.SuspendLayout();
        SuspendLayout();
        // 
        // tabs
        // 
        tabs.Controls.Add(pageOverview);
        tabs.Controls.Add(pageAttendance);
        tabs.Controls.Add(pageDevelopment);
        tabs.Dock = DockStyle.Fill;
        tabs.Location = new Point(0, 84);
        tabs.Name = "tabs";
        tabs.Size = new Size(1000, 470);
        tabs.TabIndex = 0;
        // 
        // pageOverview
        // 
        pageOverview.Controls.Add(pnlOverview);
        pageOverview.Controls.Add(pnlIdentity);
        pageOverview.BackColor = Color.White;
        pageOverview.Padding = new Padding(12);
        pageOverview.Location = new Point(4, 24);
        pageOverview.Name = "pageOverview";
        pageOverview.Size = new Size(992, 442);
        pageOverview.TabIndex = 0;
        pageOverview.Text = "Overview";
        // 
        // pnlOverview
        // 
        pnlOverview.Dock = DockStyle.Fill;
        pnlOverview.AutoScroll = true;
        pnlOverview.Location = new Point(216, 12);
        pnlOverview.Name = "pnlOverview";
        pnlOverview.Size = new Size(764, 418);
        pnlOverview.TabIndex = 0;
        //
        // pnlIdentity
        //
        pnlIdentity.Controls.Add(portrait);
        pnlIdentity.Controls.Add(lblIdentity);
        pnlIdentity.Controls.Add(btnShowCode);
        pnlIdentity.Controls.Add(btnPhotoAction);
        pnlIdentity.Controls.Add(btnReplaceCode);
        pnlIdentity.Dock = DockStyle.Left;
        pnlIdentity.Location = new Point(12, 12);
        pnlIdentity.Name = "pnlIdentity";
        pnlIdentity.Size = new Size(204, 418);
        pnlIdentity.TabIndex = 1;
        //
        // portrait
        //
        portrait.Location = new Point(0, 0);
        portrait.Name = "portrait";
        portrait.Size = new Size(188, 188);
        portrait.TabIndex = 0;
        //
        // lblIdentity
        //
        lblIdentity.Location = new Point(0, 194);
        lblIdentity.Name = "lblIdentity";
        lblIdentity.Size = new Size(188, 40);
        lblIdentity.TabIndex = 1;
        lblIdentity.Text = "";
        lblIdentity.TextAlign = ContentAlignment.TopCenter;
        //
        // btnShowCode
        //
        btnShowCode.Location = new Point(0, 238);
        btnShowCode.Name = "btnShowCode";
        btnShowCode.Size = new Size(188, 32);
        btnShowCode.TabIndex = 2;
        btnShowCode.Text = "Show QR code";
        btnShowCode.Click += btnShowCode_Click;
        //
        // btnPhotoAction
        //
        btnPhotoAction.Location = new Point(0, 278);
        btnPhotoAction.Name = "btnPhotoAction";
        btnPhotoAction.Size = new Size(188, 32);
        btnPhotoAction.TabIndex = 3;
        btnPhotoAction.Text = "Add photo...";
        btnPhotoAction.Click += btnPhotoAction_Click;
        //
        // btnReplaceCode
        //
        btnReplaceCode.Location = new Point(0, 318);
        btnReplaceCode.Name = "btnReplaceCode";
        btnReplaceCode.Size = new Size(188, 32);
        btnReplaceCode.TabIndex = 4;
        btnReplaceCode.Text = "Replace QR code...";
        btnReplaceCode.Visible = false;
        btnReplaceCode.Click += btnReplaceCode_Click;
        // 
        // pageAttendance
        // 
        pageAttendance.Controls.Add(gridCheckIns);
        pageAttendance.Controls.Add(lblAttendance);
        pageAttendance.BackColor = Color.White;
        pageAttendance.Padding = new Padding(12);
        pageAttendance.Location = new Point(4, 24);
        pageAttendance.Name = "pageAttendance";
        pageAttendance.Size = new Size(992, 442);
        pageAttendance.TabIndex = 1;
        pageAttendance.Text = "Attendance";
        // 
        // gridCheckIns
        // 
        gridCheckIns.Dock = DockStyle.Fill;
        gridCheckIns.Location = new Point(12, 72);
        gridCheckIns.Name = "gridCheckIns";
        gridCheckIns.Size = new Size(968, 358);
        gridCheckIns.TabIndex = 0;
        // 
        // lblAttendance
        // 
        lblAttendance.Dock = DockStyle.Top;
        lblAttendance.Location = new Point(12, 12);
        lblAttendance.Name = "lblAttendance";
        lblAttendance.Size = new Size(968, 60);
        lblAttendance.TabIndex = 1;
        lblAttendance.Text = "";
        // 
        // pageDevelopment
        // 
        pageDevelopment.Controls.Add(pnlDevelopment);
        pageDevelopment.BackColor = Color.White;
        pageDevelopment.Padding = new Padding(12);
        pageDevelopment.Location = new Point(4, 24);
        pageDevelopment.Name = "pageDevelopment";
        pageDevelopment.Size = new Size(992, 442);
        pageDevelopment.TabIndex = 2;
        pageDevelopment.Text = "Development history";
        // 
        // pnlDevelopment
        // 
        pnlDevelopment.Dock = DockStyle.Fill;
        pnlDevelopment.AutoScroll = true;
        pnlDevelopment.Location = new Point(12, 12);
        pnlDevelopment.Name = "pnlDevelopment";
        pnlDevelopment.Size = new Size(968, 418);
        pnlDevelopment.TabIndex = 0;
        // 
        // pnlFooter
        // 
        pnlFooter.Controls.Add(lblFooterNote);
        pnlFooter.Controls.Add(btnClose);
        pnlFooter.Dock = DockStyle.Bottom;
        pnlFooter.Location = new Point(0, 554);
        pnlFooter.Name = "pnlFooter";
        pnlFooter.Size = new Size(1000, 52);
        pnlFooter.TabIndex = 1;
        // 
        // lblFooterNote
        // 
        lblFooterNote.AutoSize = true;
        lblFooterNote.ForeColor = Color.FromArgb(98, 112, 120);
        lblFooterNote.Location = new Point(16, 18);
        lblFooterNote.Name = "lblFooterNote";
        lblFooterNote.TabIndex = 0;
        lblFooterNote.Text = "";
        // 
        // btnClose
        // 
        btnClose.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnClose.Location = new Point(884, 11);
        btnClose.Name = "btnClose";
        btnClose.Size = new Size(100, 30);
        btnClose.TabIndex = 1;
        btnClose.Text = "Close";
        btnClose.Click += btnClose_Click;
        // 
        // pnlHeader
        // 
        pnlHeader.Controls.Add(lblName);
        pnlHeader.Controls.Add(lblSummary);
        pnlHeader.Controls.Add(btnEdit);
        pnlHeader.Dock = DockStyle.Top;
        pnlHeader.BackColor = Color.White;
        pnlHeader.Location = new Point(0, 0);
        pnlHeader.Name = "pnlHeader";
        pnlHeader.Size = new Size(1000, 84);
        pnlHeader.TabIndex = 2;
        // 
        // lblName
        // 
        lblName.AutoSize = true;
        lblName.Font = new Font("Segoe UI", 14F, FontStyle.Bold);
        lblName.Location = new Point(16, 12);
        lblName.Name = "lblName";
        lblName.TabIndex = 0;
        lblName.Text = "Athlete";
        // 
        // lblSummary
        // 
        lblSummary.ForeColor = Color.FromArgb(98, 112, 120);
        lblSummary.Location = new Point(18, 48);
        lblSummary.Name = "lblSummary";
        lblSummary.Size = new Size(780, 22);
        lblSummary.TabIndex = 1;
        lblSummary.Text = "";
        // 
        // btnEdit
        // 
        btnEdit.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnEdit.Location = new Point(844, 24);
        btnEdit.Name = "btnEdit";
        btnEdit.Size = new Size(140, 30);
        btnEdit.TabIndex = 2;
        btnEdit.Text = "Edit details";
        btnEdit.Click += btnEdit_Click;
        // 
        // AthleteProfileForm
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(1000, 606);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        CancelButton = btnClose;
        Text = "Athlete profile";
        Controls.Add(tabs);
        Controls.Add(pnlFooter);
        Controls.Add(pnlHeader);
        Name = "AthleteProfileForm";
        ((System.ComponentModel.ISupportInitialize)gridCheckIns).EndInit();
        tabs.ResumeLayout(false);
        tabs.PerformLayout();
        pageOverview.ResumeLayout(false);
        pageOverview.PerformLayout();
        pnlOverview.ResumeLayout(false);
        pnlOverview.PerformLayout();
        pnlIdentity.ResumeLayout(false);
        pageAttendance.ResumeLayout(false);
        pageAttendance.PerformLayout();
        pageDevelopment.ResumeLayout(false);
        pageDevelopment.PerformLayout();
        pnlDevelopment.ResumeLayout(false);
        pnlDevelopment.PerformLayout();
        pnlFooter.ResumeLayout(false);
        pnlFooter.PerformLayout();
        pnlHeader.ResumeLayout(false);
        pnlHeader.PerformLayout();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private TabControl tabs;
    private TabPage pageOverview;
    private Panel pnlOverview;
    private Panel pnlIdentity;
    private NTA_CRMS.UI.Camera.AthletePortrait portrait;
    private Label lblIdentity;
    private Button btnShowCode;
    private Button btnPhotoAction;
    private Button btnReplaceCode;
    private TabPage pageAttendance;
    private DataGridView gridCheckIns;
    private Label lblAttendance;
    private TabPage pageDevelopment;
    private Panel pnlDevelopment;
    private Panel pnlFooter;
    private Label lblFooterNote;
    private Button btnClose;
    private Panel pnlHeader;
    private Label lblName;
    private Label lblSummary;
    private Button btnEdit;
}
