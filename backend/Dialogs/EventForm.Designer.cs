namespace NTA_CRMS.Dialogs;

partial class EventForm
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
        lblDate = new Label();
        dtpDate = new DateTimePicker();
        chkTime = new CheckBox();
        dtpTime = new DateTimePicker();
        lblVenue = new Label();
        txtVenue = new TextBox();
        lblFee = new Label();
        numFee = new NumericUpDown();
        chkDue = new CheckBox();
        dtpDue = new DateTimePicker();
        lblOrganizer = new Label();
        txtOrganizer = new TextBox();
        lblNotes = new Label();
        txtNotes = new TextBox();
        lblPick = new Label();
        picker = new UI.AthletePicker();
        lblError = new Label();
        btnCancel = new Button();
        btnSave = new Button();
        ((System.ComponentModel.ISupportInitialize)numFee).BeginInit();
        SuspendLayout();
        // 
        // lblName
        // 
        lblName.AutoSize = true;
        lblName.Location = new Point(16, 14);
        lblName.Name = "lblName";
        lblName.TabIndex = 0;
        lblName.Text = "Name *";
        // 
        // txtName
        // 
        txtName.MaxLength = 150;
        txtName.Location = new Point(16, 34);
        txtName.Name = "txtName";
        txtName.Size = new Size(330, 23);
        txtName.TabIndex = 1;
        // 
        // lblDate
        // 
        lblDate.AutoSize = true;
        lblDate.Location = new Point(358, 14);
        lblDate.Name = "lblDate";
        lblDate.TabIndex = 2;
        lblDate.Text = "Date *";
        // 
        // dtpDate
        // 
        dtpDate.Format = DateTimePickerFormat.Short;
        dtpDate.Location = new Point(358, 34);
        dtpDate.Name = "dtpDate";
        dtpDate.Size = new Size(120, 23);
        dtpDate.TabIndex = 3;
        dtpDate.ValueChanged += dtpDate_ValueChanged;
        // 
        // chkTime
        // 
        chkTime.AutoSize = true;
        chkTime.Location = new Point(490, 12);
        chkTime.Name = "chkTime";
        chkTime.TabIndex = 4;
        chkTime.Text = "Start time";
        chkTime.CheckedChanged += chkTime_CheckedChanged;
        // 
        // dtpTime
        // 
        dtpTime.Format = DateTimePickerFormat.Time;
        dtpTime.ShowUpDown = true;
        dtpTime.Location = new Point(490, 34);
        dtpTime.Name = "dtpTime";
        dtpTime.Size = new Size(100, 23);
        dtpTime.TabIndex = 5;
        // 
        // lblVenue
        // 
        lblVenue.AutoSize = true;
        lblVenue.Location = new Point(602, 14);
        lblVenue.Name = "lblVenue";
        lblVenue.TabIndex = 6;
        lblVenue.Text = "Venue";
        // 
        // txtVenue
        // 
        txtVenue.MaxLength = 200;
        txtVenue.Location = new Point(602, 34);
        txtVenue.Name = "txtVenue";
        txtVenue.Size = new Size(326, 23);
        txtVenue.TabIndex = 7;
        // 
        // lblFee
        // 
        lblFee.AutoSize = true;
        lblFee.Location = new Point(16, 66);
        lblFee.Name = "lblFee";
        lblFee.TabIndex = 8;
        lblFee.Text = "Fee per athlete (0 = free)";
        // 
        // numFee
        // 
        numFee.DecimalPlaces = 2;
        numFee.Maximum = new decimal(1000000);
        numFee.Increment = new decimal(50);
        numFee.ThousandsSeparator = true;
        numFee.Location = new Point(16, 86);
        numFee.Name = "numFee";
        numFee.Size = new Size(150, 23);
        numFee.TabIndex = 9;
        // 
        // chkDue
        // 
        chkDue.AutoSize = true;
        chkDue.Location = new Point(178, 64);
        chkDue.Name = "chkDue";
        chkDue.TabIndex = 10;
        chkDue.Text = "Payment due date";
        chkDue.CheckedChanged += chkDue_CheckedChanged;
        // 
        // dtpDue
        // 
        dtpDue.Format = DateTimePickerFormat.Short;
        dtpDue.Location = new Point(178, 86);
        dtpDue.Name = "dtpDue";
        dtpDue.Size = new Size(168, 23);
        dtpDue.TabIndex = 11;
        // 
        // lblOrganizer
        // 
        lblOrganizer.AutoSize = true;
        lblOrganizer.Location = new Point(358, 66);
        lblOrganizer.Name = "lblOrganizer";
        lblOrganizer.TabIndex = 12;
        lblOrganizer.Text = "Organizer";
        // 
        // txtOrganizer
        // 
        txtOrganizer.MaxLength = 200;
        txtOrganizer.Location = new Point(358, 86);
        txtOrganizer.Name = "txtOrganizer";
        txtOrganizer.Size = new Size(232, 23);
        txtOrganizer.TabIndex = 13;
        // 
        // lblNotes
        // 
        lblNotes.AutoSize = true;
        lblNotes.Location = new Point(602, 66);
        lblNotes.Name = "lblNotes";
        lblNotes.TabIndex = 14;
        lblNotes.Text = "Notes";
        // 
        // txtNotes
        // 
        txtNotes.MaxLength = 1000;
        txtNotes.Location = new Point(602, 86);
        txtNotes.Name = "txtNotes";
        txtNotes.Size = new Size(326, 23);
        txtNotes.TabIndex = 15;
        // 
        // lblPick
        // 
        lblPick.ForeColor = Color.FromArgb(98, 112, 120);
        lblPick.Location = new Point(16, 120);
        lblPick.Name = "lblPick";
        lblPick.Size = new Size(912, 20);
        lblPick.TabIndex = 16;
        lblPick.Text = "";
        // 
        // picker
        // 
        picker.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        picker.Location = new Point(16, 142);
        picker.Name = "picker";
        picker.Size = new Size(912, 386);
        picker.TabIndex = 17;
        // 
        // lblError
        // 
        lblError.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        lblError.Location = new Point(16, 534);
        lblError.Name = "lblError";
        lblError.Size = new Size(680, 62);
        lblError.TabIndex = 18;
        lblError.Text = "";
        // 
        // btnCancel
        // 
        btnCancel.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
        btnCancel.DialogResult = DialogResult.Cancel;
        btnCancel.Location = new Point(706, 556);
        btnCancel.Name = "btnCancel";
        btnCancel.Size = new Size(90, 32);
        btnCancel.TabIndex = 19;
        btnCancel.Text = "Cancel";
        // 
        // btnSave
        // 
        btnSave.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
        btnSave.Location = new Point(804, 556);
        btnSave.Name = "btnSave";
        btnSave.Size = new Size(124, 32);
        btnSave.TabIndex = 20;
        btnSave.Text = "Save";
        btnSave.Click += btnSave_Click;
        // 
        // EventForm
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(944, 604);
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Event";
        BackColor = Color.White;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        CancelButton = btnCancel;
        Controls.Add(lblName);
        Controls.Add(txtName);
        Controls.Add(lblDate);
        Controls.Add(dtpDate);
        Controls.Add(chkTime);
        Controls.Add(dtpTime);
        Controls.Add(lblVenue);
        Controls.Add(txtVenue);
        Controls.Add(lblFee);
        Controls.Add(numFee);
        Controls.Add(chkDue);
        Controls.Add(dtpDue);
        Controls.Add(lblOrganizer);
        Controls.Add(txtOrganizer);
        Controls.Add(lblNotes);
        Controls.Add(txtNotes);
        Controls.Add(lblPick);
        Controls.Add(picker);
        Controls.Add(lblError);
        Controls.Add(btnCancel);
        Controls.Add(btnSave);
        Name = "EventForm";
        ((System.ComponentModel.ISupportInitialize)numFee).EndInit();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Label lblName;
    private TextBox txtName;
    private Label lblDate;
    private DateTimePicker dtpDate;
    private CheckBox chkTime;
    private DateTimePicker dtpTime;
    private Label lblVenue;
    private TextBox txtVenue;
    private Label lblFee;
    private NumericUpDown numFee;
    private CheckBox chkDue;
    private DateTimePicker dtpDue;
    private Label lblOrganizer;
    private TextBox txtOrganizer;
    private Label lblNotes;
    private TextBox txtNotes;
    private Label lblPick;
    private UI.AthletePicker picker;
    private Label lblError;
    private Button btnCancel;
    private Button btnSave;
}
