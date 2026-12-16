namespace NTA_CRMS.Dialogs;

partial class CampaignWizardForm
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
        flpSteps = new FlowLayoutPanel();
        lblStepHint = new Label();
        pnlBasics = new Panel();
        lblBasis = new Label();
        txtBasis = new TextBox();
        lblName = new Label();
        txtName = new TextBox();
        lblGoal = new Label();
        cboGoal = new ComboBox();
        lblGoalHint = new Label();
        lblStart = new Label();
        dtpStart = new DateTimePicker();
        lblEnd = new Label();
        dtpEnd = new DateTimePicker();
        lblMeasure = new Label();
        numMeasure = new NumericUpDown();
        chkHoldOut = new CheckBox();
        lblBasicsHint = new Label();
        pnlWho = new Panel();
        lblFixed = new Label();
        optEveryone = new RadioButton();
        optMembers = new RadioButton();
        pnlRules = new Panel();
        lblMembership = new Label();
        cboMembership = new ComboBox();
        numDays = new NumericUpDown();
        lblDays = new Label();
        lblPlan = new Label();
        cboPlan = new ComboBox();
        lblBelt = new Label();
        cboBelt = new ComboBox();
        lblAge = new Label();
        cboAge = new ComboBox();
        chkMinMonths = new CheckBox();
        numMinMonths = new NumericUpDown();
        lblMinMonths = new Label();
        chkNoCheckIn = new CheckBox();
        numNoCheckIn = new NumericUpDown();
        lblNoCheckIn = new Label();
        chkAtRisk = new CheckBox();
        chkBirthday = new CheckBox();
        optLeads = new RadioButton();
        pnlLeads = new Panel();
        lblLeadStatus = new Label();
        cboLeadStatus = new ComboBox();
        lblLeadSource = new Label();
        cboLeadSource = new ComboBox();
        optChosen = new RadioButton();
        btnChoose = new Button();
        lblChosen = new Label();
        pnlCount = new Panel();
        lblCount = new Label();
        btnSeeWho = new Button();
        lblWhoText = new Label();
        pnlOffer = new Panel();
        lblOffer = new Label();
        cboOffer = new ComboBox();
        btnNewOffer = new Button();
        lblOfferDetails = new Label();
        lblOfferHint = new Label();
        pnlMessage = new Panel();
        lblSubject = new Label();
        txtSubject = new TextBox();
        lblBody = new Label();
        txtBody = new TextBox();
        lblFields = new Label();
        btnSuggested = new Button();
        pnlReview = new Panel();
        txtReview = new TextBox();
        lblError = new Label();
        btnCancel = new Button();
        btnBack = new Button();
        btnNext = new Button();
        ((System.ComponentModel.ISupportInitialize)numMeasure).BeginInit();
        ((System.ComponentModel.ISupportInitialize)numDays).BeginInit();
        ((System.ComponentModel.ISupportInitialize)numMinMonths).BeginInit();
        ((System.ComponentModel.ISupportInitialize)numNoCheckIn).BeginInit();
        flpSteps.SuspendLayout();
        pnlBasics.SuspendLayout();
        pnlWho.SuspendLayout();
        pnlRules.SuspendLayout();
        pnlLeads.SuspendLayout();
        pnlCount.SuspendLayout();
        pnlOffer.SuspendLayout();
        pnlMessage.SuspendLayout();
        pnlReview.SuspendLayout();
        SuspendLayout();
        // 
        // flpSteps
        // 
        flpSteps.WrapContents = false;
        flpSteps.Location = new Point(20, 14);
        flpSteps.Name = "flpSteps";
        flpSteps.Size = new Size(740, 34);
        flpSteps.TabIndex = 0;
        // 
        // lblStepHint
        // 
        lblStepHint.ForeColor = Color.FromArgb(98, 112, 120);
        lblStepHint.Location = new Point(20, 54);
        lblStepHint.Name = "lblStepHint";
        lblStepHint.Size = new Size(740, 22);
        lblStepHint.TabIndex = 1;
        lblStepHint.Text = "";
        // 
        // pnlBasics
        // 
        pnlBasics.Controls.Add(lblBasis);
        pnlBasics.Controls.Add(txtBasis);
        pnlBasics.Controls.Add(lblName);
        pnlBasics.Controls.Add(txtName);
        pnlBasics.Controls.Add(lblGoal);
        pnlBasics.Controls.Add(cboGoal);
        pnlBasics.Controls.Add(lblGoalHint);
        pnlBasics.Controls.Add(lblStart);
        pnlBasics.Controls.Add(dtpStart);
        pnlBasics.Controls.Add(lblEnd);
        pnlBasics.Controls.Add(dtpEnd);
        pnlBasics.Controls.Add(lblMeasure);
        pnlBasics.Controls.Add(numMeasure);
        pnlBasics.Controls.Add(chkHoldOut);
        pnlBasics.Controls.Add(lblBasicsHint);
        pnlBasics.Visible = false;
        pnlBasics.Location = new Point(20, 82);
        pnlBasics.Name = "pnlBasics";
        pnlBasics.Size = new Size(740, 476);
        pnlBasics.TabIndex = 2;
        // 
        // lblBasis
        // 
        lblBasis.AutoSize = true;
        lblBasis.Location = new Point(0, 0);
        lblBasis.Name = "lblBasis";
        lblBasis.TabIndex = 0;
        lblBasis.Text = "Why: the evidence this campaign answers *";
        // 
        // txtBasis
        // 
        txtBasis.Multiline = true;
        txtBasis.ScrollBars = ScrollBars.Vertical;
        txtBasis.MaxLength = 2000;
        txtBasis.PlaceholderText = "e.g. Report Oct 1 – Dec 15: renewal rate 61%, down from 78% the period before";
        txtBasis.Location = new Point(0, 20);
        txtBasis.Name = "txtBasis";
        txtBasis.Size = new Size(740, 64);
        txtBasis.TabIndex = 1;
        // 
        // lblName
        // 
        lblName.AutoSize = true;
        lblName.Location = new Point(0, 96);
        lblName.Name = "lblName";
        lblName.TabIndex = 2;
        lblName.Text = "Campaign name *";
        // 
        // txtName
        // 
        txtName.MaxLength = 150;
        txtName.Location = new Point(0, 116);
        txtName.Name = "txtName";
        txtName.Size = new Size(440, 23);
        txtName.TabIndex = 3;
        // 
        // lblGoal
        // 
        lblGoal.AutoSize = true;
        lblGoal.Location = new Point(0, 152);
        lblGoal.Name = "lblGoal";
        lblGoal.TabIndex = 4;
        lblGoal.Text = "Goal (what counts as success) *";
        // 
        // cboGoal
        // 
        cboGoal.DropDownStyle = ComboBoxStyle.DropDownList;
        cboGoal.Location = new Point(0, 172);
        cboGoal.Name = "cboGoal";
        cboGoal.Size = new Size(300, 23);
        cboGoal.TabIndex = 5;
        cboGoal.SelectedIndexChanged += cboGoal_SelectedIndexChanged;
        // 
        // lblGoalHint
        // 
        lblGoalHint.ForeColor = Color.FromArgb(98, 112, 120);
        lblGoalHint.Location = new Point(316, 168);
        lblGoalHint.Name = "lblGoalHint";
        lblGoalHint.Size = new Size(424, 44);
        lblGoalHint.TabIndex = 6;
        lblGoalHint.Text = "";
        // 
        // lblStart
        // 
        lblStart.AutoSize = true;
        lblStart.Location = new Point(0, 216);
        lblStart.Name = "lblStart";
        lblStart.TabIndex = 7;
        lblStart.Text = "Starts";
        // 
        // dtpStart
        // 
        dtpStart.Format = DateTimePickerFormat.Short;
        dtpStart.Location = new Point(0, 236);
        dtpStart.Name = "dtpStart";
        dtpStart.Size = new Size(150, 23);
        dtpStart.TabIndex = 8;
        dtpStart.ValueChanged += Dates_Changed;
        // 
        // lblEnd
        // 
        lblEnd.AutoSize = true;
        lblEnd.Location = new Point(170, 216);
        lblEnd.Name = "lblEnd";
        lblEnd.TabIndex = 9;
        lblEnd.Text = "Ends (emails and offer)";
        // 
        // dtpEnd
        // 
        dtpEnd.Format = DateTimePickerFormat.Short;
        dtpEnd.Location = new Point(170, 236);
        dtpEnd.Name = "dtpEnd";
        dtpEnd.Size = new Size(150, 23);
        dtpEnd.TabIndex = 10;
        dtpEnd.ValueChanged += Dates_Changed;
        // 
        // lblMeasure
        // 
        lblMeasure.AutoSize = true;
        lblMeasure.Location = new Point(340, 216);
        lblMeasure.Name = "lblMeasure";
        lblMeasure.TabIndex = 11;
        lblMeasure.Text = "Measure results for (days)";
        // 
        // numMeasure
        // 
        numMeasure.Minimum = new decimal(new int[] { 7, 0, 0, 0 });
        numMeasure.Maximum = new decimal(new int[] { 120, 0, 0, 0 });
        numMeasure.Value = new decimal(new int[] { 30, 0, 0, 0 });
        numMeasure.Location = new Point(340, 236);
        numMeasure.Name = "numMeasure";
        numMeasure.Size = new Size(90, 23);
        numMeasure.TabIndex = 12;
        // 
        // chkHoldOut
        // 
        chkHoldOut.AutoSize = true;
        chkHoldOut.Location = new Point(0, 280);
        chkHoldOut.Name = "chkHoldOut";
        chkHoldOut.TabIndex = 13;
        chkHoldOut.Text = "Hold back a random 20% (no email, no offer) to compare with";
        // 
        // lblBasicsHint
        // 
        lblBasicsHint.ForeColor = Color.FromArgb(98, 112, 120);
        lblBasicsHint.Location = new Point(0, 312);
        lblBasicsHint.Name = "lblBasicsHint";
        lblBasicsHint.Size = new Size(740, 60);
        lblBasicsHint.TabIndex = 14;
        lblBasicsHint.Text = "";
        // 
        // pnlWho
        // 
        pnlWho.Controls.Add(lblFixed);
        pnlWho.Controls.Add(optEveryone);
        pnlWho.Controls.Add(optMembers);
        pnlWho.Controls.Add(pnlRules);
        pnlWho.Controls.Add(optLeads);
        pnlWho.Controls.Add(pnlLeads);
        pnlWho.Controls.Add(optChosen);
        pnlWho.Controls.Add(btnChoose);
        pnlWho.Controls.Add(lblChosen);
        pnlWho.Controls.Add(pnlCount);
        pnlWho.Visible = false;
        pnlWho.Location = new Point(20, 82);
        pnlWho.Name = "pnlWho";
        pnlWho.Size = new Size(740, 476);
        pnlWho.TabIndex = 3;
        // 
        // lblFixed
        // 
        lblFixed.Visible = false;
        lblFixed.Location = new Point(0, 0);
        lblFixed.Name = "lblFixed";
        lblFixed.Size = new Size(740, 60);
        lblFixed.TabIndex = 0;
        lblFixed.Text = "";
        // 
        // optEveryone
        // 
        optEveryone.AutoSize = true;
        optEveryone.Location = new Point(0, 0);
        optEveryone.Name = "optEveryone";
        optEveryone.TabIndex = 1;
        optEveryone.Text = "Every active member";
        optEveryone.CheckedChanged += Who_Changed;
        // 
        // optMembers
        // 
        optMembers.AutoSize = true;
        optMembers.Location = new Point(0, 26);
        optMembers.Name = "optMembers";
        optMembers.TabIndex = 2;
        optMembers.Text = "Members who match these rules";
        optMembers.CheckedChanged += Who_Changed;
        // 
        // pnlRules
        // 
        pnlRules.Controls.Add(lblMembership);
        pnlRules.Controls.Add(cboMembership);
        pnlRules.Controls.Add(numDays);
        pnlRules.Controls.Add(lblDays);
        pnlRules.Controls.Add(lblPlan);
        pnlRules.Controls.Add(cboPlan);
        pnlRules.Controls.Add(lblBelt);
        pnlRules.Controls.Add(cboBelt);
        pnlRules.Controls.Add(lblAge);
        pnlRules.Controls.Add(cboAge);
        pnlRules.Controls.Add(chkMinMonths);
        pnlRules.Controls.Add(numMinMonths);
        pnlRules.Controls.Add(lblMinMonths);
        pnlRules.Controls.Add(chkNoCheckIn);
        pnlRules.Controls.Add(numNoCheckIn);
        pnlRules.Controls.Add(lblNoCheckIn);
        pnlRules.Controls.Add(chkAtRisk);
        pnlRules.Controls.Add(chkBirthday);
        pnlRules.Location = new Point(20, 52);
        pnlRules.Name = "pnlRules";
        pnlRules.Size = new Size(720, 172);
        pnlRules.TabIndex = 3;
        // 
        // lblMembership
        // 
        lblMembership.AutoSize = true;
        lblMembership.Location = new Point(0, 0);
        lblMembership.Name = "lblMembership";
        lblMembership.TabIndex = 0;
        lblMembership.Text = "Membership";
        // 
        // cboMembership
        // 
        cboMembership.DropDownStyle = ComboBoxStyle.DropDownList;
        cboMembership.Location = new Point(0, 20);
        cboMembership.Name = "cboMembership";
        cboMembership.Size = new Size(220, 23);
        cboMembership.TabIndex = 1;
        cboMembership.SelectedIndexChanged += Who_Changed;
        // 
        // numDays
        // 
        numDays.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
        numDays.Maximum = new decimal(new int[] { 365, 0, 0, 0 });
        numDays.Value = new decimal(new int[] { 30, 0, 0, 0 });
        numDays.Location = new Point(230, 20);
        numDays.Name = "numDays";
        numDays.Size = new Size(70, 23);
        numDays.TabIndex = 2;
        numDays.ValueChanged += Who_Changed;
        // 
        // lblDays
        // 
        lblDays.AutoSize = true;
        lblDays.Location = new Point(306, 23);
        lblDays.Name = "lblDays";
        lblDays.TabIndex = 3;
        lblDays.Text = "days";
        // 
        // lblPlan
        // 
        lblPlan.AutoSize = true;
        lblPlan.Location = new Point(370, 0);
        lblPlan.Name = "lblPlan";
        lblPlan.TabIndex = 4;
        lblPlan.Text = "Plan";
        // 
        // cboPlan
        // 
        cboPlan.DropDownStyle = ComboBoxStyle.DropDownList;
        cboPlan.Location = new Point(370, 20);
        cboPlan.Name = "cboPlan";
        cboPlan.Size = new Size(170, 23);
        cboPlan.TabIndex = 5;
        cboPlan.SelectedIndexChanged += Who_Changed;
        // 
        // lblBelt
        // 
        lblBelt.AutoSize = true;
        lblBelt.Location = new Point(550, 0);
        lblBelt.Name = "lblBelt";
        lblBelt.TabIndex = 6;
        lblBelt.Text = "Belt";
        // 
        // cboBelt
        // 
        cboBelt.DropDownStyle = ComboBoxStyle.DropDownList;
        cboBelt.Location = new Point(550, 20);
        cboBelt.Name = "cboBelt";
        cboBelt.Size = new Size(170, 23);
        cboBelt.TabIndex = 7;
        cboBelt.SelectedIndexChanged += Who_Changed;
        // 
        // lblAge
        // 
        lblAge.AutoSize = true;
        lblAge.Location = new Point(0, 52);
        lblAge.Name = "lblAge";
        lblAge.TabIndex = 8;
        lblAge.Text = "Age group";
        // 
        // cboAge
        // 
        cboAge.DropDownStyle = ComboBoxStyle.DropDownList;
        cboAge.Location = new Point(0, 72);
        cboAge.Name = "cboAge";
        cboAge.Size = new Size(220, 23);
        cboAge.TabIndex = 9;
        cboAge.SelectedIndexChanged += Who_Changed;
        // 
        // chkMinMonths
        // 
        chkMinMonths.AutoSize = true;
        chkMinMonths.Location = new Point(0, 112);
        chkMinMonths.Name = "chkMinMonths";
        chkMinMonths.TabIndex = 10;
        chkMinMonths.Text = "Members for at least";
        chkMinMonths.CheckedChanged += Who_Changed;
        // 
        // numMinMonths
        // 
        numMinMonths.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
        numMinMonths.Maximum = new decimal(new int[] { 240, 0, 0, 0 });
        numMinMonths.Value = new decimal(new int[] { 12, 0, 0, 0 });
        numMinMonths.Location = new Point(170, 110);
        numMinMonths.Name = "numMinMonths";
        numMinMonths.Size = new Size(60, 23);
        numMinMonths.TabIndex = 11;
        numMinMonths.ValueChanged += Who_Changed;
        // 
        // lblMinMonths
        // 
        lblMinMonths.AutoSize = true;
        lblMinMonths.Location = new Point(236, 113);
        lblMinMonths.Name = "lblMinMonths";
        lblMinMonths.TabIndex = 12;
        lblMinMonths.Text = "months (loyalty)";
        // 
        // chkNoCheckIn
        // 
        chkNoCheckIn.AutoSize = true;
        chkNoCheckIn.Location = new Point(370, 112);
        chkNoCheckIn.Name = "chkNoCheckIn";
        chkNoCheckIn.TabIndex = 13;
        chkNoCheckIn.Text = "No check-in for at least";
        chkNoCheckIn.CheckedChanged += Who_Changed;
        // 
        // numNoCheckIn
        // 
        numNoCheckIn.Minimum = new decimal(new int[] { 3, 0, 0, 0 });
        numNoCheckIn.Maximum = new decimal(new int[] { 365, 0, 0, 0 });
        numNoCheckIn.Value = new decimal(new int[] { 14, 0, 0, 0 });
        numNoCheckIn.Location = new Point(540, 110);
        numNoCheckIn.Name = "numNoCheckIn";
        numNoCheckIn.Size = new Size(60, 23);
        numNoCheckIn.TabIndex = 14;
        numNoCheckIn.ValueChanged += Who_Changed;
        // 
        // lblNoCheckIn
        // 
        lblNoCheckIn.AutoSize = true;
        lblNoCheckIn.Location = new Point(606, 113);
        lblNoCheckIn.Name = "lblNoCheckIn";
        lblNoCheckIn.TabIndex = 15;
        lblNoCheckIn.Text = "days";
        // 
        // chkAtRisk
        // 
        chkAtRisk.AutoSize = true;
        chkAtRisk.Location = new Point(0, 146);
        chkAtRisk.Name = "chkAtRisk";
        chkAtRisk.TabIndex = 16;
        chkAtRisk.Text = "Only athletes flagged at risk";
        chkAtRisk.CheckedChanged += Who_Changed;
        // 
        // chkBirthday
        // 
        chkBirthday.AutoSize = true;
        chkBirthday.Location = new Point(370, 146);
        chkBirthday.Name = "chkBirthday";
        chkBirthday.TabIndex = 17;
        chkBirthday.Text = "Birthday in the month it starts";
        chkBirthday.CheckedChanged += Who_Changed;
        // 
        // optLeads
        // 
        optLeads.AutoSize = true;
        optLeads.Location = new Point(0, 232);
        optLeads.Name = "optLeads";
        optLeads.TabIndex = 4;
        optLeads.Text = "Leads (people who asked but haven't joined)";
        optLeads.CheckedChanged += Who_Changed;
        // 
        // pnlLeads
        // 
        pnlLeads.Controls.Add(lblLeadStatus);
        pnlLeads.Controls.Add(cboLeadStatus);
        pnlLeads.Controls.Add(lblLeadSource);
        pnlLeads.Controls.Add(cboLeadSource);
        pnlLeads.Location = new Point(20, 256);
        pnlLeads.Name = "pnlLeads";
        pnlLeads.Size = new Size(720, 48);
        pnlLeads.TabIndex = 5;
        // 
        // lblLeadStatus
        // 
        lblLeadStatus.AutoSize = true;
        lblLeadStatus.Location = new Point(0, 0);
        lblLeadStatus.Name = "lblLeadStatus";
        lblLeadStatus.TabIndex = 0;
        lblLeadStatus.Text = "Status";
        // 
        // cboLeadStatus
        // 
        cboLeadStatus.DropDownStyle = ComboBoxStyle.DropDownList;
        cboLeadStatus.Location = new Point(0, 20);
        cboLeadStatus.Name = "cboLeadStatus";
        cboLeadStatus.Size = new Size(220, 23);
        cboLeadStatus.TabIndex = 1;
        cboLeadStatus.SelectedIndexChanged += Who_Changed;
        // 
        // lblLeadSource
        // 
        lblLeadSource.AutoSize = true;
        lblLeadSource.Location = new Point(240, 0);
        lblLeadSource.Name = "lblLeadSource";
        lblLeadSource.TabIndex = 2;
        lblLeadSource.Text = "Source";
        // 
        // cboLeadSource
        // 
        cboLeadSource.DropDownStyle = ComboBoxStyle.DropDownList;
        cboLeadSource.Location = new Point(240, 20);
        cboLeadSource.Name = "cboLeadSource";
        cboLeadSource.Size = new Size(220, 23);
        cboLeadSource.TabIndex = 3;
        cboLeadSource.SelectedIndexChanged += Who_Changed;
        // 
        // optChosen
        // 
        optChosen.AutoSize = true;
        optChosen.Location = new Point(0, 314);
        optChosen.Name = "optChosen";
        optChosen.TabIndex = 6;
        optChosen.Text = "Athletes I choose one by one";
        optChosen.CheckedChanged += Who_Changed;
        // 
        // btnChoose
        // 
        btnChoose.Location = new Point(20, 338);
        btnChoose.Name = "btnChoose";
        btnChoose.Size = new Size(150, 28);
        btnChoose.TabIndex = 7;
        btnChoose.Text = "Choose people…";
        btnChoose.Click += btnChoose_Click;
        // 
        // lblChosen
        // 
        lblChosen.AutoSize = true;
        lblChosen.Location = new Point(180, 344);
        lblChosen.Name = "lblChosen";
        lblChosen.TabIndex = 8;
        lblChosen.Text = "";
        // 
        // pnlCount
        // 
        pnlCount.Controls.Add(lblCount);
        pnlCount.Controls.Add(btnSeeWho);
        pnlCount.Controls.Add(lblWhoText);
        pnlCount.Location = new Point(0, 384);
        pnlCount.Name = "pnlCount";
        pnlCount.Size = new Size(740, 92);
        pnlCount.TabIndex = 9;
        // 
        // lblCount
        // 
        lblCount.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        lblCount.Location = new Point(0, 6);
        lblCount.Name = "lblCount";
        lblCount.Size = new Size(580, 22);
        lblCount.TabIndex = 0;
        lblCount.Text = "";
        // 
        // btnSeeWho
        // 
        btnSeeWho.Location = new Point(600, 0);
        btnSeeWho.Name = "btnSeeWho";
        btnSeeWho.Size = new Size(140, 28);
        btnSeeWho.TabIndex = 1;
        btnSeeWho.Text = "See who…";
        btnSeeWho.Click += btnSeeWho_Click;
        // 
        // lblWhoText
        // 
        lblWhoText.ForeColor = Color.FromArgb(98, 112, 120);
        lblWhoText.Location = new Point(0, 32);
        lblWhoText.Name = "lblWhoText";
        lblWhoText.Size = new Size(740, 58);
        lblWhoText.TabIndex = 2;
        lblWhoText.Text = "";
        // 
        // pnlOffer
        // 
        pnlOffer.Controls.Add(lblOffer);
        pnlOffer.Controls.Add(cboOffer);
        pnlOffer.Controls.Add(btnNewOffer);
        pnlOffer.Controls.Add(lblOfferDetails);
        pnlOffer.Controls.Add(lblOfferHint);
        pnlOffer.Visible = false;
        pnlOffer.Location = new Point(20, 82);
        pnlOffer.Name = "pnlOffer";
        pnlOffer.Size = new Size(740, 476);
        pnlOffer.TabIndex = 4;
        // 
        // lblOffer
        // 
        lblOffer.AutoSize = true;
        lblOffer.Location = new Point(0, 0);
        lblOffer.Name = "lblOffer";
        lblOffer.TabIndex = 0;
        lblOffer.Text = "Offer (optional)";
        // 
        // cboOffer
        // 
        cboOffer.DropDownStyle = ComboBoxStyle.DropDownList;
        cboOffer.Location = new Point(0, 20);
        cboOffer.Name = "cboOffer";
        cboOffer.Size = new Size(560, 23);
        cboOffer.TabIndex = 1;
        cboOffer.SelectedIndexChanged += cboOffer_SelectedIndexChanged;
        // 
        // btnNewOffer
        // 
        btnNewOffer.Location = new Point(572, 18);
        btnNewOffer.Name = "btnNewOffer";
        btnNewOffer.Size = new Size(168, 28);
        btnNewOffer.TabIndex = 2;
        btnNewOffer.Text = "New offer…";
        btnNewOffer.Click += btnNewOffer_Click;
        // 
        // lblOfferDetails
        // 
        lblOfferDetails.Location = new Point(0, 58);
        lblOfferDetails.Name = "lblOfferDetails";
        lblOfferDetails.Size = new Size(740, 120);
        lblOfferDetails.TabIndex = 3;
        lblOfferDetails.Text = "";
        // 
        // lblOfferHint
        // 
        lblOfferHint.ForeColor = Color.FromArgb(98, 112, 120);
        lblOfferHint.Location = new Point(0, 190);
        lblOfferHint.Name = "lblOfferHint";
        lblOfferHint.Size = new Size(740, 140);
        lblOfferHint.TabIndex = 4;
        lblOfferHint.Text = "";
        // 
        // pnlMessage
        // 
        pnlMessage.Controls.Add(lblSubject);
        pnlMessage.Controls.Add(txtSubject);
        pnlMessage.Controls.Add(lblBody);
        pnlMessage.Controls.Add(txtBody);
        pnlMessage.Controls.Add(lblFields);
        pnlMessage.Controls.Add(btnSuggested);
        pnlMessage.Visible = false;
        pnlMessage.Location = new Point(20, 82);
        pnlMessage.Name = "pnlMessage";
        pnlMessage.Size = new Size(740, 476);
        pnlMessage.TabIndex = 5;
        // 
        // lblSubject
        // 
        lblSubject.AutoSize = true;
        lblSubject.Location = new Point(0, 0);
        lblSubject.Name = "lblSubject";
        lblSubject.TabIndex = 0;
        lblSubject.Text = "Email subject *";
        // 
        // txtSubject
        // 
        txtSubject.MaxLength = 300;
        txtSubject.Location = new Point(0, 20);
        txtSubject.Name = "txtSubject";
        txtSubject.Size = new Size(740, 23);
        txtSubject.TabIndex = 1;
        // 
        // lblBody
        // 
        lblBody.AutoSize = true;
        lblBody.Location = new Point(0, 54);
        lblBody.Name = "lblBody";
        lblBody.TabIndex = 2;
        lblBody.Text = "Email *";
        // 
        // txtBody
        // 
        txtBody.Multiline = true;
        txtBody.ScrollBars = ScrollBars.Vertical;
        txtBody.MaxLength = 4000;
        txtBody.Location = new Point(0, 74);
        txtBody.Name = "txtBody";
        txtBody.Size = new Size(740, 300);
        txtBody.TabIndex = 3;
        // 
        // lblFields
        // 
        lblFields.ForeColor = Color.FromArgb(98, 112, 120);
        lblFields.Location = new Point(0, 384);
        lblFields.Name = "lblFields";
        lblFields.Size = new Size(570, 80);
        lblFields.TabIndex = 4;
        lblFields.Text = "";
        // 
        // btnSuggested
        // 
        btnSuggested.Location = new Point(580, 382);
        btnSuggested.Name = "btnSuggested";
        btnSuggested.Size = new Size(160, 28);
        btnSuggested.TabIndex = 5;
        btnSuggested.Text = "Use suggested wording";
        btnSuggested.Click += btnSuggested_Click;
        // 
        // pnlReview
        // 
        pnlReview.Controls.Add(txtReview);
        pnlReview.Visible = false;
        pnlReview.Location = new Point(20, 82);
        pnlReview.Name = "pnlReview";
        pnlReview.Size = new Size(740, 476);
        pnlReview.TabIndex = 6;
        // 
        // txtReview
        // 
        txtReview.Multiline = true;
        txtReview.ReadOnly = true;
        txtReview.ScrollBars = ScrollBars.Vertical;
        txtReview.Location = new Point(0, 0);
        txtReview.Name = "txtReview";
        txtReview.Size = new Size(740, 476);
        txtReview.TabIndex = 0;
        // 
        // lblError
        // 
        lblError.Location = new Point(20, 566);
        lblError.Name = "lblError";
        lblError.Size = new Size(440, 66);
        lblError.TabIndex = 7;
        lblError.Text = "";
        // 
        // btnCancel
        // 
        btnCancel.DialogResult = DialogResult.Cancel;
        btnCancel.Location = new Point(470, 592);
        btnCancel.Name = "btnCancel";
        btnCancel.Size = new Size(90, 32);
        btnCancel.TabIndex = 8;
        btnCancel.Text = "Cancel";
        // 
        // btnBack
        // 
        btnBack.Location = new Point(566, 592);
        btnBack.Name = "btnBack";
        btnBack.Size = new Size(90, 32);
        btnBack.TabIndex = 9;
        btnBack.Text = "‹ Back";
        btnBack.Click += btnBack_Click;
        // 
        // btnNext
        // 
        btnNext.Location = new Point(662, 592);
        btnNext.Name = "btnNext";
        btnNext.Size = new Size(98, 32);
        btnNext.TabIndex = 10;
        btnNext.Text = "Next ›";
        btnNext.Click += btnNext_Click;
        // 
        // CampaignWizardForm
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(780, 640);
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Plan a campaign";
        BackColor = Color.White;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        CancelButton = btnCancel;
        Controls.Add(flpSteps);
        Controls.Add(lblStepHint);
        Controls.Add(pnlBasics);
        Controls.Add(pnlWho);
        Controls.Add(pnlOffer);
        Controls.Add(pnlMessage);
        Controls.Add(pnlReview);
        Controls.Add(lblError);
        Controls.Add(btnCancel);
        Controls.Add(btnBack);
        Controls.Add(btnNext);
        Name = "CampaignWizardForm";
        ((System.ComponentModel.ISupportInitialize)numMeasure).EndInit();
        ((System.ComponentModel.ISupportInitialize)numDays).EndInit();
        ((System.ComponentModel.ISupportInitialize)numMinMonths).EndInit();
        ((System.ComponentModel.ISupportInitialize)numNoCheckIn).EndInit();
        flpSteps.ResumeLayout(false);
        flpSteps.PerformLayout();
        pnlBasics.ResumeLayout(false);
        pnlBasics.PerformLayout();
        pnlWho.ResumeLayout(false);
        pnlWho.PerformLayout();
        pnlRules.ResumeLayout(false);
        pnlRules.PerformLayout();
        pnlLeads.ResumeLayout(false);
        pnlLeads.PerformLayout();
        pnlCount.ResumeLayout(false);
        pnlCount.PerformLayout();
        pnlOffer.ResumeLayout(false);
        pnlOffer.PerformLayout();
        pnlMessage.ResumeLayout(false);
        pnlMessage.PerformLayout();
        pnlReview.ResumeLayout(false);
        pnlReview.PerformLayout();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private FlowLayoutPanel flpSteps;
    private Label lblStepHint;
    private Panel pnlBasics;
    private Label lblBasis;
    private TextBox txtBasis;
    private Label lblName;
    private TextBox txtName;
    private Label lblGoal;
    private ComboBox cboGoal;
    private Label lblGoalHint;
    private Label lblStart;
    private DateTimePicker dtpStart;
    private Label lblEnd;
    private DateTimePicker dtpEnd;
    private Label lblMeasure;
    private NumericUpDown numMeasure;
    private CheckBox chkHoldOut;
    private Label lblBasicsHint;
    private Panel pnlWho;
    private Label lblFixed;
    private RadioButton optEveryone;
    private RadioButton optMembers;
    private Panel pnlRules;
    private Label lblMembership;
    private ComboBox cboMembership;
    private NumericUpDown numDays;
    private Label lblDays;
    private Label lblPlan;
    private ComboBox cboPlan;
    private Label lblBelt;
    private ComboBox cboBelt;
    private Label lblAge;
    private ComboBox cboAge;
    private CheckBox chkMinMonths;
    private NumericUpDown numMinMonths;
    private Label lblMinMonths;
    private CheckBox chkNoCheckIn;
    private NumericUpDown numNoCheckIn;
    private Label lblNoCheckIn;
    private CheckBox chkAtRisk;
    private CheckBox chkBirthday;
    private RadioButton optLeads;
    private Panel pnlLeads;
    private Label lblLeadStatus;
    private ComboBox cboLeadStatus;
    private Label lblLeadSource;
    private ComboBox cboLeadSource;
    private RadioButton optChosen;
    private Button btnChoose;
    private Label lblChosen;
    private Panel pnlCount;
    private Label lblCount;
    private Button btnSeeWho;
    private Label lblWhoText;
    private Panel pnlOffer;
    private Label lblOffer;
    private ComboBox cboOffer;
    private Button btnNewOffer;
    private Label lblOfferDetails;
    private Label lblOfferHint;
    private Panel pnlMessage;
    private Label lblSubject;
    private TextBox txtSubject;
    private Label lblBody;
    private TextBox txtBody;
    private Label lblFields;
    private Button btnSuggested;
    private Panel pnlReview;
    private TextBox txtReview;
    private Label lblError;
    private Button btnCancel;
    private Button btnBack;
    private Button btnNext;
}
