namespace NTA_CRMS.Dialogs;

partial class RecordResultsForm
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
        btnAllPassed = new Button();
        lblTotals = new Label();
        grid = new DataGridView();
        lblError = new Label();
        btnCancel = new Button();
        btnSave = new Button();
        ((System.ComponentModel.ISupportInitialize)grid).BeginInit();
        SuspendLayout();
        // 
        // lblIntro
        // 
        lblIntro.ForeColor = Color.FromArgb(98, 112, 120);
        lblIntro.Location = new Point(16, 12);
        lblIntro.Name = "lblIntro";
        lblIntro.Size = new Size(872, 36);
        lblIntro.TabIndex = 0;
        lblIntro.Text = "";
        // 
        // btnAllPassed
        // 
        btnAllPassed.Location = new Point(16, 52);
        btnAllPassed.Name = "btnAllPassed";
        btnAllPassed.Size = new Size(130, 28);
        btnAllPassed.TabIndex = 1;
        btnAllPassed.Text = "Mark all passed";
        btnAllPassed.Click += btnAllPassed_Click;
        // 
        // lblTotals
        // 
        lblTotals.AutoSize = true;
        lblTotals.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        lblTotals.Location = new Point(160, 58);
        lblTotals.Name = "lblTotals";
        lblTotals.TabIndex = 2;
        lblTotals.Text = "";
        // 
        // grid
        // 
        grid.Location = new Point(16, 88);
        grid.Name = "grid";
        grid.Size = new Size(872, 360);
        grid.TabIndex = 3;
        grid.CurrentCellDirtyStateChanged += grid_CurrentCellDirtyStateChanged;
        grid.CellValueChanged += grid_CellValueChanged;
        grid.CellFormatting += grid_CellFormatting;
        // 
        // lblError
        // 
        lblError.Location = new Point(16, 454);
        lblError.Name = "lblError";
        lblError.Size = new Size(640, 66);
        lblError.TabIndex = 4;
        lblError.Text = "";
        // 
        // btnCancel
        // 
        btnCancel.DialogResult = DialogResult.Cancel;
        btnCancel.Location = new Point(668, 482);
        btnCancel.Name = "btnCancel";
        btnCancel.Size = new Size(90, 32);
        btnCancel.TabIndex = 5;
        btnCancel.Text = "Cancel";
        // 
        // btnSave
        // 
        btnSave.Location = new Point(764, 482);
        btnSave.Name = "btnSave";
        btnSave.Size = new Size(124, 32);
        btnSave.TabIndex = 6;
        btnSave.Text = "Save results";
        btnSave.Click += btnSave_Click;
        // 
        // RecordResultsForm
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(904, 528);
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Record results";
        BackColor = Color.White;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        CancelButton = btnCancel;
        Controls.Add(lblIntro);
        Controls.Add(btnAllPassed);
        Controls.Add(lblTotals);
        Controls.Add(grid);
        Controls.Add(lblError);
        Controls.Add(btnCancel);
        Controls.Add(btnSave);
        Name = "RecordResultsForm";
        ((System.ComponentModel.ISupportInitialize)grid).EndInit();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Label lblIntro;
    private Button btnAllPassed;
    private Label lblTotals;
    private DataGridView grid;
    private Label lblError;
    private Button btnCancel;
    private Button btnSave;
}
