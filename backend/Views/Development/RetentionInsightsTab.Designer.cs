namespace NTA_CRMS.Views.Development;

partial class RetentionInsightsTab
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
        pnlActions = new Panel();
        lblSummary = new Label();
        btnSecond = new Button();
        btnNew = new Button();
        btnThird = new Button();
        pnlToolbar = new Panel();
        flpView = new FlowLayoutPanel();
        btnMain = new Button();
        ((System.ComponentModel.ISupportInitialize)grid).BeginInit();
        pnlCard.SuspendLayout();
        pnlDetails.SuspendLayout();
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
        pnlCard.Controls.Add(pnlDetails);
        pnlCard.Controls.Add(pnlFooter);
        pnlCard.Controls.Add(pnlActions);
        pnlCard.Controls.Add(pnlToolbar);
        pnlCard.Dock = DockStyle.Fill;
        pnlCard.Location = new Point(0, 0);
        pnlCard.Name = "pnlCard";
        pnlCard.Padding = new Padding(20, 12, 20, 6);
        pnlCard.Size = new Size(1080, 560);
        pnlCard.TabIndex = 0;
        //
        // grid
        //
        grid.Dock = DockStyle.Fill;
        grid.Location = new Point(20, 116);
        grid.Name = "grid";
        grid.Size = new Size(1038, 222);
        grid.TabIndex = 2;
        grid.CurrentCellChanged += grid_CurrentCellChanged;
        grid.CellDoubleClick += grid_CellDoubleClick;
        //
        // pnlDetails
        //
        pnlDetails.Controls.Add(txtDetails);
        pnlDetails.Dock = DockStyle.Bottom;
        pnlDetails.Location = new Point(20, 338);
        pnlDetails.Name = "pnlDetails";
        pnlDetails.Padding = new Padding(0, 10, 0, 0);
        pnlDetails.Size = new Size(1038, 184);
        pnlDetails.TabIndex = 3;
        //
        // txtDetails
        //
        txtDetails.Dock = DockStyle.Fill;
        txtDetails.Location = new Point(0, 10);
        txtDetails.Multiline = true;
        txtDetails.Name = "txtDetails";
        txtDetails.ReadOnly = true;
        txtDetails.ScrollBars = ScrollBars.Vertical;
        txtDetails.Size = new Size(1038, 174);
        txtDetails.TabIndex = 0;
        //
        // pnlFooter
        //
        pnlFooter.Controls.Add(lblCount);
        pnlFooter.Dock = DockStyle.Bottom;
        pnlFooter.Location = new Point(20, 522);
        pnlFooter.Name = "pnlFooter";
        pnlFooter.Size = new Size(1038, 30);
        pnlFooter.TabIndex = 4;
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
        // pnlActions
        //
        pnlActions.Controls.Add(lblSummary);
        pnlActions.Controls.Add(btnSecond);
        pnlActions.Controls.Add(btnThird);
        pnlActions.Controls.Add(btnNew);
        pnlActions.Dock = DockStyle.Top;
        pnlActions.Location = new Point(20, 60);
        pnlActions.Name = "pnlActions";
        pnlActions.Size = new Size(1038, 56);
        pnlActions.TabIndex = 1;
        //
        // lblSummary
        //
        lblSummary.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        lblSummary.ForeColor = Color.FromArgb(98, 112, 120);
        lblSummary.Location = new Point(2, 6);
        lblSummary.Name = "lblSummary";
        lblSummary.Size = new Size(626, 46);
        lblSummary.TabIndex = 0;
        //
        // btnSecond
        //
        btnSecond.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnSecond.Location = new Point(778, 11);
        btnSecond.Name = "btnSecond";
        btnSecond.Size = new Size(126, 34);
        btnSecond.TabIndex = 1;
        btnSecond.Text = "Second";
        btnSecond.Click += btnSecond_Click;
        //
        // btnThird
        //
        btnThird.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnThird.Location = new Point(912, 11);
        btnThird.Name = "btnThird";
        btnThird.Size = new Size(126, 34);
        btnThird.TabIndex = 2;
        btnThird.Text = "Third";
        btnThird.Click += btnThird_Click;
        //
        // btnNew
        //
        btnNew.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnNew.Location = new Point(644, 11);
        btnNew.Name = "btnNew";
        btnNew.Size = new Size(126, 34);
        btnNew.TabIndex = 3;
        btnNew.Text = "New campaign";
        btnNew.Click += btnNew_Click;
        //
        // pnlToolbar
        //
        pnlToolbar.Controls.Add(flpView);
        pnlToolbar.Controls.Add(btnMain);
        pnlToolbar.Dock = DockStyle.Top;
        pnlToolbar.Location = new Point(20, 12);
        pnlToolbar.Name = "pnlToolbar";
        pnlToolbar.Size = new Size(1038, 48);
        pnlToolbar.TabIndex = 0;
        //
        // flpView
        //
        flpView.AutoSize = true;
        flpView.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        flpView.Location = new Point(0, 4);
        flpView.Name = "flpView";
        flpView.Padding = new Padding(5);
        flpView.Size = new Size(10, 10);
        flpView.TabIndex = 0;
        flpView.WrapContents = false;
        //
        // btnMain
        //
        btnMain.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnMain.Location = new Point(878, 7);
        btnMain.Name = "btnMain";
        btnMain.Size = new Size(160, 34);
        btnMain.TabIndex = 1;
        btnMain.Text = "Main";
        btnMain.Click += btnMain_Click;
        //
        // RetentionInsightsTab
        //
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        Controls.Add(pnlCard);
        Name = "RetentionInsightsTab";
        Size = new Size(1080, 560);
        ((System.ComponentModel.ISupportInitialize)grid).EndInit();
        pnlCard.ResumeLayout(false);
        pnlDetails.ResumeLayout(false);
        pnlDetails.PerformLayout();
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
    private Panel pnlDetails;
    private TextBox txtDetails;
    private Panel pnlFooter;
    private Label lblCount;
    private Panel pnlActions;
    private Label lblSummary;
    private Button btnSecond;
    private Button btnNew;
    private Button btnThird;
    private Panel pnlToolbar;
    private FlowLayoutPanel flpView;
    private Button btnMain;
}
