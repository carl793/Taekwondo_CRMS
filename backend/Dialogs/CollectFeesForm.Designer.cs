namespace NTA_CRMS.Dialogs;

partial class CollectFeesForm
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
        btnAll = new Button();
        btnNone = new Button();
        lblPicked = new Label();
        grid = new DataGridView();
        lblMethod = new Label();
        cboMethod = new ComboBox();
        lblDate = new Label();
        dtpDate = new DateTimePicker();
        lblDue = new Label();
        txtDue = new TextBox();
        lblTendered = new Label();
        numTendered = new NumericUpDown();
        lblChange = new Label();
        txtChange = new TextBox();
        lblError = new Label();
        btnCancel = new Button();
        btnSave = new Button();
        ((System.ComponentModel.ISupportInitialize)grid).BeginInit();
        ((System.ComponentModel.ISupportInitialize)numTendered).BeginInit();
        SuspendLayout();
        // 
        // lblIntro
        // 
        lblIntro.ForeColor = Color.FromArgb(98, 112, 120);
        lblIntro.Location = new Point(16, 12);
        lblIntro.Name = "lblIntro";
        lblIntro.Size = new Size(680, 20);
        lblIntro.TabIndex = 0;
        lblIntro.Text = "";
        // 
        // btnAll
        // 
        btnAll.Location = new Point(16, 36);
        btnAll.Name = "btnAll";
        btnAll.Size = new Size(110, 26);
        btnAll.TabIndex = 1;
        btnAll.Text = "Select all";
        btnAll.Click += btnAll_Click;
        // 
        // btnNone
        // 
        btnNone.Location = new Point(132, 36);
        btnNone.Name = "btnNone";
        btnNone.Size = new Size(80, 26);
        btnNone.TabIndex = 2;
        btnNone.Text = "Clear";
        btnNone.Click += btnNone_Click;
        // 
        // lblPicked
        // 
        lblPicked.AutoSize = true;
        lblPicked.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        lblPicked.Location = new Point(224, 41);
        lblPicked.Name = "lblPicked";
        lblPicked.TabIndex = 3;
        lblPicked.Text = "";
        // 
        // grid
        // 
        grid.Location = new Point(16, 68);
        grid.Name = "grid";
        grid.Size = new Size(680, 260);
        grid.TabIndex = 4;
        // 
        // lblMethod
        // 
        lblMethod.AutoSize = true;
        lblMethod.Location = new Point(16, 340);
        lblMethod.Name = "lblMethod";
        lblMethod.TabIndex = 5;
        lblMethod.Text = "Payment type *";
        // 
        // cboMethod
        // 
        cboMethod.DropDownStyle = ComboBoxStyle.DropDownList;
        cboMethod.Location = new Point(16, 360);
        cboMethod.Name = "cboMethod";
        cboMethod.Size = new Size(120, 23);
        cboMethod.TabIndex = 6;
        // 
        // lblDate
        // 
        lblDate.AutoSize = true;
        lblDate.Location = new Point(148, 340);
        lblDate.Name = "lblDate";
        lblDate.TabIndex = 7;
        lblDate.Text = "Received at *";
        // 
        // dtpDate
        // 
        dtpDate.Format = DateTimePickerFormat.Short;
        dtpDate.Location = new Point(148, 360);
        dtpDate.Name = "dtpDate";
        dtpDate.Size = new Size(120, 23);
        dtpDate.TabIndex = 8;
        // 
        // lblDue
        // 
        lblDue.AutoSize = true;
        lblDue.Location = new Point(280, 340);
        lblDue.Name = "lblDue";
        lblDue.TabIndex = 9;
        lblDue.Text = "Total due";
        // 
        // txtDue
        // 
        txtDue.ReadOnly = true;
        txtDue.Location = new Point(280, 360);
        txtDue.Name = "txtDue";
        txtDue.Size = new Size(120, 23);
        txtDue.TabIndex = 10;
        // 
        // lblTendered
        // 
        lblTendered.AutoSize = true;
        lblTendered.Location = new Point(412, 340);
        lblTendered.Name = "lblTendered";
        lblTendered.TabIndex = 11;
        lblTendered.Text = "Total tendered *";
        // 
        // numTendered
        // 
        numTendered.DecimalPlaces = 2;
        numTendered.Maximum = new decimal(10000000);
        numTendered.Increment = new decimal(100);
        numTendered.ThousandsSeparator = true;
        numTendered.Location = new Point(412, 360);
        numTendered.Name = "numTendered";
        numTendered.Size = new Size(132, 23);
        numTendered.TabIndex = 12;
        numTendered.ValueChanged += Amount_Changed;
        numTendered.KeyUp += Amount_KeyUp;
        // 
        // lblChange
        // 
        lblChange.AutoSize = true;
        lblChange.Location = new Point(556, 340);
        lblChange.Name = "lblChange";
        lblChange.TabIndex = 13;
        lblChange.Text = "Change";
        // 
        // txtChange
        // 
        txtChange.ReadOnly = true;
        txtChange.Location = new Point(556, 360);
        txtChange.Name = "txtChange";
        txtChange.Size = new Size(140, 23);
        txtChange.TabIndex = 14;
        // 
        // lblError
        // 
        lblError.Location = new Point(16, 392);
        lblError.Name = "lblError";
        lblError.Size = new Size(410, 60);
        lblError.TabIndex = 15;
        lblError.Text = "";
        // 
        // btnCancel
        // 
        btnCancel.DialogResult = DialogResult.Cancel;
        btnCancel.Location = new Point(438, 412);
        btnCancel.Name = "btnCancel";
        btnCancel.Size = new Size(90, 32);
        btnCancel.TabIndex = 16;
        btnCancel.Text = "Cancel";
        // 
        // btnSave
        // 
        btnSave.Location = new Point(536, 412);
        btnSave.Name = "btnSave";
        btnSave.Size = new Size(160, 32);
        btnSave.TabIndex = 17;
        btnSave.Text = "Record payments";
        btnSave.Click += btnSave_Click;
        // 
        // CollectFeesForm
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(712, 458);
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Collect fees";
        BackColor = Color.White;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        CancelButton = btnCancel;
        Controls.Add(lblIntro);
        Controls.Add(btnAll);
        Controls.Add(btnNone);
        Controls.Add(lblPicked);
        Controls.Add(grid);
        Controls.Add(lblMethod);
        Controls.Add(cboMethod);
        Controls.Add(lblDate);
        Controls.Add(dtpDate);
        Controls.Add(lblDue);
        Controls.Add(txtDue);
        Controls.Add(lblTendered);
        Controls.Add(numTendered);
        Controls.Add(lblChange);
        Controls.Add(txtChange);
        Controls.Add(lblError);
        Controls.Add(btnCancel);
        Controls.Add(btnSave);
        Name = "CollectFeesForm";
        ((System.ComponentModel.ISupportInitialize)grid).EndInit();
        ((System.ComponentModel.ISupportInitialize)numTendered).EndInit();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Label lblIntro;
    private Button btnAll;
    private Button btnNone;
    private Label lblPicked;
    private DataGridView grid;
    private Label lblMethod;
    private ComboBox cboMethod;
    private Label lblDate;
    private DateTimePicker dtpDate;
    private Label lblDue;
    private TextBox txtDue;
    private Label lblTendered;
    private NumericUpDown numTendered;
    private Label lblChange;
    private TextBox txtChange;
    private Label lblError;
    private Button btnCancel;
    private Button btnSave;
}
