namespace NTA_CRMS.Views.Business;

partial class AuditLogsTab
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
        btnDates = new Button();
        cboUser = new ComboBox();
        cboAction = new ComboBox();
        cboScope = new ComboBox();
        txtSearch = new TextBox();
        btnClear = new Button();
        pnlCard.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)grid).BeginInit();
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
        grid.Size = new Size(1038, 358);
        grid.TabIndex = 1;
        grid.CurrentCellChanged += grid_CurrentCellChanged;
        //
        // pnlDetails
        //
        pnlDetails.Controls.Add(txtDetails);
        pnlDetails.Dock = DockStyle.Bottom;
        pnlDetails.Location = new Point(20, 418);
        pnlDetails.Name = "pnlDetails";
        pnlDetails.Padding = new Padding(0, 10, 0, 0);
        pnlDetails.Size = new Size(1038, 96);
        pnlDetails.TabIndex = 2;
        //
        // txtDetails
        //
        txtDetails.Dock = DockStyle.Fill;
        txtDetails.Location = new Point(0, 10);
        txtDetails.Multiline = true;
        txtDetails.Name = "txtDetails";
        txtDetails.ReadOnly = true;
        txtDetails.ScrollBars = ScrollBars.Vertical;
        txtDetails.Size = new Size(1038, 86);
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
        pnlToolbar.Controls.Add(btnDates);
        pnlToolbar.Controls.Add(cboUser);
        pnlToolbar.Controls.Add(cboAction);
        pnlToolbar.Controls.Add(cboScope);
        pnlToolbar.Controls.Add(txtSearch);
        pnlToolbar.Controls.Add(btnClear);
        pnlToolbar.Dock = DockStyle.Top;
        pnlToolbar.Location = new Point(20, 12);
        pnlToolbar.Name = "pnlToolbar";
        pnlToolbar.Size = new Size(1038, 48);
        pnlToolbar.TabIndex = 0;
        //
        // btnDates
        //
        btnDates.Location = new Point(3, 12);
        btnDates.Name = "btnDates";
        btnDates.Size = new Size(180, 23);
        btnDates.TabIndex = 0;
        btnDates.Text = "Any date";
        btnDates.TextAlign = ContentAlignment.MiddleLeft;
        //
        // cboUser
        //
        cboUser.DropDownStyle = ComboBoxStyle.DropDownList;
        cboUser.Location = new Point(201, 12);
        cboUser.Name = "cboUser";
        cboUser.Size = new Size(160, 23);
        cboUser.TabIndex = 1;
        cboUser.SelectedIndexChanged += FilterChanged;
        //
        // cboAction
        //
        cboAction.DropDownStyle = ComboBoxStyle.DropDownList;
        cboAction.Location = new Point(379, 12);
        cboAction.Name = "cboAction";
        cboAction.Size = new Size(160, 23);
        cboAction.TabIndex = 2;
        cboAction.SelectedIndexChanged += FilterChanged;
        //
        // cboScope
        //
        cboScope.DropDownStyle = ComboBoxStyle.DropDownList;
        cboScope.Location = new Point(557, 12);
        cboScope.Name = "cboScope";
        cboScope.Size = new Size(140, 23);
        cboScope.TabIndex = 3;
        cboScope.SelectedIndexChanged += FilterChanged;
        //
        // txtSearch
        //
        txtSearch.Location = new Point(715, 12);
        txtSearch.Name = "txtSearch";
        txtSearch.PlaceholderText = "Search record or details";
        txtSearch.Size = new Size(180, 23);
        txtSearch.TabIndex = 4;
        txtSearch.TextChanged += FilterChanged;
        //
        // btnClear
        //
        btnClear.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnClear.Location = new Point(918, 7);
        btnClear.Name = "btnClear";
        btnClear.Size = new Size(120, 34);
        btnClear.TabIndex = 5;
        btnClear.Text = "Clear filters";
        btnClear.Click += btnClear_Click;
        //
        // AuditLogsTab
        //
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        Controls.Add(pnlCard);
        Name = "AuditLogsTab";
        Size = new Size(1080, 560);
        pnlCard.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)grid).EndInit();
        pnlDetails.ResumeLayout(false);
        pnlDetails.PerformLayout();
        pnlFooter.ResumeLayout(false);
        pnlFooter.PerformLayout();
        pnlToolbar.ResumeLayout(false);
        pnlToolbar.PerformLayout();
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
    private Button btnDates;
    private ComboBox cboUser;
    private ComboBox cboAction;
    private ComboBox cboScope;
    private TextBox txtSearch;
    private Button btnClear;
}
