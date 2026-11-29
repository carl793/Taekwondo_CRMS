namespace NTA_CRMS.Views.Leads;

partial class EmailsTab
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
        pnlToolbar = new Panel();
        pnlHeader = new Panel();
        lblTitle = new Label();
        lblSubtitle = new Label();
        cboStatus = new ComboBox();
        cboTemplate = new ComboBox();
        lblCount = new Label();
        btnSendAll = new Button();
        ((System.ComponentModel.ISupportInitialize)grid).BeginInit();
        pnlCard.SuspendLayout();
        pnlFooter.SuspendLayout();
        pnlToolbar.SuspendLayout();
        pnlHeader.SuspendLayout();
        SuspendLayout();
        // 
        // pnlCard
        // 
        pnlCard.Controls.Add(grid);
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
        grid.Location = new Point(16, 200);
        grid.Name = "grid";
        grid.Size = new Size(1046, 300);
        grid.TabIndex = 0;
        grid.CellDoubleClick += grid_CellDoubleClick;
        grid.SelectionChanged += grid_SelectionChanged;
        grid.CellContentClick += grid_CellContentClick;
        // 
        // pnlFooter
        // 
        pnlFooter.Controls.Add(lblCount);
        pnlFooter.Controls.Add(btnSendAll);
        pnlFooter.Dock = DockStyle.Bottom;
        pnlFooter.Location = new Point(16, 500);
        pnlFooter.Name = "pnlFooter";
        pnlFooter.Size = new Size(1046, 44);
        pnlFooter.TabIndex = 1;
        // 
        // pnlToolbar
        // 
        pnlToolbar.Controls.Add(cboStatus);
        pnlToolbar.Controls.Add(cboTemplate);
        pnlToolbar.Dock = DockStyle.Top;
        pnlToolbar.Location = new Point(16, 150);
        pnlToolbar.Name = "pnlToolbar";
        pnlToolbar.Size = new Size(1046, 44);
        pnlToolbar.TabIndex = 2;
        // 
        // pnlHeader
        // 
        pnlHeader.Controls.Add(lblTitle);
        pnlHeader.Controls.Add(lblSubtitle);
        pnlHeader.Dock = DockStyle.Top;
        pnlHeader.Location = new Point(16, 12);
        pnlHeader.Name = "pnlHeader";
        pnlHeader.Size = new Size(1046, 52);
        pnlHeader.TabIndex = 3;
        // 
        // lblTitle
        // 
        lblTitle.AutoSize = true;
        lblTitle.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
        lblTitle.Location = new Point(0, 0);
        lblTitle.Name = "lblTitle";
        lblTitle.TabIndex = 0;
        lblTitle.Text = "Email review queue";
        // 
        // lblSubtitle
        // 
        lblSubtitle.AutoSize = true;
        lblSubtitle.ForeColor = Color.FromArgb(98, 112, 120);
        lblSubtitle.Location = new Point(1, 28);
        lblSubtitle.Name = "lblSubtitle";
        lblSubtitle.TabIndex = 1;
        lblSubtitle.Text = "System-drafted emails (trial reminders, no-show follow-ups, ...). A person reviews, edits and sends every one — nothing is sent automatically.";
        // 
        // cboStatus
        // 
        cboStatus.DropDownStyle = ComboBoxStyle.DropDownList;
        cboStatus.Location = new Point(0, 8);
        cboStatus.Name = "cboStatus";
        cboStatus.Size = new Size(200, 23);
        cboStatus.TabIndex = 0;
        cboStatus.SelectedIndexChanged += FilterChanged;
        // 
        // cboTemplate
        // 
        cboTemplate.DropDownStyle = ComboBoxStyle.DropDownList;
        cboTemplate.Location = new Point(210, 8);
        cboTemplate.Name = "cboTemplate";
        cboTemplate.Size = new Size(220, 23);
        cboTemplate.TabIndex = 1;
        cboTemplate.SelectedIndexChanged += FilterChanged;
        // 
        // btnSendAll
        // 
        btnSendAll.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnSendAll.Location = new Point(856, 6);
        btnSendAll.Name = "btnSendAll";
        btnSendAll.Size = new Size(190, 30);
        btnSendAll.TabIndex = 1;
        btnSendAll.Text = "Send all approved";
        btnSendAll.Click += btnSendAll_Click;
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
        // EmailsTab
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        Size = new Size(1080, 560);
        Controls.Add(pnlCard);
        Name = "EmailsTab";
        ((System.ComponentModel.ISupportInitialize)grid).EndInit();
        pnlCard.ResumeLayout(false);
        pnlCard.PerformLayout();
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
    private Panel pnlFooter;
    private Panel pnlToolbar;
    private Panel pnlHeader;
    private Label lblTitle;
    private Label lblSubtitle;
    private ComboBox cboStatus;
    private ComboBox cboTemplate;
    private Label lblCount;
    private Button btnSendAll;
}
