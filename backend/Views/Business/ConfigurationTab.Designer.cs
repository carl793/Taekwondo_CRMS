namespace NTA_CRMS.Views.Business;

partial class ConfigurationTab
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
        pnlActions = new Panel();
        lblReach = new Label();
        btnToggle = new Button();
        btnEdit = new Button();
        pnlToolbar = new Panel();
        lblTitle = new Label();
        btnAdd = new Button();
        ((System.ComponentModel.ISupportInitialize)grid).BeginInit();
        pnlCard.SuspendLayout();
        pnlActions.SuspendLayout();
        pnlToolbar.SuspendLayout();
        SuspendLayout();
        // 
        // pnlCard
        // 
        pnlCard.Controls.Add(grid);
        pnlCard.Controls.Add(pnlActions);
        pnlCard.Controls.Add(pnlToolbar);
        pnlCard.Dock = DockStyle.Fill;
        pnlCard.BackColor = Color.White;
        pnlCard.BorderStyle = BorderStyle.FixedSingle;
        pnlCard.Padding = new Padding(16, 12, 16, 8);
        pnlCard.Location = new Point(0, 8);
        pnlCard.Name = "pnlCard";
        pnlCard.Size = new Size(1080, 552);
        pnlCard.TabIndex = 0;
        // 
        // grid
        // 
        grid.Dock = DockStyle.Fill;
        grid.Location = new Point(16, 80);
        grid.Name = "grid";
        grid.Size = new Size(1046, 418);
        grid.TabIndex = 0;
        grid.CellDoubleClick += grid_CellDoubleClick;
        grid.CurrentCellChanged += grid_CurrentCellChanged;
        // 
        // pnlActions
        // 
        pnlActions.Controls.Add(lblReach);
        pnlActions.Controls.Add(btnToggle);
        pnlActions.Controls.Add(btnEdit);
        pnlActions.Dock = DockStyle.Bottom;
        pnlActions.Location = new Point(16, 498);
        pnlActions.Name = "pnlActions";
        pnlActions.Size = new Size(1046, 44);
        pnlActions.TabIndex = 1;
        // 
        // lblReach
        // 
        lblReach.ForeColor = Color.FromArgb(98, 112, 120);
        lblReach.Location = new Point(2, 4);
        lblReach.Name = "lblReach";
        lblReach.AutoEllipsis = true;
        lblReach.Size = new Size(770, 36);
        lblReach.TextAlign = ContentAlignment.MiddleLeft;
        lblReach.TabIndex = 0;
        lblReach.Text = "";
        // 
        // btnToggle
        // 
        btnToggle.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnToggle.Location = new Point(790, 5);
        btnToggle.Name = "btnToggle";
        btnToggle.Size = new Size(120, 34);
        btnToggle.TabIndex = 1;
        btnToggle.Text = "Turn off";
        btnToggle.Click += btnToggle_Click;
        // 
        // btnEdit
        // 
        btnEdit.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnEdit.Location = new Point(918, 5);
        btnEdit.Name = "btnEdit";
        btnEdit.Size = new Size(128, 34);
        btnEdit.TabIndex = 2;
        btnEdit.Text = "Edit";
        btnEdit.Click += btnEdit_Click;
        // 
        // pnlToolbar
        // 
        pnlToolbar.Controls.Add(lblTitle);
        pnlToolbar.Controls.Add(btnAdd);
        pnlToolbar.Dock = DockStyle.Top;
        pnlToolbar.Location = new Point(16, 12);
        pnlToolbar.Name = "pnlToolbar";
        pnlToolbar.Size = new Size(1046, 50);
        pnlToolbar.TabIndex = 2;
        // 
        // lblTitle
        // 
        lblTitle.AutoSize = true;
        lblTitle.Font = new Font("Segoe UI", 13F, FontStyle.Bold);
        lblTitle.Location = new Point(0, 9);
        lblTitle.Name = "lblTitle";
        lblTitle.TabIndex = 0;
        lblTitle.Text = "Automatic emails";
        // 
        // btnAdd
        // 
        btnAdd.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnAdd.Location = new Point(906, 4);
        btnAdd.Name = "btnAdd";
        btnAdd.Size = new Size(140, 34);
        btnAdd.TabIndex = 2;
        btnAdd.Text = "Add email";
        btnAdd.Click += btnAdd_Click;
        // 
        // ConfigurationTab
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        Size = new Size(1080, 560);
        Controls.Add(pnlCard);
        Name = "ConfigurationTab";
        ((System.ComponentModel.ISupportInitialize)grid).EndInit();
        pnlCard.ResumeLayout(false);
        pnlCard.PerformLayout();
        pnlActions.ResumeLayout(false);
        pnlActions.PerformLayout();
        pnlToolbar.ResumeLayout(false);
        pnlToolbar.PerformLayout();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Panel pnlCard;
    private DataGridView grid;
    private Panel pnlActions;
    private Label lblReach;
    private Button btnToggle;
    private Button btnEdit;
    private Panel pnlToolbar;
    private Label lblTitle;
    private Button btnAdd;
}
