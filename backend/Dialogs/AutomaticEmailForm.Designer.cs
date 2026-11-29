namespace NTA_CRMS.Dialogs;

partial class AutomaticEmailForm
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
        lblName = new Label();
        txtName = new TextBox();
        lblTrigger = new Label();
        cboTrigger = new ComboBox();
        lblDays = new Label();
        numDays = new NumericUpDown();
        lblTriggerText = new Label();
        chkActive = new CheckBox();
        lblSubject = new Label();
        txtSubject = new TextBox();
        lblBody = new Label();
        txtBody = new TextBox();
        lblPreview = new Label();
        txtPreview = new TextBox();
        lblPlaceholders = new Label();
        lblError = new Label();
        btnReset = new Button();
        btnSave = new Button();
        btnCancel = new Button();
        ((System.ComponentModel.ISupportInitialize)numDays).BeginInit();
        SuspendLayout();
        // 
        // lblName
        // 
        lblName.AutoSize = true;
        lblName.Location = new Point(20, 14);
        lblName.Name = "lblName";
        lblName.TabIndex = 0;
        lblName.Text = "Email name *";
        // 
        // txtName
        // 
        txtName.MaxLength = 100;
        txtName.Location = new Point(20, 34);
        txtName.Name = "txtName";
        txtName.Size = new Size(430, 23);
        txtName.TabIndex = 1;
        // 
        // lblTrigger
        // 
        lblTrigger.AutoSize = true;
        lblTrigger.Location = new Point(20, 66);
        lblTrigger.Name = "lblTrigger";
        lblTrigger.TabIndex = 2;
        lblTrigger.Text = "Drafted when *";
        // 
        // cboTrigger
        // 
        cboTrigger.DropDownStyle = ComboBoxStyle.DropDownList;
        cboTrigger.Location = new Point(20, 86);
        cboTrigger.Name = "cboTrigger";
        cboTrigger.Size = new Size(300, 23);
        cboTrigger.TabIndex = 3;
        // 
        // lblDays
        // 
        lblDays.AutoSize = true;
        lblDays.Location = new Point(334, 66);
        lblDays.Name = "lblDays";
        lblDays.TabIndex = 4;
        lblDays.Text = "Days *";
        // 
        // numDays
        // 
        numDays.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
        numDays.Maximum = new decimal(new int[] { 90, 0, 0, 0 });
        numDays.Value = new decimal(new int[] { 1, 0, 0, 0 });
        numDays.Location = new Point(334, 86);
        numDays.Name = "numDays";
        numDays.Size = new Size(116, 23);
        numDays.TabIndex = 5;
        // 
        // lblTriggerText
        // 
        lblTriggerText.ForeColor = Color.FromArgb(98, 112, 120);
        lblTriggerText.Location = new Point(20, 114);
        lblTriggerText.Name = "lblTriggerText";
        lblTriggerText.Size = new Size(430, 22);
        lblTriggerText.TabIndex = 6;
        lblTriggerText.Text = "";
        // 
        // chkActive
        // 
        chkActive.Location = new Point(20, 138);
        chkActive.Name = "chkActive";
        chkActive.Size = new Size(300, 22);
        chkActive.TabIndex = 7;
        chkActive.Text = "On (drafted automatically)";
        // 
        // lblSubject
        // 
        lblSubject.AutoSize = true;
        lblSubject.Location = new Point(20, 166);
        lblSubject.Name = "lblSubject";
        lblSubject.TabIndex = 8;
        lblSubject.Text = "Subject *";
        // 
        // txtSubject
        // 
        txtSubject.MaxLength = 200;
        txtSubject.Location = new Point(20, 186);
        txtSubject.Name = "txtSubject";
        txtSubject.Size = new Size(430, 23);
        txtSubject.TabIndex = 9;
        // 
        // lblBody
        // 
        lblBody.AutoSize = true;
        lblBody.Location = new Point(20, 216);
        lblBody.Name = "lblBody";
        lblBody.TabIndex = 10;
        lblBody.Text = "Message *";
        // 
        // txtBody
        // 
        txtBody.Multiline = true;
        txtBody.ScrollBars = ScrollBars.Vertical;
        txtBody.AcceptsReturn = true;
        txtBody.Location = new Point(20, 236);
        txtBody.Name = "txtBody";
        txtBody.Size = new Size(430, 290);
        txtBody.TabIndex = 11;
        // 
        // lblPreview
        // 
        lblPreview.AutoSize = true;
        lblPreview.Location = new Point(470, 14);
        lblPreview.Name = "lblPreview";
        lblPreview.TabIndex = 12;
        lblPreview.Text = "Preview (sample values)";
        // 
        // txtPreview
        // 
        txtPreview.ReadOnly = true;
        txtPreview.BackColor = Color.FromArgb(244, 246, 246);
        txtPreview.Multiline = true;
        txtPreview.ScrollBars = ScrollBars.Vertical;
        txtPreview.AcceptsReturn = true;
        txtPreview.Location = new Point(470, 34);
        txtPreview.Name = "txtPreview";
        txtPreview.Size = new Size(430, 492);
        txtPreview.TabIndex = 13;
        // 
        // lblPlaceholders
        // 
        lblPlaceholders.ForeColor = Color.FromArgb(98, 112, 120);
        lblPlaceholders.Location = new Point(20, 532);
        lblPlaceholders.Name = "lblPlaceholders";
        lblPlaceholders.Size = new Size(880, 36);
        lblPlaceholders.TabIndex = 14;
        lblPlaceholders.Text = "";
        // 
        // lblError
        // 
        lblError.Location = new Point(20, 568);
        lblError.Name = "lblError";
        lblError.Size = new Size(640, 40);
        lblError.TabIndex = 15;
        lblError.Text = "";
        // 
        // btnReset
        // 
        btnReset.Location = new Point(20, 610);
        btnReset.Name = "btnReset";
        btnReset.Size = new Size(190, 32);
        btnReset.TabIndex = 16;
        btnReset.Text = "Use default wording";
        btnReset.Click += btnReset_Click;
        // 
        // btnSave
        // 
        btnSave.Location = new Point(706, 610);
        btnSave.Name = "btnSave";
        btnSave.Size = new Size(100, 32);
        btnSave.TabIndex = 17;
        btnSave.Text = "Save";
        btnSave.Click += btnSave_Click;
        // 
        // btnCancel
        // 
        btnCancel.DialogResult = DialogResult.Cancel;
        btnCancel.Location = new Point(812, 610);
        btnCancel.Name = "btnCancel";
        btnCancel.Size = new Size(88, 32);
        btnCancel.TabIndex = 18;
        btnCancel.Text = "Cancel";
        // 
        // AutomaticEmailForm
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(920, 656);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        CancelButton = btnCancel;
        Text = "Automatic email";
        Controls.Add(lblName);
        Controls.Add(txtName);
        Controls.Add(lblTrigger);
        Controls.Add(cboTrigger);
        Controls.Add(lblDays);
        Controls.Add(numDays);
        Controls.Add(lblTriggerText);
        Controls.Add(chkActive);
        Controls.Add(lblSubject);
        Controls.Add(txtSubject);
        Controls.Add(lblBody);
        Controls.Add(txtBody);
        Controls.Add(lblPreview);
        Controls.Add(txtPreview);
        Controls.Add(lblPlaceholders);
        Controls.Add(lblError);
        Controls.Add(btnReset);
        Controls.Add(btnSave);
        Controls.Add(btnCancel);
        Name = "AutomaticEmailForm";
        ((System.ComponentModel.ISupportInitialize)numDays).EndInit();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Label lblName;
    private TextBox txtName;
    private Label lblTrigger;
    private ComboBox cboTrigger;
    private Label lblDays;
    private NumericUpDown numDays;
    private Label lblTriggerText;
    private CheckBox chkActive;
    private Label lblSubject;
    private TextBox txtSubject;
    private Label lblBody;
    private TextBox txtBody;
    private Label lblPreview;
    private TextBox txtPreview;
    private Label lblPlaceholders;
    private Label lblError;
    private Button btnReset;
    private Button btnSave;
    private Button btnCancel;
}
