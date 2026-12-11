namespace NTA_CRMS.Dialogs;

partial class CampaignForm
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
        lblGoal = new Label();
        cboGoal = new ComboBox();
        lblBasis = new Label();
        txtBasis = new TextBox();
        lblStart = new Label();
        dtpStart = new DateTimePicker();
        lblEnd = new Label();
        dtpEnd = new DateTimePicker();
        lblMeasure = new Label();
        numMeasure = new NumericUpDown();
        lblPromo = new Label();
        cboPromo = new ComboBox();
        chkHoldOut = new CheckBox();
        lblSubject = new Label();
        txtSubject = new TextBox();
        lblBody = new Label();
        txtBody = new TextBox();
        lblWho = new Label();
        lblError = new Label();
        btnCancel = new Button();
        btnSave = new Button();
        ((System.ComponentModel.ISupportInitialize)numMeasure).BeginInit();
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
        txtName.Location = new Point(16, 34);
        txtName.MaxLength = 150;
        txtName.Name = "txtName";
        txtName.Size = new Size(330, 23);
        txtName.TabIndex = 1;
        //
        // lblGoal
        //
        lblGoal.AutoSize = true;
        lblGoal.Location = new Point(362, 14);
        lblGoal.Name = "lblGoal";
        lblGoal.TabIndex = 2;
        lblGoal.Text = "Goal (what counts as success)";
        //
        // cboGoal
        //
        cboGoal.DropDownStyle = ComboBoxStyle.DropDownList;
        cboGoal.Enabled = false;
        cboGoal.Location = new Point(362, 34);
        cboGoal.Name = "cboGoal";
        cboGoal.Size = new Size(330, 23);
        cboGoal.TabIndex = 3;
        //
        // lblBasis
        //
        lblBasis.AutoSize = true;
        lblBasis.Location = new Point(16, 66);
        lblBasis.Name = "lblBasis";
        lblBasis.TabIndex = 4;
        lblBasis.Text = "Based on (the evidence, kept with the campaign)";
        //
        // txtBasis
        //
        txtBasis.Location = new Point(16, 86);
        txtBasis.Multiline = true;
        txtBasis.Name = "txtBasis";
        txtBasis.ReadOnly = true;
        txtBasis.ScrollBars = ScrollBars.Vertical;
        txtBasis.Size = new Size(676, 60);
        txtBasis.TabIndex = 5;
        //
        // lblStart
        //
        lblStart.AutoSize = true;
        lblStart.Location = new Point(16, 156);
        lblStart.Name = "lblStart";
        lblStart.TabIndex = 6;
        lblStart.Text = "Starts";
        //
        // dtpStart
        //
        dtpStart.Format = DateTimePickerFormat.Short;
        dtpStart.Location = new Point(16, 176);
        dtpStart.Name = "dtpStart";
        dtpStart.Size = new Size(120, 23);
        dtpStart.TabIndex = 7;
        //
        // lblEnd
        //
        lblEnd.AutoSize = true;
        lblEnd.Location = new Point(150, 156);
        lblEnd.Name = "lblEnd";
        lblEnd.TabIndex = 8;
        lblEnd.Text = "Ends";
        //
        // dtpEnd
        //
        dtpEnd.Format = DateTimePickerFormat.Short;
        dtpEnd.Location = new Point(150, 176);
        dtpEnd.Name = "dtpEnd";
        dtpEnd.Size = new Size(120, 23);
        dtpEnd.TabIndex = 9;
        //
        // lblMeasure
        //
        lblMeasure.AutoSize = true;
        lblMeasure.Location = new Point(284, 156);
        lblMeasure.Name = "lblMeasure";
        lblMeasure.TabIndex = 10;
        lblMeasure.Text = "Measure for (days)";
        //
        // numMeasure
        //
        numMeasure.Location = new Point(284, 176);
        numMeasure.Maximum = new decimal(120);
        numMeasure.Minimum = new decimal(7);
        numMeasure.Name = "numMeasure";
        numMeasure.Size = new Size(100, 23);
        numMeasure.TabIndex = 11;
        numMeasure.Value = new decimal(30);
        //
        // lblPromo
        //
        lblPromo.AutoSize = true;
        lblPromo.Location = new Point(400, 156);
        lblPromo.Name = "lblPromo";
        lblPromo.TabIndex = 12;
        lblPromo.Text = "Offer (a promo from the Catalog)";
        //
        // cboPromo
        //
        cboPromo.DropDownStyle = ComboBoxStyle.DropDownList;
        cboPromo.Location = new Point(400, 176);
        cboPromo.Name = "cboPromo";
        cboPromo.Size = new Size(292, 23);
        cboPromo.TabIndex = 13;
        //
        // chkHoldOut
        //
        chkHoldOut.AutoSize = true;
        chkHoldOut.Location = new Point(16, 212);
        chkHoldOut.Name = "chkHoldOut";
        chkHoldOut.TabIndex = 14;
        chkHoldOut.Text = "Hold back a random 20% (no email) to compare with";
        //
        // lblSubject
        //
        lblSubject.AutoSize = true;
        lblSubject.Location = new Point(16, 244);
        lblSubject.Name = "lblSubject";
        lblSubject.TabIndex = 15;
        lblSubject.Text = "Email subject *";
        //
        // txtSubject
        //
        txtSubject.Location = new Point(16, 264);
        txtSubject.MaxLength = 300;
        txtSubject.Name = "txtSubject";
        txtSubject.Size = new Size(676, 23);
        txtSubject.TabIndex = 16;
        //
        // lblBody
        //
        lblBody.AutoSize = true;
        lblBody.Location = new Point(16, 296);
        lblBody.Name = "lblBody";
        lblBody.TabIndex = 17;
        lblBody.Text = "Email text * ({Recipient}, {ClubName}, {PromoName} and {PromoLine} are filled in for each person)";
        //
        // txtBody
        //
        txtBody.AcceptsReturn = true;
        txtBody.Location = new Point(16, 316);
        txtBody.MaxLength = 4000;
        txtBody.Multiline = true;
        txtBody.Name = "txtBody";
        txtBody.ScrollBars = ScrollBars.Vertical;
        txtBody.Size = new Size(676, 160);
        txtBody.TabIndex = 18;
        //
        // lblWho
        //
        lblWho.Location = new Point(16, 484);
        lblWho.Name = "lblWho";
        lblWho.Size = new Size(676, 58);
        lblWho.TabIndex = 19;
        lblWho.Text = "";
        //
        // lblError
        //
        lblError.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        lblError.Location = new Point(16, 546);
        lblError.Name = "lblError";
        lblError.Size = new Size(470, 44);
        lblError.TabIndex = 20;
        lblError.Text = "";
        //
        // btnCancel
        //
        btnCancel.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
        btnCancel.DialogResult = DialogResult.Cancel;
        btnCancel.Location = new Point(494, 554);
        btnCancel.Name = "btnCancel";
        btnCancel.Size = new Size(90, 32);
        btnCancel.TabIndex = 21;
        btnCancel.Text = "Cancel";
        //
        // btnSave
        //
        btnSave.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
        btnSave.Location = new Point(592, 554);
        btnSave.Name = "btnSave";
        btnSave.Size = new Size(100, 32);
        btnSave.TabIndex = 22;
        btnSave.Text = "Create";
        btnSave.Click += btnSave_Click;
        //
        // CampaignForm
        //
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        BackColor = Color.White;
        CancelButton = btnCancel;
        ClientSize = new Size(708, 602);
        Controls.Add(lblName);
        Controls.Add(txtName);
        Controls.Add(lblGoal);
        Controls.Add(cboGoal);
        Controls.Add(lblBasis);
        Controls.Add(txtBasis);
        Controls.Add(lblStart);
        Controls.Add(dtpStart);
        Controls.Add(lblEnd);
        Controls.Add(dtpEnd);
        Controls.Add(lblMeasure);
        Controls.Add(numMeasure);
        Controls.Add(lblPromo);
        Controls.Add(cboPromo);
        Controls.Add(chkHoldOut);
        Controls.Add(lblSubject);
        Controls.Add(txtSubject);
        Controls.Add(lblBody);
        Controls.Add(txtBody);
        Controls.Add(lblWho);
        Controls.Add(lblError);
        Controls.Add(btnCancel);
        Controls.Add(btnSave);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "CampaignForm";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "New campaign";
        ((System.ComponentModel.ISupportInitialize)numMeasure).EndInit();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Label lblName;
    private TextBox txtName;
    private Label lblGoal;
    private ComboBox cboGoal;
    private Label lblBasis;
    private TextBox txtBasis;
    private Label lblStart;
    private DateTimePicker dtpStart;
    private Label lblEnd;
    private DateTimePicker dtpEnd;
    private Label lblMeasure;
    private NumericUpDown numMeasure;
    private Label lblPromo;
    private ComboBox cboPromo;
    private CheckBox chkHoldOut;
    private Label lblSubject;
    private TextBox txtSubject;
    private Label lblBody;
    private TextBox txtBody;
    private Label lblWho;
    private Label lblError;
    private Button btnCancel;
    private Button btnSave;
}
