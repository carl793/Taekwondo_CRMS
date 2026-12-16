namespace NTA_CRMS.UI;

partial class AthletePicker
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
        grid = new DataGridView();
        pnlToolbar = new Panel();
        lblSearch = new Label();
        txtSearch = new TextBox();
        lblBelt = new Label();
        cboBelt = new ComboBox();
        lblGender = new Label();
        cboGender = new ComboBox();
        lblAge = new Label();
        cboAge = new ComboBox();
        lblDiscipline = new Label();
        cboDiscipline = new ComboBox();
        chkEveryone = new CheckBox();
        btnAll = new Button();
        btnClear = new Button();
        lblPicked = new Label();
        ((System.ComponentModel.ISupportInitialize)grid).BeginInit();
        pnlToolbar.SuspendLayout();
        SuspendLayout();
        // 
        // grid
        // 
        grid.Dock = DockStyle.Fill;
        grid.Location = new Point(0, 84);
        grid.Name = "grid";
        grid.Size = new Size(920, 280);
        grid.TabIndex = 0;
        // 
        // pnlToolbar
        // 
        pnlToolbar.Controls.Add(lblSearch);
        pnlToolbar.Controls.Add(txtSearch);
        pnlToolbar.Controls.Add(lblBelt);
        pnlToolbar.Controls.Add(cboBelt);
        pnlToolbar.Controls.Add(lblGender);
        pnlToolbar.Controls.Add(cboGender);
        pnlToolbar.Controls.Add(lblAge);
        pnlToolbar.Controls.Add(cboAge);
        pnlToolbar.Controls.Add(lblDiscipline);
        pnlToolbar.Controls.Add(cboDiscipline);
        pnlToolbar.Controls.Add(chkEveryone);
        pnlToolbar.Controls.Add(btnAll);
        pnlToolbar.Controls.Add(btnClear);
        pnlToolbar.Controls.Add(lblPicked);
        pnlToolbar.Dock = DockStyle.Top;
        pnlToolbar.Location = new Point(0, 0);
        pnlToolbar.Name = "pnlToolbar";
        pnlToolbar.Size = new Size(920, 84);
        pnlToolbar.TabIndex = 1;
        // 
        // lblSearch
        // 
        lblSearch.AutoSize = true;
        lblSearch.ForeColor = Color.FromArgb(98, 112, 120);
        lblSearch.Location = new Point(0, 2);
        lblSearch.Name = "lblSearch";
        lblSearch.TabIndex = 0;
        lblSearch.Text = "Search";
        // 
        // txtSearch
        // 
        txtSearch.PlaceholderText = "Athlete name";
        txtSearch.Location = new Point(0, 22);
        txtSearch.Name = "txtSearch";
        txtSearch.Size = new Size(190, 23);
        txtSearch.TabIndex = 1;
        txtSearch.TextChanged += Filter_Changed;
        // 
        // lblBelt
        // 
        lblBelt.AutoSize = true;
        lblBelt.ForeColor = Color.FromArgb(98, 112, 120);
        lblBelt.Location = new Point(200, 2);
        lblBelt.Name = "lblBelt";
        lblBelt.TabIndex = 2;
        lblBelt.Text = "Belt";
        // 
        // cboBelt
        // 
        cboBelt.DropDownStyle = ComboBoxStyle.DropDownList;
        cboBelt.Location = new Point(200, 22);
        cboBelt.Name = "cboBelt";
        cboBelt.Size = new Size(130, 23);
        cboBelt.TabIndex = 3;
        cboBelt.SelectedIndexChanged += Filter_Changed;
        // 
        // lblGender
        // 
        lblGender.AutoSize = true;
        lblGender.ForeColor = Color.FromArgb(98, 112, 120);
        lblGender.Location = new Point(340, 2);
        lblGender.Name = "lblGender";
        lblGender.TabIndex = 4;
        lblGender.Text = "Gender";
        // 
        // cboGender
        // 
        cboGender.DropDownStyle = ComboBoxStyle.DropDownList;
        cboGender.Location = new Point(340, 22);
        cboGender.Name = "cboGender";
        cboGender.Size = new Size(110, 23);
        cboGender.TabIndex = 5;
        cboGender.SelectedIndexChanged += Filter_Changed;
        // 
        // lblAge
        // 
        lblAge.AutoSize = true;
        lblAge.ForeColor = Color.FromArgb(98, 112, 120);
        lblAge.Location = new Point(460, 2);
        lblAge.Name = "lblAge";
        lblAge.TabIndex = 6;
        lblAge.Text = "Age category";
        // 
        // cboAge
        // 
        cboAge.DropDownStyle = ComboBoxStyle.DropDownList;
        cboAge.Location = new Point(460, 22);
        cboAge.Name = "cboAge";
        cboAge.Size = new Size(130, 23);
        cboAge.TabIndex = 7;
        cboAge.SelectedIndexChanged += Filter_Changed;
        // 
        // lblDiscipline
        // 
        lblDiscipline.AutoSize = true;
        lblDiscipline.ForeColor = Color.FromArgb(98, 112, 120);
        lblDiscipline.Location = new Point(600, 2);
        lblDiscipline.Name = "lblDiscipline";
        lblDiscipline.TabIndex = 8;
        lblDiscipline.Text = "Discipline";
        // 
        // cboDiscipline
        // 
        cboDiscipline.DropDownStyle = ComboBoxStyle.DropDownList;
        cboDiscipline.Location = new Point(600, 22);
        cboDiscipline.Name = "cboDiscipline";
        cboDiscipline.Size = new Size(120, 23);
        cboDiscipline.TabIndex = 9;
        cboDiscipline.SelectedIndexChanged += Filter_Changed;
        // 
        // chkEveryone
        // 
        chkEveryone.AutoSize = true;
        chkEveryone.Location = new Point(734, 24);
        chkEveryone.Name = "chkEveryone";
        chkEveryone.TabIndex = 10;
        chkEveryone.Text = "Show everyone";
        chkEveryone.CheckedChanged += chkEveryone_CheckedChanged;
        // 
        // btnAll
        // 
        btnAll.Location = new Point(0, 52);
        btnAll.Name = "btnAll";
        btnAll.Size = new Size(150, 26);
        btnAll.TabIndex = 11;
        btnAll.Text = "Select all matching";
        btnAll.Click += btnAll_Click;
        // 
        // btnClear
        // 
        btnClear.Location = new Point(156, 52);
        btnClear.Name = "btnClear";
        btnClear.Size = new Size(80, 26);
        btnClear.TabIndex = 12;
        btnClear.Text = "Clear";
        btnClear.Click += btnClear_Click;
        // 
        // lblPicked
        // 
        lblPicked.AutoSize = true;
        lblPicked.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        lblPicked.Location = new Point(248, 57);
        lblPicked.Name = "lblPicked";
        lblPicked.TabIndex = 13;
        lblPicked.Text = "";
        // 
        // AthletePicker
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        Size = new Size(920, 364);
        BackColor = Color.White;
        Controls.Add(grid);
        Controls.Add(pnlToolbar);
        Name = "AthletePicker";
        ((System.ComponentModel.ISupportInitialize)grid).EndInit();
        pnlToolbar.ResumeLayout(false);
        pnlToolbar.PerformLayout();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private DataGridView grid;
    private Panel pnlToolbar;
    private Label lblSearch;
    private TextBox txtSearch;
    private Label lblBelt;
    private ComboBox cboBelt;
    private Label lblGender;
    private ComboBox cboGender;
    private Label lblAge;
    private ComboBox cboAge;
    private Label lblDiscipline;
    private ComboBox cboDiscipline;
    private CheckBox chkEveryone;
    private Button btnAll;
    private Button btnClear;
    private Label lblPicked;
}
