namespace NTA_CRMS.Views;

partial class ModuleView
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
        pnlHeader = new Panel();
        lblSubtitle = new Label();
        lblTitle = new Label();
        lblEyebrow = new Label();
        tabModule = new TabControl();
        pnlHeader.SuspendLayout();
        SuspendLayout();
        //
        // pnlHeader
        //
        pnlHeader.Controls.Add(lblSubtitle);
        pnlHeader.Controls.Add(lblTitle);
        pnlHeader.Controls.Add(lblEyebrow);
        pnlHeader.Dock = DockStyle.Top;
        pnlHeader.Location = new Point(0, 0);
        pnlHeader.Name = "pnlHeader";
        pnlHeader.Size = new Size(1100, 86);
        pnlHeader.TabIndex = 1;
        //
        // lblEyebrow
        //
        lblEyebrow.AutoSize = true;
        lblEyebrow.Font = new Font("Segoe UI", 7.5F, FontStyle.Bold);
        lblEyebrow.Location = new Point(2, 4);
        lblEyebrow.Name = "lblEyebrow";
        lblEyebrow.Size = new Size(105, 12);
        lblEyebrow.TabIndex = 0;
        lblEyebrow.Text = "NTA ATHLETE CRMS";
        //
        // lblTitle
        //
        lblTitle.AutoSize = true;
        lblTitle.Font = new Font("Segoe UI", 18F, FontStyle.Bold);
        lblTitle.Location = new Point(0, 18);
        lblTitle.Name = "lblTitle";
        lblTitle.Size = new Size(116, 32);
        lblTitle.TabIndex = 1;
        lblTitle.Text = "Module";
        //
        // lblSubtitle
        //
        lblSubtitle.AutoSize = true;
        lblSubtitle.Location = new Point(2, 56);
        lblSubtitle.Name = "lblSubtitle";
        lblSubtitle.Size = new Size(52, 15);
        lblSubtitle.TabIndex = 2;
        lblSubtitle.Text = "Subtitle";
        //
        // tabModule
        //
        tabModule.Dock = DockStyle.Fill;
        tabModule.Font = new Font("Segoe UI", 9.75F);
        tabModule.Location = new Point(0, 86);
        tabModule.Name = "tabModule";
        tabModule.Padding = new Point(14, 6);
        tabModule.SelectedIndex = 0;
        tabModule.Size = new Size(1100, 594);
        tabModule.TabIndex = 0;
        //
        // ModuleView
        //
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        Controls.Add(tabModule);
        Controls.Add(pnlHeader);
        Name = "ModuleView";
        Size = new Size(1100, 680);
        pnlHeader.ResumeLayout(false);
        pnlHeader.PerformLayout();
        ResumeLayout(false);
    }

    #endregion

    private Panel pnlHeader;
    private Label lblEyebrow;
    private Label lblTitle;
    private Label lblSubtitle;
    private TabControl tabModule;
}
