namespace NTA_CRMS.Dialogs;

partial class ResolveFeedbackForm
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
        lblEntry = new Label();
        txtEntry = new TextBox();
        lblOutcome = new Label();
        rdoResolved = new RadioButton();
        rdoDismissed = new RadioButton();
        lblNotes = new Label();
        txtNotes = new TextBox();
        btnCancel = new Button();
        btnSave = new Button();
        SuspendLayout();
        // 
        // lblEntry
        // 
        lblEntry.AutoSize = true;
        lblEntry.Location = new Point(16, 14);
        lblEntry.Name = "lblEntry";
        lblEntry.TabIndex = 0;
        lblEntry.Text = "Entry";
        // 
        // txtEntry
        // 
        txtEntry.Multiline = true;
        txtEntry.ReadOnly = true;
        txtEntry.ScrollBars = ScrollBars.Vertical;
        txtEntry.BackColor = Color.FromArgb(244, 246, 246);
        txtEntry.Location = new Point(16, 34);
        txtEntry.Name = "txtEntry";
        txtEntry.Size = new Size(508, 100);
        txtEntry.TabIndex = 1;
        // 
        // lblOutcome
        // 
        lblOutcome.AutoSize = true;
        lblOutcome.Location = new Point(16, 146);
        lblOutcome.Name = "lblOutcome";
        lblOutcome.TabIndex = 2;
        lblOutcome.Text = "Outcome *";
        // 
        // rdoResolved
        // 
        rdoResolved.AutoSize = true;
        rdoResolved.Checked = true;
        rdoResolved.Location = new Point(16, 166);
        rdoResolved.Name = "rdoResolved";
        rdoResolved.TabIndex = 3;
        rdoResolved.Text = "Resolved";
        // 
        // rdoDismissed
        // 
        rdoDismissed.AutoSize = true;
        rdoDismissed.Location = new Point(110, 166);
        rdoDismissed.Name = "rdoDismissed";
        rdoDismissed.TabIndex = 4;
        rdoDismissed.Text = "Dismissed";
        // 
        // lblNotes
        // 
        lblNotes.AutoSize = true;
        lblNotes.Location = new Point(16, 198);
        lblNotes.Name = "lblNotes";
        lblNotes.TabIndex = 5;
        lblNotes.Text = "Resolution Notes *";
        // 
        // txtNotes
        // 
        txtNotes.Multiline = true;
        txtNotes.ScrollBars = ScrollBars.Vertical;
        txtNotes.Location = new Point(16, 218);
        txtNotes.Name = "txtNotes";
        txtNotes.Size = new Size(508, 120);
        txtNotes.TabIndex = 6;
        // 
        // btnCancel
        // 
        btnCancel.DialogResult = DialogResult.Cancel;
        btnCancel.Location = new Point(316, 362);
        btnCancel.Name = "btnCancel";
        btnCancel.Size = new Size(90, 32);
        btnCancel.TabIndex = 7;
        btnCancel.Text = "Cancel";
        // 
        // btnSave
        // 
        btnSave.Location = new Point(412, 362);
        btnSave.Name = "btnSave";
        btnSave.Size = new Size(112, 32);
        btnSave.TabIndex = 8;
        btnSave.Text = "Save Resolution";
        btnSave.Click += btnSave_Click;
        // 
        // ResolveFeedbackForm
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(540, 410);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Resolve Feedback / Complaint";
        BackColor = Color.White;
        AcceptButton = btnSave;
        CancelButton = btnCancel;
        Controls.Add(lblEntry);
        Controls.Add(txtEntry);
        Controls.Add(lblOutcome);
        Controls.Add(rdoResolved);
        Controls.Add(rdoDismissed);
        Controls.Add(lblNotes);
        Controls.Add(txtNotes);
        Controls.Add(btnCancel);
        Controls.Add(btnSave);
        Name = "ResolveFeedbackForm";
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Label lblEntry;
    private TextBox txtEntry;
    private Label lblOutcome;
    private RadioButton rdoResolved;
    private RadioButton rdoDismissed;
    private Label lblNotes;
    private TextBox txtNotes;
    private Button btnCancel;
    private Button btnSave;
}
