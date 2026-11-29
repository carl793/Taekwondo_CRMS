namespace NTA_CRMS.Dialogs;

partial class LeadEditForm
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
        grpWho = new GroupBox();
        lblFirst = new Label();
        txtFirst = new TextBox();
        lblLast = new Label();
        txtLast = new TextBox();
        lblGuardian = new Label();
        txtGuardian = new TextBox();
        grpContact = new GroupBox();
        lblContact = new Label();
        txtContact = new TextBox();
        lblEmail = new Label();
        txtEmail = new TextBox();
        lblContactHint = new Label();
        grpInquiry = new GroupBox();
        lblSource = new Label();
        cboSource = new ComboBox();
        lblReason = new Label();
        cboReason = new ComboBox();
        lblNotes = new Label();
        txtNotes = new TextBox();
        grpFollowUp = new GroupBox();
        lblAssigned = new Label();
        cboAssigned = new ComboBox();
        lblStatus = new Label();
        cboStatus = new ComboBox();
        lblStatusHint = new Label();
        grpTrial = new GroupBox();
        chkSchedule = new CheckBox();
        lblTrialDate = new Label();
        dtpTrialDate = new DateTimePicker();
        lblTrialTime = new Label();
        dtpTrialTime = new DateTimePicker();
        lblTrialNote = new Label();
        pnlActiveTrial = new Panel();
        lblActiveTrial = new Label();
        btnAttended = new Button();
        btnNoShow = new Button();
        btnReschedule = new Button();
        btnCancelTrial = new Button();
        lblTrialActionNote = new Label();
        lblHistory = new Label();
        gridHistory = new DataGridView();
        btnConvert = new Button();
        lblMeta = new Label();
        btnCancel = new Button();
        btnSave = new Button();
        ((System.ComponentModel.ISupportInitialize)gridHistory).BeginInit();
        grpWho.SuspendLayout();
        grpContact.SuspendLayout();
        grpInquiry.SuspendLayout();
        grpFollowUp.SuspendLayout();
        grpTrial.SuspendLayout();
        pnlActiveTrial.SuspendLayout();
        SuspendLayout();
        // 
        // grpWho
        // 
        grpWho.Controls.Add(lblFirst);
        grpWho.Controls.Add(txtFirst);
        grpWho.Controls.Add(lblLast);
        grpWho.Controls.Add(txtLast);
        grpWho.Controls.Add(lblGuardian);
        grpWho.Controls.Add(txtGuardian);
        grpWho.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        grpWho.Location = new Point(12, 10);
        grpWho.Name = "grpWho";
        grpWho.Size = new Size(372, 176);
        grpWho.TabIndex = 0;
        grpWho.Text = "Who is inquiring";
        // 
        // lblFirst
        // 
        lblFirst.AutoSize = true;
        lblFirst.Font = new Font("Segoe UI", 9F);
        lblFirst.Location = new Point(14, 22);
        lblFirst.Name = "lblFirst";
        lblFirst.TabIndex = 0;
        lblFirst.Text = "First Name *";
        // 
        // txtFirst
        // 
        txtFirst.Font = new Font("Segoe UI", 9F);
        txtFirst.Location = new Point(14, 40);
        txtFirst.Name = "txtFirst";
        txtFirst.Size = new Size(344, 23);
        txtFirst.TabIndex = 1;
        // 
        // lblLast
        // 
        lblLast.AutoSize = true;
        lblLast.Font = new Font("Segoe UI", 9F);
        lblLast.Location = new Point(14, 72);
        lblLast.Name = "lblLast";
        lblLast.TabIndex = 2;
        lblLast.Text = "Last Name *";
        // 
        // txtLast
        // 
        txtLast.Font = new Font("Segoe UI", 9F);
        txtLast.Location = new Point(14, 90);
        txtLast.Name = "txtLast";
        txtLast.Size = new Size(344, 23);
        txtLast.TabIndex = 3;
        // 
        // lblGuardian
        // 
        lblGuardian.AutoSize = true;
        lblGuardian.Font = new Font("Segoe UI", 9F);
        lblGuardian.Location = new Point(14, 122);
        lblGuardian.Name = "lblGuardian";
        lblGuardian.TabIndex = 4;
        lblGuardian.Text = "Guardian Name (if asking on behalf of someone else)";
        // 
        // txtGuardian
        // 
        txtGuardian.Font = new Font("Segoe UI", 9F);
        txtGuardian.Location = new Point(14, 140);
        txtGuardian.Name = "txtGuardian";
        txtGuardian.Size = new Size(344, 23);
        txtGuardian.TabIndex = 5;
        // 
        // grpContact
        // 
        grpContact.Controls.Add(lblContact);
        grpContact.Controls.Add(txtContact);
        grpContact.Controls.Add(lblEmail);
        grpContact.Controls.Add(txtEmail);
        grpContact.Controls.Add(lblContactHint);
        grpContact.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        grpContact.Location = new Point(12, 192);
        grpContact.Name = "grpContact";
        grpContact.Size = new Size(372, 154);
        grpContact.TabIndex = 1;
        grpContact.Text = "How to reach them";
        // 
        // lblContact
        // 
        lblContact.AutoSize = true;
        lblContact.Font = new Font("Segoe UI", 9F);
        lblContact.Location = new Point(14, 22);
        lblContact.Name = "lblContact";
        lblContact.TabIndex = 0;
        lblContact.Text = "Contact Number";
        // 
        // txtContact
        // 
        txtContact.Font = new Font("Segoe UI", 9F);
        txtContact.Location = new Point(14, 40);
        txtContact.Name = "txtContact";
        txtContact.Size = new Size(344, 23);
        txtContact.TabIndex = 1;
        // 
        // lblEmail
        // 
        lblEmail.AutoSize = true;
        lblEmail.Font = new Font("Segoe UI", 9F);
        lblEmail.Location = new Point(14, 72);
        lblEmail.Name = "lblEmail";
        lblEmail.TabIndex = 2;
        lblEmail.Text = "Email";
        // 
        // txtEmail
        // 
        txtEmail.Font = new Font("Segoe UI", 9F);
        txtEmail.Location = new Point(14, 90);
        txtEmail.Name = "txtEmail";
        txtEmail.Size = new Size(344, 23);
        txtEmail.TabIndex = 3;
        // 
        // lblContactHint
        // 
        lblContactHint.ForeColor = Color.FromArgb(98, 112, 120);
        lblContactHint.Font = new Font("Segoe UI", 9F);
        lblContactHint.Location = new Point(14, 120);
        lblContactHint.Name = "lblContactHint";
        lblContactHint.Size = new Size(344, 28);
        lblContactHint.TabIndex = 4;
        lblContactHint.Text = "At least one of Contact Number or Email is required.";
        // 
        // grpInquiry
        // 
        grpInquiry.Controls.Add(lblSource);
        grpInquiry.Controls.Add(cboSource);
        grpInquiry.Controls.Add(lblReason);
        grpInquiry.Controls.Add(cboReason);
        grpInquiry.Controls.Add(lblNotes);
        grpInquiry.Controls.Add(txtNotes);
        grpInquiry.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        grpInquiry.Location = new Point(396, 10);
        grpInquiry.Name = "grpInquiry";
        grpInquiry.Size = new Size(372, 222);
        grpInquiry.TabIndex = 2;
        grpInquiry.Text = "The inquiry";
        // 
        // lblSource
        // 
        lblSource.AutoSize = true;
        lblSource.Font = new Font("Segoe UI", 9F);
        lblSource.Location = new Point(14, 22);
        lblSource.Name = "lblSource";
        lblSource.TabIndex = 0;
        lblSource.Text = "Source — how they reached out *";
        // 
        // cboSource
        // 
        cboSource.DropDownStyle = ComboBoxStyle.DropDownList;
        cboSource.Font = new Font("Segoe UI", 9F);
        cboSource.Location = new Point(14, 40);
        cboSource.Name = "cboSource";
        cboSource.Size = new Size(344, 23);
        cboSource.TabIndex = 1;
        // 
        // lblReason
        // 
        lblReason.AutoSize = true;
        lblReason.Font = new Font("Segoe UI", 9F);
        lblReason.Location = new Point(14, 72);
        lblReason.Name = "lblReason";
        lblReason.TabIndex = 2;
        lblReason.Text = "Inquiry Reason *";
        // 
        // cboReason
        // 
        cboReason.DropDownStyle = ComboBoxStyle.DropDownList;
        cboReason.Font = new Font("Segoe UI", 9F);
        cboReason.Location = new Point(14, 90);
        cboReason.Name = "cboReason";
        cboReason.Size = new Size(344, 23);
        cboReason.TabIndex = 3;
        cboReason.SelectedIndexChanged += cboReason_SelectedIndexChanged;
        // 
        // lblNotes
        // 
        lblNotes.AutoSize = true;
        lblNotes.Font = new Font("Segoe UI", 9F);
        lblNotes.Location = new Point(14, 122);
        lblNotes.Name = "lblNotes";
        lblNotes.TabIndex = 4;
        lblNotes.Text = "Interest Notes";
        // 
        // txtNotes
        // 
        txtNotes.Multiline = true;
        txtNotes.ScrollBars = ScrollBars.Vertical;
        txtNotes.Font = new Font("Segoe UI", 9F);
        txtNotes.Location = new Point(14, 140);
        txtNotes.Name = "txtNotes";
        txtNotes.Size = new Size(344, 70);
        txtNotes.TabIndex = 5;
        // 
        // grpFollowUp
        // 
        grpFollowUp.Controls.Add(lblAssigned);
        grpFollowUp.Controls.Add(cboAssigned);
        grpFollowUp.Controls.Add(lblStatus);
        grpFollowUp.Controls.Add(cboStatus);
        grpFollowUp.Controls.Add(lblStatusHint);
        grpFollowUp.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        grpFollowUp.Location = new Point(396, 238);
        grpFollowUp.Name = "grpFollowUp";
        grpFollowUp.Size = new Size(372, 108);
        grpFollowUp.TabIndex = 3;
        grpFollowUp.Text = "Follow-up";
        // 
        // lblAssigned
        // 
        lblAssigned.AutoSize = true;
        lblAssigned.Font = new Font("Segoe UI", 9F);
        lblAssigned.Location = new Point(14, 22);
        lblAssigned.Name = "lblAssigned";
        lblAssigned.TabIndex = 0;
        lblAssigned.Text = "Assigned To *";
        // 
        // cboAssigned
        // 
        cboAssigned.DropDownStyle = ComboBoxStyle.DropDownList;
        cboAssigned.Font = new Font("Segoe UI", 9F);
        cboAssigned.Location = new Point(14, 40);
        cboAssigned.Name = "cboAssigned";
        cboAssigned.Size = new Size(344, 23);
        cboAssigned.TabIndex = 1;
        // 
        // lblStatus
        // 
        lblStatus.AutoSize = true;
        lblStatus.Font = new Font("Segoe UI", 9F);
        lblStatus.Location = new Point(14, 70);
        lblStatus.Name = "lblStatus";
        lblStatus.TabIndex = 2;
        lblStatus.Text = "Status";
        // 
        // cboStatus
        // 
        cboStatus.DropDownStyle = ComboBoxStyle.DropDownList;
        cboStatus.Font = new Font("Segoe UI", 9F);
        cboStatus.Location = new Point(60, 67);
        cboStatus.Name = "cboStatus";
        cboStatus.Size = new Size(130, 23);
        cboStatus.TabIndex = 3;
        // 
        // lblStatusHint
        // 
        lblStatusHint.ForeColor = Color.FromArgb(98, 112, 120);
        lblStatusHint.Font = new Font("Segoe UI", 9F);
        lblStatusHint.Location = new Point(198, 66);
        lblStatusHint.Name = "lblStatusHint";
        lblStatusHint.Size = new Size(166, 34);
        lblStatusHint.TabIndex = 4;
        lblStatusHint.Text = "\"Converted\" is set only by Convert to Athlete.";
        // 
        // grpTrial
        // 
        grpTrial.Controls.Add(chkSchedule);
        grpTrial.Controls.Add(lblTrialDate);
        grpTrial.Controls.Add(dtpTrialDate);
        grpTrial.Controls.Add(lblTrialTime);
        grpTrial.Controls.Add(dtpTrialTime);
        grpTrial.Controls.Add(lblTrialNote);
        grpTrial.Controls.Add(pnlActiveTrial);
        grpTrial.Controls.Add(lblHistory);
        grpTrial.Controls.Add(gridHistory);
        grpTrial.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        grpTrial.Location = new Point(12, 352);
        grpTrial.Name = "grpTrial";
        grpTrial.Size = new Size(756, 222);
        grpTrial.TabIndex = 4;
        grpTrial.Text = "Free trial class";
        // 
        // chkSchedule
        // 
        chkSchedule.AutoSize = true;
        chkSchedule.Font = new Font("Segoe UI", 9F);
        chkSchedule.Location = new Point(16, 24);
        chkSchedule.Name = "chkSchedule";
        chkSchedule.TabIndex = 0;
        chkSchedule.Text = "Schedule a free trial class?";
        chkSchedule.CheckedChanged += chkSchedule_CheckedChanged;
        // 
        // lblTrialDate
        // 
        lblTrialDate.AutoSize = true;
        lblTrialDate.Font = new Font("Segoe UI", 9F);
        lblTrialDate.Location = new Point(230, 26);
        lblTrialDate.Name = "lblTrialDate";
        lblTrialDate.TabIndex = 1;
        lblTrialDate.Text = "Date";
        // 
        // dtpTrialDate
        // 
        dtpTrialDate.Format = DateTimePickerFormat.Short;
        dtpTrialDate.Font = new Font("Segoe UI", 9F);
        dtpTrialDate.Location = new Point(266, 22);
        dtpTrialDate.Name = "dtpTrialDate";
        dtpTrialDate.Size = new Size(140, 23);
        dtpTrialDate.TabIndex = 2;
        // 
        // lblTrialTime
        // 
        lblTrialTime.AutoSize = true;
        lblTrialTime.Font = new Font("Segoe UI", 9F);
        lblTrialTime.Location = new Point(420, 26);
        lblTrialTime.Name = "lblTrialTime";
        lblTrialTime.TabIndex = 3;
        lblTrialTime.Text = "Time";
        // 
        // dtpTrialTime
        // 
        dtpTrialTime.Format = DateTimePickerFormat.Custom;
        dtpTrialTime.CustomFormat = "h:mm tt";
        dtpTrialTime.ShowUpDown = true;
        dtpTrialTime.Font = new Font("Segoe UI", 9F);
        dtpTrialTime.Location = new Point(456, 22);
        dtpTrialTime.Name = "dtpTrialTime";
        dtpTrialTime.Size = new Size(100, 23);
        dtpTrialTime.TabIndex = 4;
        // 
        // lblTrialNote
        // 
        lblTrialNote.ForeColor = Color.FromArgb(98, 112, 120);
        lblTrialNote.Font = new Font("Segoe UI", 9F);
        lblTrialNote.Location = new Point(570, 22);
        lblTrialNote.Name = "lblTrialNote";
        lblTrialNote.Size = new Size(170, 34);
        lblTrialNote.TabIndex = 5;
        lblTrialNote.Text = "Booked when you Save the lead.";
        // 
        // pnlActiveTrial
        // 
        pnlActiveTrial.Controls.Add(lblActiveTrial);
        pnlActiveTrial.Controls.Add(btnAttended);
        pnlActiveTrial.Controls.Add(btnNoShow);
        pnlActiveTrial.Controls.Add(btnReschedule);
        pnlActiveTrial.Controls.Add(btnCancelTrial);
        pnlActiveTrial.Controls.Add(lblTrialActionNote);
        pnlActiveTrial.Font = new Font("Segoe UI", 9F);
        pnlActiveTrial.Location = new Point(16, 20);
        pnlActiveTrial.Name = "pnlActiveTrial";
        pnlActiveTrial.Size = new Size(724, 76);
        pnlActiveTrial.TabIndex = 6;
        // 
        // lblActiveTrial
        // 
        lblActiveTrial.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        lblActiveTrial.Location = new Point(0, 2);
        lblActiveTrial.Name = "lblActiveTrial";
        lblActiveTrial.Size = new Size(724, 34);
        lblActiveTrial.TabIndex = 0;
        lblActiveTrial.Text = "Trial scheduled";
        // 
        // btnAttended
        // 
        btnAttended.Font = new Font("Segoe UI", 9F);
        btnAttended.Location = new Point(0, 40);
        btnAttended.Name = "btnAttended";
        btnAttended.Size = new Size(120, 30);
        btnAttended.TabIndex = 1;
        btnAttended.Text = "Mark Attended";
        btnAttended.Click += btnAttended_Click;
        // 
        // btnNoShow
        // 
        btnNoShow.Font = new Font("Segoe UI", 9F);
        btnNoShow.Location = new Point(126, 40);
        btnNoShow.Name = "btnNoShow";
        btnNoShow.Size = new Size(120, 30);
        btnNoShow.TabIndex = 2;
        btnNoShow.Text = "Mark No-Show";
        btnNoShow.Click += btnNoShow_Click;
        // 
        // btnReschedule
        // 
        btnReschedule.Font = new Font("Segoe UI", 9F);
        btnReschedule.Location = new Point(252, 40);
        btnReschedule.Name = "btnReschedule";
        btnReschedule.Size = new Size(110, 30);
        btnReschedule.TabIndex = 3;
        btnReschedule.Text = "Reschedule...";
        btnReschedule.Click += btnReschedule_Click;
        // 
        // btnCancelTrial
        // 
        btnCancelTrial.Font = new Font("Segoe UI", 9F);
        btnCancelTrial.Location = new Point(368, 40);
        btnCancelTrial.Name = "btnCancelTrial";
        btnCancelTrial.Size = new Size(110, 30);
        btnCancelTrial.TabIndex = 4;
        btnCancelTrial.Text = "Cancel Trial";
        btnCancelTrial.Click += btnCancelTrial_Click;
        // 
        // lblTrialActionNote
        // 
        lblTrialActionNote.ForeColor = Color.FromArgb(98, 112, 120);
        lblTrialActionNote.Font = new Font("Segoe UI", 9F);
        lblTrialActionNote.Location = new Point(490, 40);
        lblTrialActionNote.Name = "lblTrialActionNote";
        lblTrialActionNote.Size = new Size(234, 34);
        lblTrialActionNote.TabIndex = 5;
        lblTrialActionNote.Text = "These save immediately. Reschedule keeps the old booking as history.";
        // 
        // lblHistory
        // 
        lblHistory.AutoSize = true;
        lblHistory.Font = new Font("Segoe UI", 9F);
        lblHistory.Location = new Point(16, 102);
        lblHistory.Name = "lblHistory";
        lblHistory.TabIndex = 7;
        lblHistory.Text = "Trial history";
        // 
        // gridHistory
        // 
        gridHistory.Font = new Font("Segoe UI", 9F);
        gridHistory.Location = new Point(16, 120);
        gridHistory.Name = "gridHistory";
        gridHistory.Size = new Size(724, 92);
        gridHistory.TabIndex = 8;
        // 
        // btnConvert
        // 
        btnConvert.Location = new Point(12, 590);
        btnConvert.Name = "btnConvert";
        btnConvert.Size = new Size(150, 32);
        btnConvert.TabIndex = 5;
        btnConvert.Text = "Convert to Athlete";
        btnConvert.Click += btnConvert_Click;
        // 
        // lblMeta
        // 
        lblMeta.ForeColor = Color.FromArgb(98, 112, 120);
        lblMeta.TextAlign = ContentAlignment.MiddleLeft;
        lblMeta.Location = new Point(172, 592);
        lblMeta.Name = "lblMeta";
        lblMeta.Size = new Size(370, 30);
        lblMeta.TabIndex = 6;
        lblMeta.Text = "";
        // 
        // btnCancel
        // 
        btnCancel.DialogResult = DialogResult.Cancel;
        btnCancel.Location = new Point(576, 590);
        btnCancel.Name = "btnCancel";
        btnCancel.Size = new Size(90, 32);
        btnCancel.TabIndex = 7;
        btnCancel.Text = "Close";
        // 
        // btnSave
        // 
        btnSave.Location = new Point(672, 590);
        btnSave.Name = "btnSave";
        btnSave.Size = new Size(96, 32);
        btnSave.TabIndex = 8;
        btnSave.Text = "Save";
        btnSave.Click += btnSave_Click;
        // 
        // LeadEditForm
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(780, 636);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Lead";
        BackColor = Color.White;
        AcceptButton = btnSave;
        CancelButton = btnCancel;
        Controls.Add(grpWho);
        Controls.Add(grpContact);
        Controls.Add(grpInquiry);
        Controls.Add(grpFollowUp);
        Controls.Add(grpTrial);
        Controls.Add(btnConvert);
        Controls.Add(lblMeta);
        Controls.Add(btnCancel);
        Controls.Add(btnSave);
        Name = "LeadEditForm";
        ((System.ComponentModel.ISupportInitialize)gridHistory).EndInit();
        grpWho.ResumeLayout(false);
        grpWho.PerformLayout();
        grpContact.ResumeLayout(false);
        grpContact.PerformLayout();
        grpInquiry.ResumeLayout(false);
        grpInquiry.PerformLayout();
        grpFollowUp.ResumeLayout(false);
        grpFollowUp.PerformLayout();
        grpTrial.ResumeLayout(false);
        grpTrial.PerformLayout();
        pnlActiveTrial.ResumeLayout(false);
        pnlActiveTrial.PerformLayout();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private GroupBox grpWho;
    private Label lblFirst;
    private TextBox txtFirst;
    private Label lblLast;
    private TextBox txtLast;
    private Label lblGuardian;
    private TextBox txtGuardian;
    private GroupBox grpContact;
    private Label lblContact;
    private TextBox txtContact;
    private Label lblEmail;
    private TextBox txtEmail;
    private Label lblContactHint;
    private GroupBox grpInquiry;
    private Label lblSource;
    private ComboBox cboSource;
    private Label lblReason;
    private ComboBox cboReason;
    private Label lblNotes;
    private TextBox txtNotes;
    private GroupBox grpFollowUp;
    private Label lblAssigned;
    private ComboBox cboAssigned;
    private Label lblStatus;
    private ComboBox cboStatus;
    private Label lblStatusHint;
    private GroupBox grpTrial;
    private CheckBox chkSchedule;
    private Label lblTrialDate;
    private DateTimePicker dtpTrialDate;
    private Label lblTrialTime;
    private DateTimePicker dtpTrialTime;
    private Label lblTrialNote;
    private Panel pnlActiveTrial;
    private Label lblActiveTrial;
    private Button btnAttended;
    private Button btnNoShow;
    private Button btnReschedule;
    private Button btnCancelTrial;
    private Label lblTrialActionNote;
    private Label lblHistory;
    private DataGridView gridHistory;
    private Button btnConvert;
    private Label lblMeta;
    private Button btnCancel;
    private Button btnSave;
}
