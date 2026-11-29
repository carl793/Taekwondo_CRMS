namespace NTA_CRMS.Dialogs;

partial class StockMovementForm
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
        lblItem = new Label();
        lblType = new Label();
        cboType = new ComboBox();
        lblQuantity = new Label();
        numQuantity = new NumericUpDown();
        lblHint = new Label();
        lblDate = new Label();
        dtpDate = new DateTimePicker();
        lblReason = new Label();
        txtReason = new TextBox();
        lblError = new Label();
        btnCancel = new Button();
        btnSave = new Button();
        ((System.ComponentModel.ISupportInitialize)numQuantity).BeginInit();
        SuspendLayout();
        // 
        // lblItem
        // 
        lblItem.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        lblItem.Location = new Point(16, 14);
        lblItem.Name = "lblItem";
        lblItem.Size = new Size(368, 20);
        lblItem.TabIndex = 0;
        lblItem.Text = "";
        // 
        // lblType
        // 
        lblType.AutoSize = true;
        lblType.Location = new Point(16, 44);
        lblType.Name = "lblType";
        lblType.TabIndex = 1;
        lblType.Text = "Movement *";
        // 
        // cboType
        // 
        cboType.DropDownStyle = ComboBoxStyle.DropDownList;
        cboType.Location = new Point(16, 64);
        cboType.Name = "cboType";
        cboType.Size = new Size(200, 23);
        cboType.TabIndex = 2;
        cboType.SelectedIndexChanged += cboType_SelectedIndexChanged;
        // 
        // lblQuantity
        // 
        lblQuantity.AutoSize = true;
        lblQuantity.Location = new Point(228, 44);
        lblQuantity.Name = "lblQuantity";
        lblQuantity.TabIndex = 3;
        lblQuantity.Text = "Quantity *";
        // 
        // numQuantity
        // 
        numQuantity.Minimum = new decimal(-100000);
        numQuantity.Maximum = new decimal(100000);
        numQuantity.Location = new Point(228, 64);
        numQuantity.Name = "numQuantity";
        numQuantity.Size = new Size(156, 23);
        numQuantity.TabIndex = 4;
        numQuantity.ValueChanged += numQuantity_ValueChanged;
        // 
        // lblHint
        // 
        lblHint.ForeColor = Color.FromArgb(98, 112, 120);
        lblHint.Location = new Point(16, 92);
        lblHint.Name = "lblHint";
        lblHint.Size = new Size(368, 34);
        lblHint.TabIndex = 5;
        lblHint.Text = "";
        // 
        // lblDate
        // 
        lblDate.AutoSize = true;
        lblDate.Location = new Point(16, 130);
        lblDate.Name = "lblDate";
        lblDate.TabIndex = 6;
        lblDate.Text = "Date *";
        // 
        // dtpDate
        // 
        dtpDate.Format = DateTimePickerFormat.Short;
        dtpDate.Location = new Point(16, 150);
        dtpDate.Name = "dtpDate";
        dtpDate.Size = new Size(200, 23);
        dtpDate.TabIndex = 7;
        // 
        // lblReason
        // 
        lblReason.AutoSize = true;
        lblReason.Location = new Point(16, 182);
        lblReason.Name = "lblReason";
        lblReason.TabIndex = 8;
        lblReason.Text = "Reason";
        // 
        // txtReason
        // 
        txtReason.Multiline = true;
        txtReason.ScrollBars = ScrollBars.Vertical;
        txtReason.MaxLength = 500;
        txtReason.Location = new Point(16, 202);
        txtReason.Name = "txtReason";
        txtReason.Size = new Size(368, 60);
        txtReason.TabIndex = 9;
        // 
        // lblError
        // 
        lblError.Location = new Point(16, 268);
        lblError.Name = "lblError";
        lblError.Size = new Size(368, 36);
        lblError.TabIndex = 10;
        lblError.Text = "";
        // 
        // btnCancel
        // 
        btnCancel.DialogResult = DialogResult.Cancel;
        btnCancel.Location = new Point(196, 308);
        btnCancel.Name = "btnCancel";
        btnCancel.Size = new Size(90, 32);
        btnCancel.TabIndex = 11;
        btnCancel.Text = "Cancel";
        // 
        // btnSave
        // 
        btnSave.Location = new Point(292, 308);
        btnSave.Name = "btnSave";
        btnSave.Size = new Size(92, 32);
        btnSave.TabIndex = 12;
        btnSave.Text = "Save";
        btnSave.Click += btnSave_Click;
        // 
        // StockMovementForm
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(400, 354);
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Stock movement";
        BackColor = Color.White;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        CancelButton = btnCancel;
        Controls.Add(lblItem);
        Controls.Add(lblType);
        Controls.Add(cboType);
        Controls.Add(lblQuantity);
        Controls.Add(numQuantity);
        Controls.Add(lblHint);
        Controls.Add(lblDate);
        Controls.Add(dtpDate);
        Controls.Add(lblReason);
        Controls.Add(txtReason);
        Controls.Add(lblError);
        Controls.Add(btnCancel);
        Controls.Add(btnSave);
        Name = "StockMovementForm";
        ((System.ComponentModel.ISupportInitialize)numQuantity).EndInit();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Label lblItem;
    private Label lblType;
    private ComboBox cboType;
    private Label lblQuantity;
    private NumericUpDown numQuantity;
    private Label lblHint;
    private Label lblDate;
    private DateTimePicker dtpDate;
    private Label lblReason;
    private TextBox txtReason;
    private Label lblError;
    private Button btnCancel;
    private Button btnSave;
}
