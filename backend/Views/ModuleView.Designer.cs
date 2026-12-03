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
        flpTabs = new FlowLayoutPanel();
        pnlHelpHost = new Panel();
        pnlHelp = new Panel();
        lblHelp = new Label();
        lblHelpNote = new Label();
        lblHelpTitle = new Label();
        tabModule = new TabControl();
        pnlHeader.SuspendLayout();
        pnlHelpHost.SuspendLayout();
        pnlHelp.SuspendLayout();
        SuspendLayout();
        //
        // pnlHeader
        //
        pnlHeader.Controls.Add(flpTabs);
        pnlHeader.Dock = DockStyle.Top;
        pnlHeader.Location = new Point(0, 0);
        pnlHeader.Name = "pnlHeader";
        pnlHeader.Size = new Size(1100, 60);
        pnlHeader.TabIndex = 2;
        //
        // flpTabs
        //
        flpTabs.AutoSize = true;
        flpTabs.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        flpTabs.Location = new Point(4, 8);
        flpTabs.Name = "flpTabs";
        flpTabs.Padding = new Padding(5);
        flpTabs.Size = new Size(10, 10);
        flpTabs.TabIndex = 0;
        flpTabs.WrapContents = false;
        //
        // pnlHelpHost
        //
        pnlHelpHost.Controls.Add(pnlHelp);
        pnlHelpHost.Dock = DockStyle.Top;
        pnlHelpHost.Location = new Point(0, 60);
        pnlHelpHost.Name = "pnlHelpHost";
        pnlHelpHost.Padding = new Padding(4, 6, 6, 20);
        pnlHelpHost.Size = new Size(1100, 116);
        pnlHelpHost.TabIndex = 1;
        pnlHelpHost.Visible = false;
        //
        // pnlHelp
        //
        pnlHelp.BorderStyle = BorderStyle.FixedSingle;
        pnlHelp.Controls.Add(lblHelp);
        pnlHelp.Controls.Add(lblHelpNote);
        pnlHelp.Controls.Add(lblHelpTitle);
        pnlHelp.Dock = DockStyle.Fill;
        pnlHelp.Location = new Point(4, 6);
        pnlHelp.Name = "pnlHelp";
        pnlHelp.Padding = new Padding(20, 12, 20, 12);
        pnlHelp.Size = new Size(1090, 90);
        pnlHelp.TabIndex = 0;
        //
        // lblHelp
        //
        lblHelp.Dock = DockStyle.Fill;
        lblHelp.Location = new Point(20, 34);
        lblHelp.Name = "lblHelp";
        lblHelp.Size = new Size(1048, 42);
        lblHelp.TabIndex = 1;
        lblHelp.UseMnemonic = false;
        //
        // lblHelpNote
        //
        lblHelpNote.Dock = DockStyle.Bottom;
        lblHelpNote.ForeColor = Color.FromArgb(98, 112, 120);
        lblHelpNote.Location = new Point(20, 56);
        lblHelpNote.Name = "lblHelpNote";
        lblHelpNote.Padding = new Padding(0, 6, 0, 0);
        lblHelpNote.Size = new Size(1048, 20);
        lblHelpNote.TabIndex = 2;
        lblHelpNote.UseMnemonic = false;
        lblHelpNote.Visible = false;
        //
        // lblHelpTitle
        //
        lblHelpTitle.Dock = DockStyle.Top;
        lblHelpTitle.Font = new Font("Segoe UI", 7.5F, FontStyle.Bold);
        lblHelpTitle.Location = new Point(20, 12);
        lblHelpTitle.Name = "lblHelpTitle";
        lblHelpTitle.Size = new Size(1048, 22);
        lblHelpTitle.TabIndex = 0;
        lblHelpTitle.Text = "How this page works";
        lblHelpTitle.TextAlign = ContentAlignment.TopLeft;
        //
        // tabModule
        //
        tabModule.Dock = DockStyle.Fill;
        tabModule.Font = new Font("Segoe UI", 9.75F);
        tabModule.Location = new Point(0, 176);
        tabModule.Name = "tabModule";
        tabModule.Padding = new Point(14, 6);
        tabModule.SelectedIndex = 0;
        tabModule.Size = new Size(1100, 504);
        tabModule.TabIndex = 0;
        //
        // ModuleView
        //
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        Controls.Add(tabModule);
        Controls.Add(pnlHelpHost);
        Controls.Add(pnlHeader);
        Name = "ModuleView";
        Size = new Size(1100, 680);
        pnlHeader.ResumeLayout(false);
        pnlHeader.PerformLayout();
        pnlHelpHost.ResumeLayout(false);
        pnlHelp.ResumeLayout(false);
        ResumeLayout(false);
    }

    #endregion

    private Panel pnlHeader;
    private FlowLayoutPanel flpTabs;
    private Panel pnlHelpHost;
    private Panel pnlHelp;
    private Label lblHelp;
    private Label lblHelpNote;
    private Label lblHelpTitle;
    private TabControl tabModule;
}
