namespace NTA_CRMS.Views.Reports;

partial class ReportsTab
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
        pnlScroll = new Panel();
        pnlTop = new Panel();
        flpLeft = new FlowLayoutPanel();
        flpPeriod = new FlowLayoutPanel();
        btnDates = new Button();
        cboBranches = new ComboBox();
        btnPdf = new Button();
        btnExcel = new Button();
        pnlTop.SuspendLayout();
        flpLeft.SuspendLayout();
        SuspendLayout();
        //
        // pnlScroll
        //
        pnlScroll.AutoScroll = true;
        pnlScroll.Dock = DockStyle.Fill;
        pnlScroll.Location = new Point(0, 60);
        pnlScroll.Name = "pnlScroll";
        pnlScroll.Size = new Size(1080, 500);
        pnlScroll.TabIndex = 1;
        //
        // pnlTop
        //
        pnlTop.Controls.Add(flpLeft);
        pnlTop.Controls.Add(btnPdf);
        pnlTop.Controls.Add(btnExcel);
        pnlTop.Dock = DockStyle.Top;
        pnlTop.Location = new Point(0, 8);
        pnlTop.Name = "pnlTop";
        pnlTop.Size = new Size(1080, 52);
        pnlTop.TabIndex = 0;
        //
        // flpLeft
        //
        flpLeft.AutoSize = true;
        flpLeft.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        flpLeft.Controls.Add(flpPeriod);
        flpLeft.Controls.Add(btnDates);
        flpLeft.Controls.Add(cboBranches);
        flpLeft.Location = new Point(2, 2);
        flpLeft.Name = "flpLeft";
        flpLeft.Size = new Size(240, 44);
        flpLeft.TabIndex = 0;
        flpLeft.WrapContents = false;
        //
        // flpPeriod
        //
        flpPeriod.AutoSize = true;
        flpPeriod.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        flpPeriod.Location = new Point(0, 2);
        flpPeriod.Margin = new Padding(0, 2, 14, 0);
        flpPeriod.Name = "flpPeriod";
        flpPeriod.Padding = new Padding(5);
        flpPeriod.Size = new Size(10, 40);
        flpPeriod.TabIndex = 0;
        flpPeriod.WrapContents = false;
        //
        // btnDates
        //
        btnDates.Location = new Point(27, 11);
        btnDates.Margin = new Padding(3, 11, 3, 0);
        btnDates.Name = "btnDates";
        btnDates.Size = new Size(210, 23);
        btnDates.TabIndex = 1;
        btnDates.Text = "Jun 1 – Nov 30, 2026";
        btnDates.TextAlign = ContentAlignment.MiddleLeft;
        //
        // cboBranches
        //
        cboBranches.DropDownStyle = ComboBoxStyle.DropDownList;
        cboBranches.Location = new Point(243, 11);
        cboBranches.Margin = new Padding(14, 11, 3, 0);
        cboBranches.Name = "cboBranches";
        cboBranches.Size = new Size(200, 23);
        cboBranches.TabIndex = 2;
        cboBranches.Visible = false;
        //
        // btnPdf
        //
        btnPdf.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnPdf.Location = new Point(804, 7);
        btnPdf.Name = "btnPdf";
        btnPdf.Size = new Size(130, 34);
        btnPdf.TabIndex = 1;
        btnPdf.Text = "Export PDF";
        btnPdf.Click += btnPdf_Click;
        //
        // btnExcel
        //
        btnExcel.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnExcel.Location = new Point(942, 7);
        btnExcel.Name = "btnExcel";
        btnExcel.Size = new Size(134, 34);
        btnExcel.TabIndex = 2;
        btnExcel.Text = "Export Excel";
        btnExcel.Click += btnExcel_Click;
        //
        // ReportsTab
        //
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        Controls.Add(pnlScroll);
        Controls.Add(pnlTop);
        Name = "ReportsTab";
        Size = new Size(1080, 560);
        pnlTop.ResumeLayout(false);
        pnlTop.PerformLayout();
        flpLeft.ResumeLayout(false);
        flpLeft.PerformLayout();
        ResumeLayout(false);
    }

    #endregion

    private Panel pnlScroll;
    private Panel pnlTop;
    private FlowLayoutPanel flpLeft;
    private FlowLayoutPanel flpPeriod;
    private ComboBox cboBranches;
    private Button btnDates;
    private Button btnPdf;
    private Button btnExcel;
}
