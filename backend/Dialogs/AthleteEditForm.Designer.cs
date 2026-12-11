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
        pnlTop = new Panel();
        lblStep1 = new Label();
        lblStep2 = new Label();
        pnlProgress = new Panel();
        flpPages = new FlowLayoutPanel();
        pnlPage1 = new Panel();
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
        lblBelt = new Label();
        cboBelt = new ComboBox();
        lblPhoto = new Label();
        btnPhoto = new Button();
        picPhoto = new NTA_CRMS.UI.Camera.AthletePortrait();
        grpContact = new GroupBox();
        lblContact = new Label();
        txtContact = new TextBox();
        lblEmergency = new Label();
        txtEmergency = new TextBox();
        lblEmail = new Label();
        txtEmail = new TextBox();
        lblAddress = new Label();
        txtAddress = new TextBox();
        chkEmailOptIn = new CheckBox();
        grpGuardian = new GroupBox();
        lblGuardianName = new Label();
        txtGuardianName = new TextBox();
        lblGuardianContact = new Label();
        txtGuardianContact = new TextBox();
        pnlPage2 = new Panel();
        grpMembership = new GroupBox();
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
        lblSummary = new Label();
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
        pnlButtons = new Panel();
        btnHelp = new Button();
        lblError = new Label();
        btnBack = new Button();
        btnCancel = new Button();
        btnNext = new Button();
        btnSave = new Button();
        pnlTop.SuspendLayout();
        pnlPage1.SuspendLayout();
        grpPersonal.SuspendLayout();
        grpContact.SuspendLayout();
        grpGuardian.SuspendLayout();
        pnlPage2.SuspendLayout();
        grpMembership.SuspendLayout();
        grpPayment.SuspendLayout();
        pnlButtons.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)numWeight).BeginInit();
        ((System.ComponentModel.ISupportInitialize)numTendered).BeginInit();
        SuspendLayout();
        // 
        // pnlTop
        // 
        pnlTop.Controls.Add(lblStep1);
        pnlTop.Controls.Add(lblStep2);
        pnlTop.Controls.Add(pnlProgress);
        pnlTop.Controls.Add(flpPages);
        pnlTop.Dock = DockStyle.Top;
        pnlTop.Location = new Point(0, 0);
        pnlTop.Name = "pnlTop";
        pnlTop.Size = new Size(1000, 70);
        pnlTop.TabIndex = 0;
        // 
        // lblStep1
        // 
        lblStep1.AutoSize = true;
        lblStep1.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        lblStep1.Location = new Point(16, 14);
        lblStep1.Name = "lblStep1";
        lblStep1.Text = "1   Athlete details";
        // 
        // lblStep2
        // 
        lblStep2.AutoSize = true;
        lblStep2.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        lblStep2.Location = new Point(508, 14);
        lblStep2.Name = "lblStep2";
        lblStep2.Text = "2   Membership && payment";
        // 
        // pnlProgress
        // 
        pnlProgress.Location = new Point(16, 40);
        pnlProgress.Name = "pnlProgress";
        pnlProgress.Size = new Size(968, 12);
        pnlProgress.TabIndex = 2;
        // 
        // flpPages
        // 
        flpPages.AutoSize = true;
        flpPages.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        flpPages.Location = new Point(12, 12);
        flpPages.Name = "flpPages";
        flpPages.Padding = new Padding(5);
        flpPages.Size = new Size(10, 10);
        flpPages.TabIndex = 3;
        flpPages.Visible = false;
        flpPages.WrapContents = false;
        // 
        // pnlPage1
        // 
        pnlPage1.Controls.Add(grpPersonal);
        pnlPage1.Controls.Add(grpContact);
        pnlPage1.Controls.Add(grpGuardian);
        pnlPage1.Dock = DockStyle.Fill;
        pnlPage1.Location = new Point(0, 70);
        pnlPage1.Name = "pnlPage1";
        pnlPage1.Size = new Size(1000, 370);
        pnlPage1.TabIndex = 1;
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
        grpPersonal.Controls.Add(lblBelt);
        grpPersonal.Controls.Add(cboBelt);
        grpPersonal.Controls.Add(lblPhoto);
        grpPersonal.Controls.Add(btnPhoto);
        grpPersonal.Controls.Add(picPhoto);
        grpPersonal.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        grpPersonal.Location = new Point(12, 8);
        grpPersonal.Name = "grpPersonal";
        grpPersonal.Size = new Size(560, 252);
        grpPersonal.TabIndex = 0;
        grpPersonal.Text = "Athlete details";
        // 
        // lblFirst
        // 
        lblFirst.AutoSize = true;
        lblFirst.Location = new Point(16, 24);
        lblFirst.Name = "lblFirst";
        lblFirst.Text = "First Name *";
        // 
        // txtFirst
        // 
        txtFirst.Location = new Point(16, 42);
        txtFirst.Name = "txtFirst";
        txtFirst.Size = new Size(170, 23);
        txtFirst.TabIndex = 1;
        // 
        // lblLast
        // 
        lblLast.AutoSize = true;
        lblLast.Location = new Point(196, 24);
        lblLast.Name = "lblLast";
        lblLast.Text = "Last Name *";
        // 
        // txtLast
        // 
        txtLast.Location = new Point(196, 42);
        txtLast.Name = "txtLast";
        txtLast.Size = new Size(170, 23);
        txtLast.TabIndex = 3;
        // 
        // lblGender
        // 
        lblGender.AutoSize = true;
        lblGender.Location = new Point(376, 24);
        lblGender.Name = "lblGender";
        lblGender.Text = "Gender *";
        // 
        // cboGender
        // 
        cboGender.DropDownStyle = ComboBoxStyle.DropDownList;
        cboGender.Location = new Point(376, 42);
        cboGender.Name = "cboGender";
        cboGender.Size = new Size(170, 23);
        cboGender.TabIndex = 5;
        cboGender.SelectedIndexChanged += AnyField_Changed;
        // 
        // lblBirthdate
        // 
        lblBirthdate.AutoSize = true;
        lblBirthdate.Location = new Point(16, 76);
        lblBirthdate.Name = "lblBirthdate";
        lblBirthdate.Text = "Birthdate *";
        // 
        // dtpBirthdate
        // 
        dtpBirthdate.Format = DateTimePickerFormat.Short;
        dtpBirthdate.ShowCheckBox = true;
        dtpBirthdate.Checked = false;
        dtpBirthdate.Location = new Point(16, 94);
        dtpBirthdate.Name = "dtpBirthdate";
        dtpBirthdate.Size = new Size(170, 23);
        dtpBirthdate.TabIndex = 7;
        dtpBirthdate.ValueChanged += AnyField_Changed;
        // 
        // lblAge
        // 
        lblAge.AutoSize = true;
        lblAge.Location = new Point(196, 76);
        lblAge.Name = "lblAge";
        lblAge.Text = "Age (computed)";
        // 
        // txtAge
        // 
        txtAge.Location = new Point(196, 94);
        txtAge.Name = "txtAge";
        txtAge.Size = new Size(170, 23);
        txtAge.TabIndex = 9;
        txtAge.ReadOnly = true;
        txtAge.TabStop = false;
        // 
        // lblAgeCategory
        // 
        lblAgeCategory.AutoSize = true;
        lblAgeCategory.Location = new Point(376, 76);
        lblAgeCategory.Name = "lblAgeCategory";
        lblAgeCategory.Text = "Age Category (derived)";
        // 
        // txtAgeCategory
        // 
        txtAgeCategory.Location = new Point(376, 94);
        txtAgeCategory.Name = "txtAgeCategory";
        txtAgeCategory.Size = new Size(170, 23);
        txtAgeCategory.TabIndex = 11;
        txtAgeCategory.ReadOnly = true;
        txtAgeCategory.TabStop = false;
        // 
        // lblWeight
        // 
        lblWeight.AutoSize = true;
        lblWeight.Location = new Point(16, 128);
        lblWeight.Name = "lblWeight";
        lblWeight.Text = "Weight (kg) *";
        // 
        // numWeight
        // 
        numWeight.DecimalPlaces = 2;
        numWeight.Increment = new decimal(new int[] { 5, 0, 0, 65536 });
        numWeight.Location = new Point(16, 146);
        numWeight.Maximum = new decimal(new int[] { 300, 0, 0, 0 });
        numWeight.Name = "numWeight";
        numWeight.Size = new Size(170, 23);
        numWeight.TabIndex = 13;
        numWeight.ThousandsSeparator = true;
        numWeight.ValueChanged += AnyField_Changed;
        // 
        // lblWeightCategory
        // 
        lblWeightCategory.AutoSize = true;
        lblWeightCategory.Location = new Point(196, 128);
        lblWeightCategory.Name = "lblWeightCategory";
        lblWeightCategory.Text = "Weight Category (derived)";
        // 
        // txtWeightCategory
        // 
        txtWeightCategory.Location = new Point(196, 146);
        txtWeightCategory.Name = "txtWeightCategory";
        txtWeightCategory.Size = new Size(170, 23);
        txtWeightCategory.TabIndex = 15;
        txtWeightCategory.ReadOnly = true;
        txtWeightCategory.TabStop = false;
        // 
        // lblSpecialization
        // 
        lblSpecialization.AutoSize = true;
        lblSpecialization.Location = new Point(376, 128);
        lblSpecialization.Name = "lblSpecialization";
        lblSpecialization.Text = "Specialization *";
        // 
        // cboSpecialization
        // 
        cboSpecialization.DropDownStyle = ComboBoxStyle.DropDownList;
        cboSpecialization.Location = new Point(376, 146);
        cboSpecialization.Name = "cboSpecialization";
        cboSpecialization.Size = new Size(170, 23);
        cboSpecialization.TabIndex = 17;
        // 
        // lblBelt
        // 
        lblBelt.AutoSize = true;
        lblBelt.Location = new Point(16, 180);
        lblBelt.Name = "lblBelt";
        lblBelt.Text = "Belt Rank *";
        // 
        // cboBelt
        // 
        cboBelt.DropDownStyle = ComboBoxStyle.DropDownList;
        cboBelt.Location = new Point(16, 198);
        cboBelt.Name = "cboBelt";
        cboBelt.Size = new Size(170, 23);
        cboBelt.TabIndex = 19;
        //
        // lblPhoto
        //
        lblPhoto.AutoSize = true;
        lblPhoto.Location = new Point(196, 180);
        lblPhoto.Name = "lblPhoto";
        lblPhoto.Text = "Photo (optional)";
        //
        // btnPhoto
        //
        btnPhoto.Location = new Point(196, 197);
        btnPhoto.Name = "btnPhoto";
        btnPhoto.Size = new Size(170, 28);
        btnPhoto.TabIndex = 20;
        btnPhoto.Text = "Add photo...";
        btnPhoto.Click += btnPhoto_Click;
        //
        // picPhoto
        //
        picPhoto.Location = new Point(376, 166);
        picPhoto.Name = "picPhoto";
        picPhoto.Size = new Size(64, 64);
        picPhoto.TabIndex = 21;
        // 
        // grpContact
        // 
        grpContact.Controls.Add(lblContact);
        grpContact.Controls.Add(txtContact);
        grpContact.Controls.Add(lblEmergency);
        grpContact.Controls.Add(txtEmergency);
        grpContact.Controls.Add(lblEmail);
        grpContact.Controls.Add(txtEmail);
        grpContact.Controls.Add(lblAddress);
        grpContact.Controls.Add(txtAddress);
        grpContact.Controls.Add(chkEmailOptIn);
        grpContact.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        grpContact.Location = new Point(584, 8);
        grpContact.Name = "grpContact";
        grpContact.Size = new Size(404, 252);
        grpContact.TabIndex = 1;
        grpContact.Text = "Contact";
        // 
        // lblContact
        // 
        lblContact.AutoSize = true;
        lblContact.Location = new Point(16, 24);
        lblContact.Name = "lblContact";
        lblContact.Text = "Contact Number";
        // 
        // txtContact
        // 
        txtContact.Location = new Point(16, 42);
        txtContact.Name = "txtContact";
        txtContact.Size = new Size(180, 23);
        txtContact.TabIndex = 1;
        // 
        // lblEmergency
        // 
        lblEmergency.AutoSize = true;
        lblEmergency.Location = new Point(206, 24);
        lblEmergency.Name = "lblEmergency";
        lblEmergency.Text = "Emergency Contact *";
        // 
        // txtEmergency
        // 
        txtEmergency.Location = new Point(206, 42);
        txtEmergency.Name = "txtEmergency";
        txtEmergency.Size = new Size(182, 23);
        txtEmergency.TabIndex = 3;
        // 
        // lblEmail
        // 
        lblEmail.AutoSize = true;
        lblEmail.Location = new Point(16, 76);
        lblEmail.Name = "lblEmail";
        lblEmail.Text = "Email";
        // 
        // txtEmail
        // 
        txtEmail.Location = new Point(16, 94);
        txtEmail.Name = "txtEmail";
        txtEmail.Size = new Size(372, 23);
        txtEmail.TabIndex = 5;
        // 
        // lblAddress
        // 
        lblAddress.AutoSize = true;
        lblAddress.Location = new Point(16, 128);
        lblAddress.Name = "lblAddress";
        lblAddress.Text = "Address";
        // 
        // txtAddress
        // 
        txtAddress.Location = new Point(16, 146);
        txtAddress.Name = "txtAddress";
        txtAddress.Size = new Size(372, 23);
        txtAddress.TabIndex = 7;
        // 
        // chkEmailOptIn
        // 
        chkEmailOptIn.AutoSize = true;
        chkEmailOptIn.Font = new Font("Segoe UI", 9F);
        chkEmailOptIn.Location = new Point(16, 186);
        chkEmailOptIn.Name = "chkEmailOptIn";
        chkEmailOptIn.TabIndex = 8;
        chkEmailOptIn.Text = "Email opt-in (explicit consent; unchecked by default)";
        // 
        // grpGuardian
        // 
        grpGuardian.Controls.Add(lblGuardianName);
        grpGuardian.Controls.Add(txtGuardianName);
        grpGuardian.Controls.Add(lblGuardianContact);
        grpGuardian.Controls.Add(txtGuardianContact);
        grpGuardian.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        grpGuardian.Location = new Point(12, 268);
        grpGuardian.Name = "grpGuardian";
        grpGuardian.Size = new Size(976, 76);
        grpGuardian.TabIndex = 2;
        grpGuardian.Text = "Guardian";
        // 
        // lblGuardianName
        // 
        lblGuardianName.AutoSize = true;
        lblGuardianName.Location = new Point(16, 22);
        lblGuardianName.Name = "lblGuardianName";
        lblGuardianName.Text = "Guardian Name *";
        // 
        // txtGuardianName
        // 
        txtGuardianName.Location = new Point(16, 40);
        txtGuardianName.Name = "txtGuardianName";
        txtGuardianName.Size = new Size(450, 23);
        txtGuardianName.TabIndex = 1;
        // 
        // lblGuardianContact
        // 
        lblGuardianContact.AutoSize = true;
        lblGuardianContact.Location = new Point(482, 22);
        lblGuardianContact.Name = "lblGuardianContact";
        lblGuardianContact.Text = "Guardian Contact *";
        // 
        // txtGuardianContact
        // 
        txtGuardianContact.Location = new Point(482, 40);
        txtGuardianContact.Name = "txtGuardianContact";
        txtGuardianContact.Size = new Size(220, 23);
        txtGuardianContact.TabIndex = 3;
        // 
        // pnlPage2
        // 
        pnlPage2.Controls.Add(grpMembership);
        pnlPage2.Controls.Add(lblSummary);
        pnlPage2.Controls.Add(grpPayment);
        pnlPage2.Controls.Add(lblPaymentProblem);
        pnlPage2.Dock = DockStyle.Fill;
        pnlPage2.Location = new Point(0, 70);
        pnlPage2.Name = "pnlPage2";
        pnlPage2.Size = new Size(1000, 370);
        pnlPage2.TabIndex = 2;
        pnlPage2.Visible = false;
        // 
        // grpMembership
        // 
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
        grpMembership.Location = new Point(12, 8);
        grpMembership.Name = "grpMembership";
        grpMembership.Size = new Size(560, 200);
        grpMembership.TabIndex = 0;
        grpMembership.Text = "Membership";
        // 
        // lblPlan
        // 
        lblPlan.AutoSize = true;
        lblPlan.Location = new Point(16, 24);
        lblPlan.Name = "lblPlan";
        lblPlan.Text = "Membership Plan *";
        // 
        // cboPlan
        // 
        cboPlan.DropDownStyle = ComboBoxStyle.DropDownList;
        cboPlan.Location = new Point(16, 42);
        cboPlan.Name = "cboPlan";
        cboPlan.Size = new Size(360, 23);
        cboPlan.TabIndex = 1;
        cboPlan.SelectedIndexChanged += AnyField_Changed;
        // 
        // lblEnrollment
        // 
        lblEnrollment.AutoSize = true;
        lblEnrollment.Location = new Point(16, 76);
        lblEnrollment.Name = "lblEnrollment";
        lblEnrollment.Text = "Enrollment Date *";
        // 
        // dtpEnrollment
        // 
        dtpEnrollment.Format = DateTimePickerFormat.Short;
        dtpEnrollment.Location = new Point(16, 94);
        dtpEnrollment.Name = "dtpEnrollment";
        dtpEnrollment.Size = new Size(170, 23);
        dtpEnrollment.TabIndex = 3;
        dtpEnrollment.ValueChanged += dtpEnrollment_ValueChanged;
        // 
        // lblStart
        // 
        lblStart.AutoSize = true;
        lblStart.Location = new Point(196, 76);
        lblStart.Name = "lblStart";
        lblStart.Text = "Membership Start *";
        // 
        // dtpStart
        // 
        dtpStart.Format = DateTimePickerFormat.Short;
        dtpStart.Location = new Point(196, 94);
        dtpStart.Name = "dtpStart";
        dtpStart.Size = new Size(170, 23);
        dtpStart.TabIndex = 5;
        dtpStart.ValueChanged += AnyField_Changed;
        // 
        // lblExpiry
        // 
        lblExpiry.AutoSize = true;
        lblExpiry.Location = new Point(16, 128);
        lblExpiry.Name = "lblExpiry";
        lblExpiry.Text = "Expiry (start + plan)";
        // 
        // txtExpiry
        // 
        txtExpiry.Location = new Point(16, 146);
        txtExpiry.Name = "txtExpiry";
        txtExpiry.Size = new Size(170, 23);
        txtExpiry.TabIndex = 7;
        txtExpiry.ReadOnly = true;
        txtExpiry.TabStop = false;
        // 
        // lblMembershipStatus
        // 
        lblMembershipStatus.AutoSize = true;
        lblMembershipStatus.Location = new Point(196, 128);
        lblMembershipStatus.Name = "lblMembershipStatus";
        lblMembershipStatus.Text = "Membership Status";
        // 
        // txtMembershipStatus
        // 
        txtMembershipStatus.Location = new Point(196, 146);
        txtMembershipStatus.Name = "txtMembershipStatus";
        txtMembershipStatus.Size = new Size(170, 23);
        txtMembershipStatus.TabIndex = 9;
        txtMembershipStatus.ReadOnly = true;
        txtMembershipStatus.TabStop = false;
        // 
        // lblSummary
        // 
        lblSummary.Location = new Point(14, 220);
        lblSummary.Name = "lblSummary";
        lblSummary.Size = new Size(556, 60);
        lblSummary.Text = "";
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
        grpPayment.Location = new Point(584, 8);
        grpPayment.Name = "grpPayment";
        grpPayment.Size = new Size(404, 268);
        grpPayment.TabIndex = 1;
        grpPayment.Text = "Membership payment";
        // 
        // chkPayLater
        // 
        chkPayLater.AutoSize = true;
        chkPayLater.Font = new Font("Segoe UI", 9F);
        chkPayLater.Location = new Point(16, 22);
        chkPayLater.Name = "chkPayLater";
        chkPayLater.TabIndex = 0;
        chkPayLater.Text = "Collect payment later";
        chkPayLater.CheckedChanged += AnyField_Changed;
        // 
        // lblDiscount
        // 
        lblDiscount.AutoSize = true;
        lblDiscount.Location = new Point(16, 48);
        lblDiscount.Name = "lblDiscount";
        lblDiscount.Text = "Discount";
        // 
        // cboDiscount
        // 
        cboDiscount.DropDownStyle = ComboBoxStyle.DropDownList;
        cboDiscount.Location = new Point(16, 66);
        cboDiscount.Name = "cboDiscount";
        cboDiscount.Size = new Size(372, 23);
        cboDiscount.TabIndex = 2;
        cboDiscount.SelectedIndexChanged += AnyField_Changed;
        // 
        // lblAmountDue
        // 
        lblAmountDue.AutoSize = true;
        lblAmountDue.Location = new Point(16, 98);
        lblAmountDue.Name = "lblAmountDue";
        lblAmountDue.Text = "Amount Due";
        // 
        // txtAmountDue
        // 
        txtAmountDue.Location = new Point(16, 116);
        txtAmountDue.Name = "txtAmountDue";
        txtAmountDue.Size = new Size(180, 23);
        txtAmountDue.TabIndex = 4;
        txtAmountDue.ReadOnly = true;
        txtAmountDue.TabStop = false;
        // 
        // lblMethod
        // 
        lblMethod.AutoSize = true;
        lblMethod.Location = new Point(206, 98);
        lblMethod.Name = "lblMethod";
        lblMethod.Text = "Payment Type *";
        // 
        // cboMethod
        // 
        cboMethod.DropDownStyle = ComboBoxStyle.DropDownList;
        cboMethod.Location = new Point(206, 116);
        cboMethod.Name = "cboMethod";
        cboMethod.Size = new Size(180, 23);
        cboMethod.TabIndex = 6;
        // 
        // lblTendered
        // 
        lblTendered.AutoSize = true;
        lblTendered.Location = new Point(16, 148);
        lblTendered.Name = "lblTendered";
        lblTendered.Text = "Amount Tendered *";
        // 
        // numTendered
        // 
        numTendered.DecimalPlaces = 2;
        numTendered.Location = new Point(16, 166);
        numTendered.Maximum = new decimal(new int[] { 1000000, 0, 0, 0 });
        numTendered.Name = "numTendered";
        numTendered.Size = new Size(180, 23);
        numTendered.TabIndex = 8;
        numTendered.ThousandsSeparator = true;
        numTendered.ValueChanged += AnyField_Changed;
        numTendered.KeyUp += numTendered_KeyUp;
        // 
        // lblChange
        // 
        lblChange.AutoSize = true;
        lblChange.Location = new Point(206, 148);
        lblChange.Name = "lblChange";
        lblChange.Text = "Computed Change";
        // 
        // txtChange
        // 
        txtChange.Location = new Point(206, 166);
        txtChange.Name = "txtChange";
        txtChange.Size = new Size(180, 23);
        txtChange.TabIndex = 10;
        txtChange.ReadOnly = true;
        txtChange.TabStop = false;
        // 
        // lblReceived
        // 
        lblReceived.AutoSize = true;
        lblReceived.Location = new Point(16, 198);
        lblReceived.Name = "lblReceived";
        lblReceived.Text = "Received At *";
        // 
        // dtpReceived
        // 
        dtpReceived.Format = DateTimePickerFormat.Short;
        dtpReceived.Location = new Point(16, 216);
        dtpReceived.Name = "dtpReceived";
        dtpReceived.Size = new Size(180, 23);
        dtpReceived.TabIndex = 12;
        // 
        // lblPriceBreakdown
        // 
        lblPriceBreakdown.Location = new Point(206, 198);
        lblPriceBreakdown.Name = "lblPriceBreakdown";
        lblPriceBreakdown.Size = new Size(180, 46);
        lblPriceBreakdown.Text = "";
        // 
        // lblPaymentProblem
        // 
        lblPaymentProblem.Location = new Point(586, 284);
        lblPaymentProblem.Name = "lblPaymentProblem";
        lblPaymentProblem.Size = new Size(400, 52);
        lblPaymentProblem.Text = "";
        // 
        // pnlButtons
        // 
        pnlButtons.Controls.Add(btnHelp);
        pnlButtons.Controls.Add(lblError);
        pnlButtons.Controls.Add(btnBack);
        pnlButtons.Controls.Add(btnCancel);
        pnlButtons.Controls.Add(btnNext);
        pnlButtons.Controls.Add(btnSave);
        pnlButtons.Dock = DockStyle.Bottom;
        pnlButtons.Location = new Point(0, 440);
        pnlButtons.Name = "pnlButtons";
        pnlButtons.Size = new Size(1000, 64);
        pnlButtons.TabIndex = 3;
        // 
        // btnHelp
        // 
        btnHelp.Location = new Point(16, 15);
        btnHelp.Name = "btnHelp";
        btnHelp.Size = new Size(34, 34);
        btnHelp.TabIndex = 5;
        btnHelp.Text = "?";
        // 
        // lblError
        // 
        lblError.Location = new Point(62, 6);
        lblError.Name = "lblError";
        lblError.Size = new Size(490, 52);
        lblError.Text = "";
        // 
        // btnBack
        // 
        btnBack.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnBack.Location = new Point(556, 15);
        btnBack.Name = "btnBack";
        btnBack.Size = new Size(96, 34);
        btnBack.TabIndex = 3;
        btnBack.Text = "Back";
        btnBack.Click += btnBack_Click;
        // 
        // btnCancel
        // 
        btnCancel.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnCancel.Location = new Point(658, 15);
        btnCancel.Name = "btnCancel";
        btnCancel.Size = new Size(96, 34);
        btnCancel.TabIndex = 2;
        btnCancel.Text = "Cancel";
        btnCancel.Click += btnCancel_Click;
        // 
        // btnNext
        // 
        btnNext.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnNext.Location = new Point(760, 15);
        btnNext.Name = "btnNext";
        btnNext.Size = new Size(224, 34);
        btnNext.TabIndex = 0;
        btnNext.Text = "Next: membership && payment";
        btnNext.Click += btnNext_Click;
        // 
        // btnSave
        // 
        btnSave.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnSave.Location = new Point(760, 15);
        btnSave.Name = "btnSave";
        btnSave.Size = new Size(224, 34);
        btnSave.TabIndex = 1;
        btnSave.Text = "Complete enrollment";
        btnSave.Click += btnSave_Click;
        // 
        // AthleteEditForm
        // 
        AcceptButton = btnNext;
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(1000, 504);
        Controls.Add(pnlPage1);
        Controls.Add(pnlPage2);
        Controls.Add(pnlButtons);
        Controls.Add(pnlTop);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "AthleteEditForm";
        StartPosition = FormStartPosition.CenterParent;
        Text = "Athlete";
        ((System.ComponentModel.ISupportInitialize)numWeight).EndInit();
        ((System.ComponentModel.ISupportInitialize)numTendered).EndInit();
        pnlButtons.ResumeLayout(false);
        grpPayment.ResumeLayout(false);
        grpPayment.PerformLayout();
        grpMembership.ResumeLayout(false);
        grpMembership.PerformLayout();
        pnlPage2.ResumeLayout(false);
        grpGuardian.ResumeLayout(false);
        grpGuardian.PerformLayout();
        grpContact.ResumeLayout(false);
        grpContact.PerformLayout();
        grpPersonal.ResumeLayout(false);
        grpPersonal.PerformLayout();
        pnlPage1.ResumeLayout(false);
        pnlTop.ResumeLayout(false);
        pnlTop.PerformLayout();
        ResumeLayout(false);
    }

    #endregion

    private Panel pnlTop;
    private Label lblStep1;
    private Label lblStep2;
    private Panel pnlProgress;
    private FlowLayoutPanel flpPages;
    private Panel pnlPage1;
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
    private Label lblBelt;
    private ComboBox cboBelt;
    private Label lblPhoto;
    private Button btnPhoto;
    private NTA_CRMS.UI.Camera.AthletePortrait picPhoto;
    private GroupBox grpContact;
    private Label lblContact;
    private TextBox txtContact;
    private Label lblEmergency;
    private TextBox txtEmergency;
    private Label lblEmail;
    private TextBox txtEmail;
    private Label lblAddress;
    private TextBox txtAddress;
    private CheckBox chkEmailOptIn;
    private GroupBox grpGuardian;
    private Label lblGuardianName;
    private TextBox txtGuardianName;
    private Label lblGuardianContact;
    private TextBox txtGuardianContact;
    private Panel pnlPage2;
    private GroupBox grpMembership;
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
    private Label lblSummary;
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
    private Panel pnlButtons;
    private Button btnHelp;
    private Label lblError;
    private Button btnBack;
    private Button btnCancel;
    private Button btnNext;
    private Button btnSave;
}
