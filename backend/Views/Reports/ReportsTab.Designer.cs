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
        lblTitle = new Label();
        lblSubtitle = new Label();
        lblPeriod = new Label();
        cboPeriod = new ComboBox();
        lblFrom = new Label();
        dtpFrom = new DateTimePicker();
        lblTo = new Label();
        dtpTo = new DateTimePicker();
        btnPdf = new Button();
        btnExcel = new Button();
        pnlScroll.SuspendLayout();
        pnlTop.SuspendLayout();
        SuspendLayout();
        // 
        // pnlScroll
        // 
        pnlScroll.Dock = DockStyle.Fill;
        pnlScroll.AutoScroll = true;
        pnlScroll.BackColor = Color.FromArgb(244, 246, 246);
        pnlScroll.Location = new Point(0, 108);
        pnlScroll.Name = "pnlScroll";
        pnlScroll.Size = new Size(1080, 452);
        pnlScroll.TabIndex = 0;
        // 
        // pnlTop
        // 
        pnlTop.Controls.Add(lblTitle);
        pnlTop.Controls.Add(lblSubtitle);
        pnlTop.Controls.Add(lblPeriod);
        pnlTop.Controls.Add(cboPeriod);
        pnlTop.Controls.Add(lblFrom);
        pnlTop.Controls.Add(dtpFrom);
        pnlTop.Controls.Add(lblTo);
        pnlTop.Controls.Add(dtpTo);
        pnlTop.Controls.Add(btnPdf);
        pnlTop.Controls.Add(btnExcel);
        pnlTop.Dock = DockStyle.Top;
        pnlTop.BackColor = Color.White;
        pnlTop.BorderStyle = BorderStyle.FixedSingle;
        pnlTop.Padding = new Padding(16, 12, 16, 8);
        pnlTop.Location = new Point(0, 8);
        pnlTop.Name = "pnlTop";
        pnlTop.Size = new Size(1080, 100);
        pnlTop.TabIndex = 1;
        // 
        // lblTitle
        // 
        lblTitle.AutoSize = true;
        lblTitle.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
        lblTitle.Location = new Point(16, 10);
        lblTitle.Name = "lblTitle";
        lblTitle.TabIndex = 0;
        lblTitle.Text = "Reports";
        // 
        // lblSubtitle
        // 
        lblSubtitle.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        lblSubtitle.ForeColor = Color.FromArgb(98, 112, 120);
        lblSubtitle.Location = new Point(110, 14);
        lblSubtitle.Name = "lblSubtitle";
        lblSubtitle.Size = new Size(950, 20);
        lblSubtitle.TabIndex = 1;
        lblSubtitle.Text = "";
        // 
        // lblPeriod
        // 
        lblPeriod.AutoSize = true;
        lblPeriod.ForeColor = Color.FromArgb(98, 112, 120);
        lblPeriod.Location = new Point(16, 42);
        lblPeriod.Name = "lblPeriod";
        lblPeriod.TabIndex = 2;
        lblPeriod.Text = "Period";
        // 
        // cboPeriod
        // 
        cboPeriod.DropDownStyle = ComboBoxStyle.DropDownList;
        cboPeriod.Location = new Point(16, 62);
        cboPeriod.Name = "cboPeriod";
        cboPeriod.Size = new Size(150, 23);
        cboPeriod.TabIndex = 3;
        cboPeriod.SelectedIndexChanged += cboPeriod_SelectedIndexChanged;
        // 
        // lblFrom
        // 
        lblFrom.AutoSize = true;
        lblFrom.ForeColor = Color.FromArgb(98, 112, 120);
        lblFrom.Location = new Point(178, 42);
        lblFrom.Name = "lblFrom";
        lblFrom.TabIndex = 4;
        lblFrom.Text = "From";
        // 
        // dtpFrom
        // 
        dtpFrom.Format = DateTimePickerFormat.Short;
        dtpFrom.Location = new Point(178, 62);
        dtpFrom.Name = "dtpFrom";
        dtpFrom.Size = new Size(120, 23);
        dtpFrom.TabIndex = 5;
        dtpFrom.ValueChanged += Date_ValueChanged;
        // 
        // lblTo
        // 
        lblTo.AutoSize = true;
        lblTo.ForeColor = Color.FromArgb(98, 112, 120);
        lblTo.Location = new Point(310, 42);
        lblTo.Name = "lblTo";
        lblTo.TabIndex = 6;
        lblTo.Text = "To";
        // 
        // dtpTo
        // 
        dtpTo.Format = DateTimePickerFormat.Short;
        dtpTo.Location = new Point(310, 62);
        dtpTo.Name = "dtpTo";
        dtpTo.Size = new Size(120, 23);
        dtpTo.TabIndex = 7;
        dtpTo.ValueChanged += Date_ValueChanged;
        // 
        // btnPdf
        // 
        btnPdf.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnPdf.Location = new Point(804, 58);
        btnPdf.Name = "btnPdf";
        btnPdf.Size = new Size(126, 30);
        btnPdf.TabIndex = 8;
        btnPdf.Text = "Export PDF...";
        btnPdf.Click += btnPdf_Click;
        // 
        // btnExcel
        // 
        btnExcel.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnExcel.Location = new Point(936, 58);
        btnExcel.Name = "btnExcel";
        btnExcel.Size = new Size(126, 30);
        btnExcel.TabIndex = 9;
        btnExcel.Text = "Export Excel...";
        btnExcel.Click += btnExcel_Click;
        // 
        // ReportsTab
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        Size = new Size(1080, 560);
        Controls.Add(pnlScroll);
        Controls.Add(pnlTop);
        Name = "ReportsTab";
        pnlScroll.ResumeLayout(false);
        pnlScroll.PerformLayout();
        pnlTop.ResumeLayout(false);
        pnlTop.PerformLayout();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Panel pnlScroll;
    private Panel pnlTop;
    private Label lblTitle;
    private Label lblSubtitle;
    private Label lblPeriod;
    private ComboBox cboPeriod;
    private Label lblFrom;
    private DateTimePicker dtpFrom;
    private Label lblTo;
    private DateTimePicker dtpTo;
    private Button btnPdf;
    private Button btnExcel;
}
