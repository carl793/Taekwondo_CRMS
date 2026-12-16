namespace NTA_CRMS.Dialogs;

partial class PeopleListForm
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
        lblIntro = new Label();
        lblSearch = new Label();
        txtSearch = new TextBox();
        lblShow = new Label();
        cboShow = new ComboBox();
        btnAll = new Button();
        btnClear = new Button();
        grid = new DataGridView();
        lblPicked = new Label();
        btnCancel = new Button();
        btnOk = new Button();
        ((System.ComponentModel.ISupportInitialize)grid).BeginInit();
        SuspendLayout();
        // 
        // lblIntro
        // 
        lblIntro.ForeColor = Color.FromArgb(98, 112, 120);
        lblIntro.Location = new Point(16, 14);
        lblIntro.Name = "lblIntro";
        lblIntro.Size = new Size(688, 36);
        lblIntro.TabIndex = 0;
        lblIntro.Text = "";
        // 
        // lblSearch
        // 
        lblSearch.AutoSize = true;
        lblSearch.Location = new Point(16, 56);
        lblSearch.Name = "lblSearch";
        lblSearch.TabIndex = 1;
        lblSearch.Text = "Search";
        // 
        // txtSearch
        // 
        txtSearch.PlaceholderText = "Name";
        txtSearch.Location = new Point(16, 76);
        txtSearch.Name = "txtSearch";
        txtSearch.Size = new Size(220, 23);
        txtSearch.TabIndex = 2;
        txtSearch.TextChanged += Filter_Changed;
        // 
        // lblShow
        // 
        lblShow.AutoSize = true;
        lblShow.Location = new Point(248, 56);
        lblShow.Name = "lblShow";
        lblShow.TabIndex = 3;
        lblShow.Text = "Membership";
        // 
        // cboShow
        // 
        cboShow.DropDownStyle = ComboBoxStyle.DropDownList;
        cboShow.Location = new Point(248, 76);
        cboShow.Name = "cboShow";
        cboShow.Size = new Size(170, 23);
        cboShow.TabIndex = 4;
        cboShow.SelectedIndexChanged += Filter_Changed;
        // 
        // btnAll
        // 
        btnAll.Location = new Point(430, 74);
        btnAll.Name = "btnAll";
        btnAll.Size = new Size(150, 27);
        btnAll.TabIndex = 5;
        btnAll.Text = "Select all matching";
        btnAll.Click += btnAll_Click;
        // 
        // btnClear
        // 
        btnClear.Location = new Point(586, 74);
        btnClear.Name = "btnClear";
        btnClear.Size = new Size(118, 27);
        btnClear.TabIndex = 6;
        btnClear.Text = "Clear selection";
        btnClear.Click += btnClear_Click;
        // 
        // grid
        // 
        grid.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        grid.Location = new Point(16, 110);
        grid.Name = "grid";
        grid.Size = new Size(688, 384);
        grid.TabIndex = 7;
        // 
        // lblPicked
        // 
        lblPicked.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        lblPicked.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        lblPicked.Location = new Point(16, 506);
        lblPicked.Name = "lblPicked";
        lblPicked.Size = new Size(480, 40);
        lblPicked.TabIndex = 8;
        lblPicked.Text = "";
        // 
        // btnCancel
        // 
        btnCancel.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
        btnCancel.DialogResult = DialogResult.Cancel;
        btnCancel.Location = new Point(508, 512);
        btnCancel.Name = "btnCancel";
        btnCancel.Size = new Size(96, 32);
        btnCancel.TabIndex = 9;
        btnCancel.Text = "Cancel";
        // 
        // btnOk
        // 
        btnOk.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
        btnOk.Location = new Point(610, 512);
        btnOk.Name = "btnOk";
        btnOk.Size = new Size(94, 32);
        btnOk.TabIndex = 10;
        btnOk.Text = "Use these";
        btnOk.Click += btnOk_Click;
        // 
        // PeopleListForm
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(720, 560);
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "People";
        BackColor = Color.White;
        FormBorderStyle = FormBorderStyle.Sizable;
        MinimumSize = new Size(720, 560);
        CancelButton = btnCancel;
        Controls.Add(lblIntro);
        Controls.Add(lblSearch);
        Controls.Add(txtSearch);
        Controls.Add(lblShow);
        Controls.Add(cboShow);
        Controls.Add(btnAll);
        Controls.Add(btnClear);
        Controls.Add(grid);
        Controls.Add(lblPicked);
        Controls.Add(btnCancel);
        Controls.Add(btnOk);
        Name = "PeopleListForm";
        ((System.ComponentModel.ISupportInitialize)grid).EndInit();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Label lblIntro;
    private Label lblSearch;
    private TextBox txtSearch;
    private Label lblShow;
    private ComboBox cboShow;
    private Button btnAll;
    private Button btnClear;
    private DataGridView grid;
    private Label lblPicked;
    private Button btnCancel;
    private Button btnOk;
}
