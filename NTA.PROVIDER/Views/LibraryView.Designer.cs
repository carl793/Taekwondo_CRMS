namespace NTA.PROVIDER.Views;

partial class LibraryView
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
        pnlLibrary = new Panel();
        flowTiles = new FlowLayoutPanel();
        pnlLibraryHeader = new Panel();
        lblLibraryTitle = new Label();
        lblLibraryHint = new Label();
        pnlTiers = new Panel();
        lblTiersCaption = new Label();
        lstTiers = new ListBox();
        grpTier = new GroupBox();
        lblPrice = new Label();
        numPrice = new NumericUpDown();
        lblBranches = new Label();
        numMaxBranches = new NumericUpDown();
        chkUnlimited = new CheckBox();
        lblDescription = new Label();
        txtDescription = new TextBox();
        btnSaveTier = new Button();
        lblTierNote = new Label();
        ((System.ComponentModel.ISupportInitialize)numPrice).BeginInit();
        ((System.ComponentModel.ISupportInitialize)numMaxBranches).BeginInit();
        pnlLibrary.SuspendLayout();
        flowTiles.SuspendLayout();
        pnlLibraryHeader.SuspendLayout();
        pnlTiers.SuspendLayout();
        grpTier.SuspendLayout();
        SuspendLayout();
        // 
        // pnlLibrary
        // 
        pnlLibrary.Controls.Add(flowTiles);
        pnlLibrary.Controls.Add(pnlLibraryHeader);
        pnlLibrary.Dock = DockStyle.Fill;
        pnlLibrary.Padding = new Padding(8, 0, 8, 8);
        pnlLibrary.Location = new Point(320, 0);
        pnlLibrary.Name = "pnlLibrary";
        pnlLibrary.Size = new Size(920, 660);
        pnlLibrary.TabIndex = 0;
        // 
        // flowTiles
        // 
        flowTiles.Dock = DockStyle.Fill;
        flowTiles.AutoScroll = true;
        flowTiles.BackColor = Color.FromArgb(244, 246, 246);
        flowTiles.Padding = new Padding(8);
        flowTiles.Location = new Point(8, 64);
        flowTiles.Name = "flowTiles";
        flowTiles.Size = new Size(904, 588);
        flowTiles.TabIndex = 0;
        // 
        // pnlLibraryHeader
        // 
        pnlLibraryHeader.Controls.Add(lblLibraryTitle);
        pnlLibraryHeader.Controls.Add(lblLibraryHint);
        pnlLibraryHeader.Dock = DockStyle.Top;
        pnlLibraryHeader.Location = new Point(8, 0);
        pnlLibraryHeader.Name = "pnlLibraryHeader";
        pnlLibraryHeader.Size = new Size(904, 64);
        pnlLibraryHeader.TabIndex = 1;
        // 
        // lblLibraryTitle
        // 
        lblLibraryTitle.AutoSize = true;
        lblLibraryTitle.Font = new Font("Segoe UI", 13F, FontStyle.Bold);
        lblLibraryTitle.Location = new Point(0, 8);
        lblLibraryTitle.Name = "lblLibraryTitle";
        lblLibraryTitle.TabIndex = 0;
        lblLibraryTitle.Text = "Select a tier";
        // 
        // lblLibraryHint
        // 
        lblLibraryHint.ForeColor = Color.FromArgb(98, 112, 120);
        lblLibraryHint.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        lblLibraryHint.Location = new Point(2, 38);
        lblLibraryHint.Name = "lblLibraryHint";
        lblLibraryHint.Size = new Size(896, 20);
        lblLibraryHint.TabIndex = 1;
        lblLibraryHint.Text = "Tick a tile to unlock that feature for every tenant on this tier. Main-only features are never available at additional branches.";
        // 
        // pnlTiers
        // 
        pnlTiers.Controls.Add(lblTiersCaption);
        pnlTiers.Controls.Add(lstTiers);
        pnlTiers.Controls.Add(grpTier);
        pnlTiers.Controls.Add(lblTierNote);
        pnlTiers.Dock = DockStyle.Left;
        pnlTiers.Padding = new Padding(12);
        pnlTiers.Location = new Point(0, 0);
        pnlTiers.Name = "pnlTiers";
        pnlTiers.Size = new Size(320, 660);
        pnlTiers.TabIndex = 1;
        // 
        // lblTiersCaption
        // 
        lblTiersCaption.AutoSize = true;
        lblTiersCaption.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        lblTiersCaption.Location = new Point(12, 10);
        lblTiersCaption.Name = "lblTiersCaption";
        lblTiersCaption.TabIndex = 0;
        lblTiersCaption.Text = "TIERS";
        // 
        // lstTiers
        // 
        lstTiers.ItemHeight = 15;
        lstTiers.Location = new Point(12, 32);
        lstTiers.Name = "lstTiers";
        lstTiers.Size = new Size(296, 109);
        lstTiers.TabIndex = 1;
        lstTiers.SelectedIndexChanged += lstTiers_SelectedIndexChanged;
        // 
        // grpTier
        // 
        grpTier.Controls.Add(lblPrice);
        grpTier.Controls.Add(numPrice);
        grpTier.Controls.Add(lblBranches);
        grpTier.Controls.Add(numMaxBranches);
        grpTier.Controls.Add(chkUnlimited);
        grpTier.Controls.Add(lblDescription);
        grpTier.Controls.Add(txtDescription);
        grpTier.Controls.Add(btnSaveTier);
        grpTier.Location = new Point(12, 154);
        grpTier.Name = "grpTier";
        grpTier.Size = new Size(296, 300);
        grpTier.TabIndex = 2;
        grpTier.Text = "Tier details";
        // 
        // lblPrice
        // 
        lblPrice.AutoSize = true;
        lblPrice.Location = new Point(12, 26);
        lblPrice.Name = "lblPrice";
        lblPrice.TabIndex = 0;
        lblPrice.Text = "Monthly price (PHP)";
        // 
        // numPrice
        // 
        numPrice.DecimalPlaces = 2;
        numPrice.Maximum = new decimal(new int[] { 1000000, 0, 0, 0 });
        numPrice.ThousandsSeparator = true;
        numPrice.Location = new Point(12, 46);
        numPrice.Name = "numPrice";
        numPrice.Size = new Size(140, 23);
        numPrice.TabIndex = 1;
        // 
        // lblBranches
        // 
        lblBranches.AutoSize = true;
        lblBranches.Location = new Point(12, 80);
        lblBranches.Name = "lblBranches";
        lblBranches.TabIndex = 2;
        lblBranches.Text = "Branch limit (Main included)";
        // 
        // numMaxBranches
        // 
        numMaxBranches.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
        numMaxBranches.Maximum = new decimal(new int[] { 100, 0, 0, 0 });
        numMaxBranches.Value = new decimal(new int[] { 1, 0, 0, 0 });
        numMaxBranches.Location = new Point(12, 100);
        numMaxBranches.Name = "numMaxBranches";
        numMaxBranches.Size = new Size(80, 23);
        numMaxBranches.TabIndex = 3;
        // 
        // chkUnlimited
        // 
        chkUnlimited.AutoSize = true;
        chkUnlimited.Location = new Point(104, 101);
        chkUnlimited.Name = "chkUnlimited";
        chkUnlimited.TabIndex = 4;
        chkUnlimited.Text = "Unlimited";
        chkUnlimited.CheckedChanged += chkUnlimited_CheckedChanged;
        // 
        // lblDescription
        // 
        lblDescription.AutoSize = true;
        lblDescription.Location = new Point(12, 134);
        lblDescription.Name = "lblDescription";
        lblDescription.TabIndex = 5;
        lblDescription.Text = "Description";
        // 
        // txtDescription
        // 
        txtDescription.Multiline = true;
        txtDescription.ScrollBars = ScrollBars.Vertical;
        txtDescription.Location = new Point(12, 154);
        txtDescription.Name = "txtDescription";
        txtDescription.Size = new Size(272, 90);
        txtDescription.TabIndex = 6;
        // 
        // btnSaveTier
        // 
        btnSaveTier.Location = new Point(174, 254);
        btnSaveTier.Name = "btnSaveTier";
        btnSaveTier.Size = new Size(110, 30);
        btnSaveTier.TabIndex = 7;
        btnSaveTier.Text = "Save tier";
        btnSaveTier.Click += btnSaveTier_Click;
        // 
        // lblTierNote
        // 
        lblTierNote.ForeColor = Color.FromArgb(98, 112, 120);
        lblTierNote.Location = new Point(12, 466);
        lblTierNote.Name = "lblTierNote";
        lblTierNote.Size = new Size(296, 80);
        lblTierNote.TabIndex = 3;
        lblTierNote.Text = "Changes are saved in the local Master. Clubs receive them after \"Sync Master to cloud\", at their next online sign-in.";
        // 
        // LibraryView
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        Size = new Size(1240, 660);
        Controls.Add(pnlLibrary);
        Controls.Add(pnlTiers);
        Name = "LibraryView";
        ((System.ComponentModel.ISupportInitialize)numPrice).EndInit();
        ((System.ComponentModel.ISupportInitialize)numMaxBranches).EndInit();
        pnlLibrary.ResumeLayout(false);
        pnlLibrary.PerformLayout();
        flowTiles.ResumeLayout(false);
        flowTiles.PerformLayout();
        pnlLibraryHeader.ResumeLayout(false);
        pnlLibraryHeader.PerformLayout();
        pnlTiers.ResumeLayout(false);
        pnlTiers.PerformLayout();
        grpTier.ResumeLayout(false);
        grpTier.PerformLayout();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Panel pnlLibrary;
    private FlowLayoutPanel flowTiles;
    private Panel pnlLibraryHeader;
    private Label lblLibraryTitle;
    private Label lblLibraryHint;
    private Panel pnlTiers;
    private Label lblTiersCaption;
    private ListBox lstTiers;
    private GroupBox grpTier;
    private Label lblPrice;
    private NumericUpDown numPrice;
    private Label lblBranches;
    private NumericUpDown numMaxBranches;
    private CheckBox chkUnlimited;
    private Label lblDescription;
    private TextBox txtDescription;
    private Button btnSaveTier;
    private Label lblTierNote;
}
