namespace NTA_CRMS.Dialogs;

partial class LogFeedbackForm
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
        lblType = new Label();
        cboType = new ComboBox();
        lblSubject = new Label();
        cboSubject = new ComboBox();
        lblDescription = new Label();
        txtDescription = new TextBox();
        lblAthlete = new Label();
        cboAthlete = new ComboBox();
        lblNote = new Label();
        btnHelp = new Button();
        btnCancel = new Button();
        btnSave = new Button();
        SuspendLayout();
        // 
        // lblType
        // 
        lblType.AutoSize = true;
        lblType.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        lblType.Location = new Point(16, 14);
        lblType.Name = "lblType";
        lblType.TabIndex = 0;
        lblType.Text = "Type *";
        // 
        // cboType
        // 
        cboType.DropDownStyle = ComboBoxStyle.DropDownList;
        cboType.Location = new Point(16, 34);
        cboType.Name = "cboType";
        cboType.Size = new Size(284, 23);
        cboType.TabIndex = 1;
        // 
        // lblSubject
        // 
        lblSubject.AutoSize = true;
        lblSubject.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        lblSubject.Location = new Point(316, 14);
        lblSubject.Name = "lblSubject";
        lblSubject.TabIndex = 2;
        lblSubject.Text = "About *";
        // 
        // cboSubject
        // 
        cboSubject.DropDownStyle = ComboBoxStyle.DropDownList;
        cboSubject.Location = new Point(316, 34);
        cboSubject.Name = "cboSubject";
        cboSubject.Size = new Size(288, 23);
        cboSubject.TabIndex = 3;
        // 
        // lblDescription
        // 
        lblDescription.AutoSize = true;
        lblDescription.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        lblDescription.Location = new Point(16, 70);
        lblDescription.Name = "lblDescription";
        lblDescription.TabIndex = 4;
        lblDescription.Text = "Description *";
        // 
        // txtDescription
        // 
        txtDescription.Multiline = true;
        txtDescription.ScrollBars = ScrollBars.Vertical;
        txtDescription.Location = new Point(16, 90);
        txtDescription.Name = "txtDescription";
        txtDescription.Size = new Size(588, 96);
        txtDescription.TabIndex = 5;
        // 
        // lblAthlete
        // 
        lblAthlete.AutoSize = true;
        lblAthlete.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        lblAthlete.Location = new Point(16, 198);
        lblAthlete.Name = "lblAthlete";
        lblAthlete.TabIndex = 6;
        lblAthlete.Text = "Athlete filing (optional)";
        // 
        // cboAthlete
        // 
        cboAthlete.Location = new Point(16, 218);
        cboAthlete.Name = "cboAthlete";
        cboAthlete.Size = new Size(284, 23);
        cboAthlete.TabIndex = 7;
        // 
        // lblNote
        // 
        lblNote.ForeColor = Color.FromArgb(98, 112, 120);
        lblNote.Location = new Point(58, 258);
        lblNote.Name = "lblNote";
        lblNote.Size = new Size(340, 32);
        lblNote.TabIndex = 8;
        lblNote.Text = "";
        lblNote.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // btnHelp
        // 
        btnHelp.Location = new Point(16, 257);
        btnHelp.Name = "btnHelp";
        btnHelp.Size = new Size(34, 34);
        btnHelp.TabIndex = 11;
        btnHelp.Text = "?";
        // 
        // btnCancel
        // 
        btnCancel.DialogResult = DialogResult.Cancel;
        btnCancel.Location = new Point(410, 258);
        btnCancel.Name = "btnCancel";
        btnCancel.Size = new Size(96, 32);
        btnCancel.TabIndex = 9;
        btnCancel.Text = "Cancel";
        // 
        // btnSave
        // 
        btnSave.Location = new Point(512, 258);
        btnSave.Name = "btnSave";
        btnSave.Size = new Size(92, 32);
        btnSave.TabIndex = 10;
        btnSave.Text = "Save entry";
        btnSave.Click += btnSave_Click;
        // 
        // LogFeedbackForm
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(620, 306);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Log feedback / complaint";
        BackColor = Color.White;
        AcceptButton = btnSave;
        CancelButton = btnCancel;
        Controls.Add(lblType);
        Controls.Add(cboType);
        Controls.Add(lblSubject);
        Controls.Add(cboSubject);
        Controls.Add(lblDescription);
        Controls.Add(txtDescription);
        Controls.Add(lblAthlete);
        Controls.Add(cboAthlete);
        Controls.Add(lblNote);
        Controls.Add(btnHelp);
        Controls.Add(btnCancel);
        Controls.Add(btnSave);
        Name = "LogFeedbackForm";
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Label lblType;
    private ComboBox cboType;
    private Label lblSubject;
    private ComboBox cboSubject;
    private Label lblDescription;
    private TextBox txtDescription;
    private Label lblAthlete;
    private ComboBox cboAthlete;
    private Label lblNote;
    private Button btnHelp;
    private Button btnCancel;
    private Button btnSave;
}
