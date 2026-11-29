namespace NTA_CRMS.Dialogs;

partial class AthleteEditForm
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
        grpPersonal = new GroupBox();
        lblFirst = new Label();
        txtFirst = new TextBox();
        lblLast = new Label();
        txtLast = new TextBox();
        lblGender = new Label();
        cboGender = new ComboBox();
        lblBirthdate = new Label();
        dtpBirthdate = new DateTimePicker();
        lblAge = new Label();
        txtAge = new TextBox();
        lblAgeCategory = new Label();
        txtAgeCategory = new TextBox();
        lblWeight = new Label();
        numWeight = new NumericUpDown();
        lblWeightCategory = new Label();
        txtWeightCategory = new TextBox();
        lblSpecialization = new Label();
        cboSpecialization = new ComboBox();
        lblContact = new Label();
        txtContact = new TextBox();
        lblEmail = new Label();
        txtEmail = new TextBox();
        lblAddress = new Label();
        txtAddress = new TextBox();
        lblEmergency = new Label();
        txtEmergency = new TextBox();
        chkEmailOptIn = new CheckBox();
        grpGuardian = new GroupBox();
        lblGuardianName = new Label();
        txtGuardianName = new TextBox();
        lblGuardianContact = new Label();
        txtGuardianContact = new TextBox();
        grpMembership = new GroupBox();
        lblBelt = new Label();
        cboBelt = new ComboBox();
        lblPlan = new Label();
        cboPlan = new ComboBox();
        lblEnrollment = new Label();
        dtpEnrollment = new DateTimePicker();
        lblStart = new Label();
        dtpStart = new DateTimePicker();
        lblExpiry = new Label();
        txtExpiry = new TextBox();
        lblMembershipStatus = new Label();
        txtMembershipStatus = new TextBox();
        grpPayment = new GroupBox();
        chkPayLater = new CheckBox();
        lblDiscount = new Label();
        cboDiscount = new ComboBox();
        lblAmountDue = new Label();
        txtAmountDue = new TextBox();
        lblMethod = new Label();
        cboMethod = new ComboBox();
        lblTendered = new Label();
        numTendered = new NumericUpDown();
        lblChange = new Label();
        txtChange = new TextBox();
        lblReceived = new Label();
        dtpReceived = new DateTimePicker();
        lblPriceBreakdown = new Label();
        lblPaymentProblem = new Label();
        lblMode = new Label();
        btnCancel = new Button();
        btnSave = new Button();
        ((System.ComponentModel.ISupportInitialize)numWeight).BeginInit();
        ((System.ComponentModel.ISupportInitialize)numTendered).BeginInit();
        grpPersonal.SuspendLayout();
        grpGuardian.SuspendLayout();
        grpMembership.SuspendLayout();
        grpPayment.SuspendLayout();
        SuspendLayout();
        // 
        // grpPersonal
        // 
        grpPersonal.Controls.Add(lblFirst);
        grpPersonal.Controls.Add(txtFirst);
        grpPersonal.Controls.Add(lblLast);
        grpPersonal.Controls.Add(txtLast);
        grpPersonal.Controls.Add(lblGender);
        grpPersonal.Controls.Add(cboGender);
        grpPersonal.Controls.Add(lblBirthdate);
        grpPersonal.Controls.Add(dtpBirthdate);
        grpPersonal.Controls.Add(lblAge);
        grpPersonal.Controls.Add(txtAge);
        grpPersonal.Controls.Add(lblAgeCategory);
        grpPersonal.Controls.Add(txtAgeCategory);
        grpPersonal.Controls.Add(lblWeight);
        grpPersonal.Controls.Add(numWeight);
        grpPersonal.Controls.Add(lblWeightCategory);
        grpPersonal.Controls.Add(txtWeightCategory);
        grpPersonal.Controls.Add(lblSpecialization);
        grpPersonal.Controls.Add(cboSpecialization);
        grpPersonal.Controls.Add(lblContact);
        grpPersonal.Controls.Add(txtContact);
        grpPersonal.Controls.Add(lblEmail);
        grpPersonal.Controls.Add(txtEmail);
        grpPersonal.Controls.Add(lblAddress);
        grpPersonal.Controls.Add(txtAddress);
        grpPersonal.Controls.Add(lblEmergency);
        grpPersonal.Controls.Add(txtEmergency);
        grpPersonal.Controls.Add(chkEmailOptIn);
        grpPersonal.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        grpPersonal.Location = new Point(12, 10);
        grpPersonal.Name = "grpPersonal";
        grpPersonal.Size = new Size(560, 306);
        grpPersonal.TabIndex = 0;
        grpPersonal.Text = "Athlete details";
        // 
        // lblFirst
        // 
        lblFirst.AutoSize = true;
        lblFirst.Font = new Font("Segoe UI", 9F);
        lblFirst.Location = new Point(16, 24);
        lblFirst.Name = "lblFirst";
        lblFirst.TabIndex = 0;
        lblFirst.Text = "First Name *";
        // 
        // txtFirst
        // 
        txtFirst.Font = new Font("Segoe UI", 9F);
        txtFirst.Location = new Point(16, 42);
        txtFirst.Name = "txtFirst";
        txtFirst.Size = new Size(170, 23);
        txtFirst.TabIndex = 1;
        // 
        // lblLast
        // 
        lblLast.AutoSize = true;
        lblLast.Font = new Font("Segoe UI", 9F);
        lblLast.Location = new Point(196, 24);
        lblLast.Name = "lblLast";
        lblLast.TabIndex = 2;
        lblLast.Text = "Last Name *";
        // 
        // txtLast
        // 
        txtLast.Font = new Font("Segoe UI", 9F);
        txtLast.Location = new Point(196, 42);
        txtLast.Name = "txtLast";
        txtLast.Size = new Size(170, 23);
        txtLast.TabIndex = 3;
        // 
        // lblGender
        // 
        lblGender.AutoSize = true;
        lblGender.Font = new Font("Segoe UI", 9F);
        lblGender.Location = new Point(376, 24);
        lblGender.Name = "lblGender";
        lblGender.TabIndex = 4;
        lblGender.Text = "Gender *";
        // 
        // cboGender
        // 
        cboGender.DropDownStyle = ComboBoxStyle.DropDownList;
        cboGender.Font = new Font("Segoe UI", 9F);
        cboGender.Location = new Point(376, 42);
        cboGender.Name = "cboGender";
        cboGender.Size = new Size(170, 23);
        cboGender.TabIndex = 5;
        // 
        // lblBirthdate
        // 
        lblBirthdate.AutoSize = true;
        lblBirthdate.Font = new Font("Segoe UI", 9F);
        lblBirthdate.Location = new Point(16, 76);
        lblBirthdate.Name = "lblBirthdate";
        lblBirthdate.TabIndex = 6;
        lblBirthdate.Text = "Birthdate *";
        // 
        // dtpBirthdate
        // 
        dtpBirthdate.Format = DateTimePickerFormat.Short;
        dtpBirthdate.ShowCheckBox = true;
        dtpBirthdate.Checked = false;
        dtpBirthdate.Font = new Font("Segoe UI", 9F);
        dtpBirthdate.Location = new Point(16, 94);
        dtpBirthdate.Name = "dtpBirthdate";
        dtpBirthdate.Size = new Size(170, 23);
        dtpBirthdate.TabIndex = 7;
        dtpBirthdate.ValueChanged += AnyField_Changed;
        // 
        // lblAge
        // 
        lblAge.AutoSize = true;
        lblAge.Font = new Font("Segoe UI", 9F);
        lblAge.Location = new Point(196, 76);
        lblAge.Name = "lblAge";
        lblAge.TabIndex = 8;
        lblAge.Text = "Age (computed)";
        // 
        // txtAge
        // 
        txtAge.ReadOnly = true;
        txtAge.TabStop = false;
        txtAge.BackColor = Color.FromArgb(244, 246, 246);
        txtAge.Font = new Font("Segoe UI", 9F);
        txtAge.Location = new Point(196, 94);
        txtAge.Name = "txtAge";
        txtAge.Size = new Size(170, 23);
        txtAge.TabIndex = 9;
        // 
        // lblAgeCategory
        // 
        lblAgeCategory.AutoSize = true;
        lblAgeCategory.Font = new Font("Segoe UI", 9F);
        lblAgeCategory.Location = new Point(376, 76);
        lblAgeCategory.Name = "lblAgeCategory";
        lblAgeCategory.TabIndex = 10;
        lblAgeCategory.Text = "Age Category (derived)";
        // 
        // txtAgeCategory
        // 
        txtAgeCategory.ReadOnly = true;
        txtAgeCategory.TabStop = false;
        txtAgeCategory.BackColor = Color.FromArgb(244, 246, 246);
        txtAgeCategory.Font = new Font("Segoe UI", 9F);
        txtAgeCategory.Location = new Point(376, 94);
        txtAgeCategory.Name = "txtAgeCategory";
        txtAgeCategory.Size = new Size(170, 23);
        txtAgeCategory.TabIndex = 11;
        // 
        // lblWeight
        // 
        lblWeight.AutoSize = true;
        lblWeight.Font = new Font("Segoe UI", 9F);
        lblWeight.Location = new Point(16, 128);
        lblWeight.Name = "lblWeight";
        lblWeight.TabIndex = 12;
        lblWeight.Text = "Weight (kg) *";
        // 
        // numWeight
        // 
        numWeight.DecimalPlaces = 2;
        numWeight.ThousandsSeparator = true;
        numWeight.Maximum = new decimal(new int[] { 300, 0, 0, 0 });
        numWeight.Increment = new decimal(new int[] { 5, 0, 0, 65536 });
        numWeight.Font = new Font("Segoe UI", 9F);
        numWeight.Location = new Point(16, 146);
        numWeight.Name = "numWeight";
        numWeight.Size = new Size(170, 23);
        numWeight.TabIndex = 13;
        numWeight.ValueChanged += AnyField_Changed;
        // 
        // lblWeightCategory
        // 
        lblWeightCategory.AutoSize = true;
        lblWeightCategory.Font = new Font("Segoe UI", 9F);
        lblWeightCategory.Location = new Point(196, 128);
        lblWeightCategory.Name = "lblWeightCategory";
        lblWeightCategory.TabIndex = 14;
        lblWeightCategory.Text = "Weight Category (derived)";
        // 
        // txtWeightCategory
        // 
        txtWeightCategory.ReadOnly = true;
        txtWeightCategory.TabStop = false;
        txtWeightCategory.BackColor = Color.FromArgb(244, 246, 246);
        txtWeightCategory.Font = new Font("Segoe UI", 9F);
        txtWeightCategory.Location = new Point(196, 146);
        txtWeightCategory.Name = "txtWeightCategory";
        txtWeightCategory.Size = new Size(170, 23);
        txtWeightCategory.TabIndex = 15;
        // 
        // lblSpecialization
        // 
        lblSpecialization.AutoSize = true;
        lblSpecialization.Font = new Font("Segoe UI", 9F);
        lblSpecialization.Location = new Point(376, 128);
        lblSpecialization.Name = "lblSpecialization";
        lblSpecialization.TabIndex = 16;
        lblSpecialization.Text = "Specialization *";
        // 
        // cboSpecialization
        // 
        cboSpecialization.DropDownStyle = ComboBoxStyle.DropDownList;
        cboSpecialization.Font = new Font("Segoe UI", 9F);
        cboSpecialization.Location = new Point(376, 146);
        cboSpecialization.Name = "cboSpecialization";
        cboSpecialization.Size = new Size(170, 23);
        cboSpecialization.TabIndex = 17;
        // 
        // lblContact
        // 
        lblContact.AutoSize = true;
        lblContact.Font = new Font("Segoe UI", 9F);
        lblContact.Location = new Point(16, 180);
        lblContact.Name = "lblContact";
        lblContact.TabIndex = 18;
        lblContact.Text = "Contact Number";
        // 
        // txtContact
        // 
        txtContact.Font = new Font("Segoe UI", 9F);
        txtContact.Location = new Point(16, 198);
        txtContact.Name = "txtContact";
        txtContact.Size = new Size(170, 23);
        txtContact.TabIndex = 19;
        // 
        // lblEmail
        // 
        lblEmail.AutoSize = true;
        lblEmail.Font = new Font("Segoe UI", 9F);
        lblEmail.Location = new Point(196, 180);
        lblEmail.Name = "lblEmail";
        lblEmail.TabIndex = 20;
        lblEmail.Text = "Email";
        // 
        // txtEmail
        // 
        txtEmail.Font = new Font("Segoe UI", 9F);
        txtEmail.Location = new Point(196, 198);
        txtEmail.Name = "txtEmail";
        txtEmail.Size = new Size(350, 23);
        txtEmail.TabIndex = 21;
        // 
        // lblAddress
        // 
        lblAddress.AutoSize = true;
        lblAddress.Font = new Font("Segoe UI", 9F);
        lblAddress.Location = new Point(16, 232);
        lblAddress.Name = "lblAddress";
        lblAddress.TabIndex = 22;
        lblAddress.Text = "Address";
        // 
        // txtAddress
        // 
        txtAddress.Font = new Font("Segoe UI", 9F);
        txtAddress.Location = new Point(16, 250);
        txtAddress.Name = "txtAddress";
        txtAddress.Size = new Size(350, 23);
        txtAddress.TabIndex = 23;
        // 
        // lblEmergency
        // 
        lblEmergency.AutoSize = true;
        lblEmergency.Font = new Font("Segoe UI", 9F);
        lblEmergency.Location = new Point(376, 232);
        lblEmergency.Name = "lblEmergency";
        lblEmergency.TabIndex = 24;
        lblEmergency.Text = "Emergency Contact *";
        // 
        // txtEmergency
        // 
        txtEmergency.Font = new Font("Segoe UI", 9F);
        txtEmergency.Location = new Point(376, 250);
        txtEmergency.Name = "txtEmergency";
        txtEmergency.Size = new Size(170, 23);
        txtEmergency.TabIndex = 25;
        // 
        // chkEmailOptIn
        // 
        chkEmailOptIn.AutoSize = true;
        chkEmailOptIn.Font = new Font("Segoe UI", 9F);
        chkEmailOptIn.Location = new Point(16, 280);
        chkEmailOptIn.Name = "chkEmailOptIn";
        chkEmailOptIn.TabIndex = 26;
        chkEmailOptIn.Text = "Email opt-in (explicit consent; unchecked by default)";
        // 
        // grpGuardian
        // 
        grpGuardian.Controls.Add(lblGuardianName);
        grpGuardian.Controls.Add(txtGuardianName);
        grpGuardian.Controls.Add(lblGuardianContact);
        grpGuardian.Controls.Add(txtGuardianContact);
        grpGuardian.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        grpGuardian.Location = new Point(12, 322);
        grpGuardian.Name = "grpGuardian";
        grpGuardian.Size = new Size(560, 76);
        grpGuardian.TabIndex = 1;
        grpGuardian.Text = "Guardian";
        // 
        // lblGuardianName
        // 
        lblGuardianName.AutoSize = true;
        lblGuardianName.Font = new Font("Segoe UI", 9F);
        lblGuardianName.Location = new Point(16, 22);
        lblGuardianName.Name = "lblGuardianName";
        lblGuardianName.TabIndex = 0;
        lblGuardianName.Text = "Guardian Name *";
        // 
        // txtGuardianName
        // 
        txtGuardianName.Font = new Font("Segoe UI", 9F);
        txtGuardianName.Location = new Point(16, 40);
        txtGuardianName.Name = "txtGuardianName";
        txtGuardianName.Size = new Size(350, 23);
        txtGuardianName.TabIndex = 1;
        // 
        // lblGuardianContact
        // 
        lblGuardianContact.AutoSize = true;
        lblGuardianContact.Font = new Font("Segoe UI", 9F);
        lblGuardianContact.Location = new Point(376, 22);
        lblGuardianContact.Name = "lblGuardianContact";
        lblGuardianContact.TabIndex = 2;
        lblGuardianContact.Text = "Guardian Contact *";
        // 
        // txtGuardianContact
        // 
        txtGuardianContact.Font = new Font("Segoe UI", 9F);
        txtGuardianContact.Location = new Point(376, 40);
        txtGuardianContact.Name = "txtGuardianContact";
        txtGuardianContact.Size = new Size(170, 23);
        txtGuardianContact.TabIndex = 3;
        // 
        // grpMembership
        // 
        grpMembership.Controls.Add(lblBelt);
        grpMembership.Controls.Add(cboBelt);
        grpMembership.Controls.Add(lblPlan);
        grpMembership.Controls.Add(cboPlan);
        grpMembership.Controls.Add(lblEnrollment);
        grpMembership.Controls.Add(dtpEnrollment);
        grpMembership.Controls.Add(lblStart);
        grpMembership.Controls.Add(dtpStart);
        grpMembership.Controls.Add(lblExpiry);
        grpMembership.Controls.Add(txtExpiry);
        grpMembership.Controls.Add(lblMembershipStatus);
        grpMembership.Controls.Add(txtMembershipStatus);
        grpMembership.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        grpMembership.Location = new Point(584, 10);
        grpMembership.Name = "grpMembership";
        grpMembership.Size = new Size(404, 186);
        grpMembership.TabIndex = 2;
        grpMembership.Text = "Belt && membership";
        // 
        // lblBelt
        // 
        lblBelt.AutoSize = true;
        lblBelt.Font = new Font("Segoe UI", 9F);
        lblBelt.Location = new Point(16, 24);
        lblBelt.Name = "lblBelt";
        lblBelt.TabIndex = 0;
        lblBelt.Text = "Belt Rank *";
        // 
        // cboBelt
        // 
        cboBelt.DropDownStyle = ComboBoxStyle.DropDownList;
        cboBelt.Font = new Font("Segoe UI", 9F);
        cboBelt.Location = new Point(16, 42);
        cboBelt.Name = "cboBelt";
        cboBelt.Size = new Size(180, 23);
        cboBelt.TabIndex = 1;
        // 
        // lblPlan
        // 
        lblPlan.AutoSize = true;
        lblPlan.Font = new Font("Segoe UI", 9F);
        lblPlan.Location = new Point(206, 24);
        lblPlan.Name = "lblPlan";
        lblPlan.TabIndex = 2;
        lblPlan.Text = "Membership Plan *";
        // 
        // cboPlan
        // 
        cboPlan.DropDownStyle = ComboBoxStyle.DropDownList;
        cboPlan.Font = new Font("Segoe UI", 9F);
        cboPlan.Location = new Point(206, 42);
        cboPlan.Name = "cboPlan";
        cboPlan.Size = new Size(180, 23);
        cboPlan.TabIndex = 3;
        cboPlan.SelectedIndexChanged += AnyField_Changed;
        // 
        // lblEnrollment
        // 
        lblEnrollment.AutoSize = true;
        lblEnrollment.Font = new Font("Segoe UI", 9F);
        lblEnrollment.Location = new Point(16, 76);
        lblEnrollment.Name = "lblEnrollment";
        lblEnrollment.TabIndex = 4;
        lblEnrollment.Text = "Enrollment Date *";
        // 
        // dtpEnrollment
        // 
        dtpEnrollment.Format = DateTimePickerFormat.Short;
        dtpEnrollment.Font = new Font("Segoe UI", 9F);
        dtpEnrollment.Location = new Point(16, 94);
        dtpEnrollment.Name = "dtpEnrollment";
        dtpEnrollment.Size = new Size(180, 23);
        dtpEnrollment.TabIndex = 5;
        dtpEnrollment.ValueChanged += dtpEnrollment_ValueChanged;
        // 
        // lblStart
        // 
        lblStart.AutoSize = true;
        lblStart.Font = new Font("Segoe UI", 9F);
        lblStart.Location = new Point(206, 76);
        lblStart.Name = "lblStart";
        lblStart.TabIndex = 6;
        lblStart.Text = "Membership Start *";
        // 
        // dtpStart
        // 
        dtpStart.Format = DateTimePickerFormat.Short;
        dtpStart.Font = new Font("Segoe UI", 9F);
        dtpStart.Location = new Point(206, 94);
        dtpStart.Name = "dtpStart";
        dtpStart.Size = new Size(180, 23);
        dtpStart.TabIndex = 7;
        dtpStart.ValueChanged += AnyField_Changed;
        // 
        // lblExpiry
        // 
        lblExpiry.AutoSize = true;
        lblExpiry.Font = new Font("Segoe UI", 9F);
        lblExpiry.Location = new Point(16, 128);
        lblExpiry.Name = "lblExpiry";
        lblExpiry.TabIndex = 8;
        lblExpiry.Text = "Expiry (start + plan)";
        // 
        // txtExpiry
        // 
        txtExpiry.ReadOnly = true;
        txtExpiry.TabStop = false;
        txtExpiry.BackColor = Color.FromArgb(244, 246, 246);
        txtExpiry.Font = new Font("Segoe UI", 9F);
        txtExpiry.Location = new Point(16, 146);
        txtExpiry.Name = "txtExpiry";
        txtExpiry.Size = new Size(180, 23);
        txtExpiry.TabIndex = 9;
        // 
        // lblMembershipStatus
        // 
        lblMembershipStatus.AutoSize = true;
        lblMembershipStatus.Font = new Font("Segoe UI", 9F);
        lblMembershipStatus.Location = new Point(206, 128);
        lblMembershipStatus.Name = "lblMembershipStatus";
        lblMembershipStatus.TabIndex = 10;
        lblMembershipStatus.Text = "Membership Status";
        // 
        // txtMembershipStatus
        // 
        txtMembershipStatus.ReadOnly = true;
        txtMembershipStatus.TabStop = false;
        txtMembershipStatus.BackColor = Color.FromArgb(244, 246, 246);
        txtMembershipStatus.Font = new Font("Segoe UI", 9F);
        txtMembershipStatus.Location = new Point(206, 146);
        txtMembershipStatus.Name = "txtMembershipStatus";
        txtMembershipStatus.Size = new Size(180, 23);
        txtMembershipStatus.TabIndex = 11;
        // 
        // grpPayment
        // 
        grpPayment.Controls.Add(chkPayLater);
        grpPayment.Controls.Add(lblDiscount);
        grpPayment.Controls.Add(cboDiscount);
        grpPayment.Controls.Add(lblAmountDue);
        grpPayment.Controls.Add(txtAmountDue);
        grpPayment.Controls.Add(lblMethod);
        grpPayment.Controls.Add(cboMethod);
        grpPayment.Controls.Add(lblTendered);
        grpPayment.Controls.Add(numTendered);
        grpPayment.Controls.Add(lblChange);
        grpPayment.Controls.Add(txtChange);
        grpPayment.Controls.Add(lblReceived);
        grpPayment.Controls.Add(dtpReceived);
        grpPayment.Controls.Add(lblPriceBreakdown);
        grpPayment.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        grpPayment.Location = new Point(584, 202);
        grpPayment.Name = "grpPayment";
        grpPayment.Size = new Size(404, 268);
        grpPayment.TabIndex = 3;
        grpPayment.Text = "Membership payment";
        // 
        // chkPayLater
        // 
        chkPayLater.AutoSize = true;
        chkPayLater.Font = new Font("Segoe UI", 9F);
        chkPayLater.Location = new Point(16, 22);
        chkPayLater.Name = "chkPayLater";
        chkPayLater.TabIndex = 0;
        chkPayLater.Text = "Collect payment later (adds an unpaid charge due on the start date)";
        chkPayLater.CheckedChanged += AnyField_Changed;
        // 
        // lblDiscount
        // 
        lblDiscount.AutoSize = true;
        lblDiscount.Font = new Font("Segoe UI", 9F);
        lblDiscount.Location = new Point(16, 48);
        lblDiscount.Name = "lblDiscount";
        lblDiscount.TabIndex = 1;
        lblDiscount.Text = "Discount";
        // 
        // cboDiscount
        // 
        cboDiscount.DropDownStyle = ComboBoxStyle.DropDownList;
        cboDiscount.Font = new Font("Segoe UI", 9F);
        cboDiscount.Location = new Point(16, 66);
        cboDiscount.Name = "cboDiscount";
        cboDiscount.Size = new Size(372, 23);
        cboDiscount.TabIndex = 2;
        cboDiscount.SelectedIndexChanged += AnyField_Changed;
        // 
        // lblAmountDue
        // 
        lblAmountDue.AutoSize = true;
        lblAmountDue.Font = new Font("Segoe UI", 9F);
        lblAmountDue.Location = new Point(16, 98);
        lblAmountDue.Name = "lblAmountDue";
        lblAmountDue.TabIndex = 3;
        lblAmountDue.Text = "Amount Due";
        // 
        // txtAmountDue
        // 
        txtAmountDue.ReadOnly = true;
        txtAmountDue.TabStop = false;
        txtAmountDue.BackColor = Color.FromArgb(244, 246, 246);
        txtAmountDue.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        txtAmountDue.Location = new Point(16, 116);
        txtAmountDue.Name = "txtAmountDue";
        txtAmountDue.Size = new Size(180, 23);
        txtAmountDue.TabIndex = 4;
        // 
        // lblMethod
        // 
        lblMethod.AutoSize = true;
        lblMethod.Font = new Font("Segoe UI", 9F);
        lblMethod.Location = new Point(206, 98);
        lblMethod.Name = "lblMethod";
        lblMethod.TabIndex = 5;
        lblMethod.Text = "Payment Type *";
        // 
        // cboMethod
        // 
        cboMethod.DropDownStyle = ComboBoxStyle.DropDownList;
        cboMethod.Font = new Font("Segoe UI", 9F);
        cboMethod.Location = new Point(206, 116);
        cboMethod.Name = "cboMethod";
        cboMethod.Size = new Size(180, 23);
        cboMethod.TabIndex = 6;
        // 
        // lblTendered
        // 
        lblTendered.AutoSize = true;
        lblTendered.Font = new Font("Segoe UI", 9F);
        lblTendered.Location = new Point(16, 148);
        lblTendered.Name = "lblTendered";
        lblTendered.TabIndex = 7;
        lblTendered.Text = "Amount Tendered *";
        // 
        // numTendered
        // 
        numTendered.DecimalPlaces = 2;
        numTendered.ThousandsSeparator = true;
        numTendered.Maximum = new decimal(new int[] { 1000000, 0, 0, 0 });
        numTendered.Font = new Font("Segoe UI", 9F);
        numTendered.Location = new Point(16, 166);
        numTendered.Name = "numTendered";
        numTendered.Size = new Size(180, 23);
        numTendered.TabIndex = 8;
        numTendered.ValueChanged += AnyField_Changed;
        numTendered.KeyUp += numTendered_KeyUp;
        // 
        // lblChange
        // 
        lblChange.AutoSize = true;
        lblChange.Font = new Font("Segoe UI", 9F);
        lblChange.Location = new Point(206, 148);
        lblChange.Name = "lblChange";
        lblChange.TabIndex = 9;
        lblChange.Text = "Computed Change";
        // 
        // txtChange
        // 
        txtChange.ReadOnly = true;
        txtChange.TabStop = false;
        txtChange.BackColor = Color.FromArgb(244, 246, 246);
        txtChange.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        txtChange.Location = new Point(206, 166);
        txtChange.Name = "txtChange";
        txtChange.Size = new Size(180, 23);
        txtChange.TabIndex = 10;
        // 
        // lblReceived
        // 
        lblReceived.AutoSize = true;
        lblReceived.Font = new Font("Segoe UI", 9F);
        lblReceived.Location = new Point(16, 198);
        lblReceived.Name = "lblReceived";
        lblReceived.TabIndex = 11;
        lblReceived.Text = "Received At *";
        // 
        // dtpReceived
        // 
        dtpReceived.Format = DateTimePickerFormat.Short;
        dtpReceived.Font = new Font("Segoe UI", 9F);
        dtpReceived.Location = new Point(16, 216);
        dtpReceived.Name = "dtpReceived";
        dtpReceived.Size = new Size(180, 23);
        dtpReceived.TabIndex = 12;
        // 
        // lblPriceBreakdown
        // 
        lblPriceBreakdown.ForeColor = Color.FromArgb(98, 112, 120);
        lblPriceBreakdown.Font = new Font("Segoe UI", 9F);
        lblPriceBreakdown.Location = new Point(206, 198);
        lblPriceBreakdown.Name = "lblPriceBreakdown";
        lblPriceBreakdown.Size = new Size(180, 46);
        lblPriceBreakdown.TabIndex = 13;
        lblPriceBreakdown.Text = "";
        // 
        // lblPaymentProblem
        // 
        lblPaymentProblem.Location = new Point(584, 474);
        lblPaymentProblem.Name = "lblPaymentProblem";
        lblPaymentProblem.Size = new Size(404, 34);
        lblPaymentProblem.TabIndex = 4;
        lblPaymentProblem.Text = "";
        // 
        // lblMode
        // 
        lblMode.ForeColor = Color.FromArgb(98, 112, 120);
        lblMode.Location = new Point(12, 406);
        lblMode.Name = "lblMode";
        lblMode.Size = new Size(560, 60);
        lblMode.TabIndex = 5;
        lblMode.Text = "";
        // 
        // btnCancel
        // 
        btnCancel.DialogResult = DialogResult.Cancel;
        btnCancel.Location = new Point(788, 508);
        btnCancel.Name = "btnCancel";
        btnCancel.Size = new Size(96, 32);
        btnCancel.TabIndex = 6;
        btnCancel.Text = "Cancel";
        // 
        // btnSave
        // 
        btnSave.Location = new Point(890, 508);
        btnSave.Name = "btnSave";
        btnSave.Size = new Size(98, 32);
        btnSave.TabIndex = 7;
        btnSave.Text = "Register";
        btnSave.Click += btnSave_Click;
        // 
        // AthleteEditForm
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(1000, 548);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Athlete";
        BackColor = Color.White;
        AcceptButton = btnSave;
        CancelButton = btnCancel;
        Controls.Add(grpPersonal);
        Controls.Add(grpGuardian);
        Controls.Add(grpMembership);
        Controls.Add(grpPayment);
        Controls.Add(lblPaymentProblem);
        Controls.Add(lblMode);
        Controls.Add(btnCancel);
        Controls.Add(btnSave);
        Name = "AthleteEditForm";
        ((System.ComponentModel.ISupportInitialize)numWeight).EndInit();
        ((System.ComponentModel.ISupportInitialize)numTendered).EndInit();
        grpPersonal.ResumeLayout(false);
        grpPersonal.PerformLayout();
        grpGuardian.ResumeLayout(false);
        grpGuardian.PerformLayout();
        grpMembership.ResumeLayout(false);
        grpMembership.PerformLayout();
        grpPayment.ResumeLayout(false);
        grpPayment.PerformLayout();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private GroupBox grpPersonal;
    private Label lblFirst;
    private TextBox txtFirst;
    private Label lblLast;
    private TextBox txtLast;
    private Label lblGender;
    private ComboBox cboGender;
    private Label lblBirthdate;
    private DateTimePicker dtpBirthdate;
    private Label lblAge;
    private TextBox txtAge;
    private Label lblAgeCategory;
    private TextBox txtAgeCategory;
    private Label lblWeight;
    private NumericUpDown numWeight;
    private Label lblWeightCategory;
    private TextBox txtWeightCategory;
    private Label lblSpecialization;
    private ComboBox cboSpecialization;
    private Label lblContact;
    private TextBox txtContact;
    private Label lblEmail;
    private TextBox txtEmail;
    private Label lblAddress;
    private TextBox txtAddress;
    private Label lblEmergency;
    private TextBox txtEmergency;
    private CheckBox chkEmailOptIn;
    private GroupBox grpGuardian;
    private Label lblGuardianName;
    private TextBox txtGuardianName;
    private Label lblGuardianContact;
    private TextBox txtGuardianContact;
    private GroupBox grpMembership;
    private Label lblBelt;
    private ComboBox cboBelt;
    private Label lblPlan;
    private ComboBox cboPlan;
    private Label lblEnrollment;
    private DateTimePicker dtpEnrollment;
    private Label lblStart;
    private DateTimePicker dtpStart;
    private Label lblExpiry;
    private TextBox txtExpiry;
    private Label lblMembershipStatus;
    private TextBox txtMembershipStatus;
    private GroupBox grpPayment;
    private CheckBox chkPayLater;
    private Label lblDiscount;
    private ComboBox cboDiscount;
    private Label lblAmountDue;
    private TextBox txtAmountDue;
    private Label lblMethod;
    private ComboBox cboMethod;
    private Label lblTendered;
    private NumericUpDown numTendered;
    private Label lblChange;
    private TextBox txtChange;
    private Label lblReceived;
    private DateTimePicker dtpReceived;
    private Label lblPriceBreakdown;
    private Label lblPaymentProblem;
    private Label lblMode;
    private Button btnCancel;
    private Button btnSave;
}
