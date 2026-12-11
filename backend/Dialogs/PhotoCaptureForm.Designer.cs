namespace NTA_CRMS.Dialogs;

partial class PhotoCaptureForm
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
        camera = new NTA_CRMS.UI.Camera.CameraView();
        btnTake = new Button();
        btnFile = new Button();
        btnSwitch = new Button();
        lblPreview = new Label();
        preview = new NTA_CRMS.UI.Camera.AthletePortrait();
        lblHint = new Label();
        btnRemove = new Button();
        chkConsent = new CheckBox();
        btnHelp = new Button();
        btnCancel = new Button();
        btnUse = new Button();
        SuspendLayout();
        //
        // camera
        //
        camera.FaceGuide = true;
        camera.Location = new Point(16, 16);
        camera.Name = "camera";
        camera.Size = new Size(480, 360);
        camera.TabIndex = 0;
        //
        // btnTake
        //
        btnTake.Location = new Point(16, 388);
        btnTake.Name = "btnTake";
        btnTake.Size = new Size(150, 34);
        btnTake.TabIndex = 1;
        btnTake.Text = "Take photo";
        btnTake.Click += btnTake_Click;
        //
        // btnFile
        //
        btnFile.Location = new Point(176, 388);
        btnFile.Name = "btnFile";
        btnFile.Size = new Size(150, 34);
        btnFile.TabIndex = 2;
        btnFile.Text = "Choose file...";
        btnFile.Click += btnFile_Click;
        //
        // btnSwitch
        //
        btnSwitch.Location = new Point(336, 388);
        btnSwitch.Name = "btnSwitch";
        btnSwitch.Size = new Size(160, 34);
        btnSwitch.TabIndex = 3;
        btnSwitch.Text = "Switch camera";
        btnSwitch.Click += btnSwitch_Click;
        //
        // lblPreview
        //
        lblPreview.AutoSize = true;
        lblPreview.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
        lblPreview.Location = new Point(512, 16);
        lblPreview.Name = "lblPreview";
        lblPreview.TabIndex = 4;
        lblPreview.Text = "PHOTO TO KEEP";
        //
        // preview
        //
        preview.Location = new Point(512, 40);
        preview.Name = "preview";
        preview.Size = new Size(232, 232);
        preview.TabIndex = 5;
        //
        // lblHint
        //
        lblHint.Location = new Point(512, 282);
        lblHint.Name = "lblHint";
        lblHint.Size = new Size(232, 94);
        lblHint.TabIndex = 6;
        lblHint.Text = "Centre the face in the circle and click Take photo, or choose a picture file. The photo is cropped to a square.";
        //
        // btnRemove
        //
        btnRemove.Location = new Point(512, 388);
        btnRemove.Name = "btnRemove";
        btnRemove.Size = new Size(232, 34);
        btnRemove.TabIndex = 7;
        btnRemove.Text = "Remove the current photo";
        btnRemove.Visible = false;
        btnRemove.Click += btnRemove_Click;
        //
        // chkConsent
        //
        chkConsent.Location = new Point(16, 436);
        chkConsent.Name = "chkConsent";
        chkConsent.Size = new Size(480, 40);
        chkConsent.TabIndex = 8;
        chkConsent.Text = "The athlete (or the guardian, for a minor) agrees to this photo being kept on file.";
        chkConsent.CheckedChanged += chkConsent_CheckedChanged;
        //
        // btnHelp
        //
        btnHelp.Location = new Point(512, 440);
        btnHelp.Name = "btnHelp";
        btnHelp.Size = new Size(34, 34);
        btnHelp.TabIndex = 9;
        btnHelp.Text = "?";
        //
        // btnCancel
        //
        btnCancel.DialogResult = DialogResult.Cancel;
        btnCancel.Location = new Point(554, 440);
        btnCancel.Name = "btnCancel";
        btnCancel.Size = new Size(84, 34);
        btnCancel.TabIndex = 10;
        btnCancel.Text = "Cancel";
        //
        // btnUse
        //
        btnUse.Enabled = false;
        btnUse.Location = new Point(644, 440);
        btnUse.Name = "btnUse";
        btnUse.Size = new Size(100, 34);
        btnUse.TabIndex = 11;
        btnUse.Text = "Use photo";
        btnUse.Click += btnUse_Click;
        //
        // PhotoCaptureForm
        //
        AcceptButton = btnUse;
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        BackColor = Color.White;
        CancelButton = btnCancel;
        ClientSize = new Size(760, 490);
        Controls.Add(camera);
        Controls.Add(btnTake);
        Controls.Add(btnFile);
        Controls.Add(btnSwitch);
        Controls.Add(lblPreview);
        Controls.Add(preview);
        Controls.Add(lblHint);
        Controls.Add(btnRemove);
        Controls.Add(chkConsent);
        Controls.Add(btnHelp);
        Controls.Add(btnCancel);
        Controls.Add(btnUse);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "PhotoCaptureForm";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Athlete photo";
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private NTA_CRMS.UI.Camera.CameraView camera;
    private Button btnTake;
    private Button btnFile;
    private Button btnSwitch;
    private Label lblPreview;
    private NTA_CRMS.UI.Camera.AthletePortrait preview;
    private Label lblHint;
    private Button btnRemove;
    private CheckBox chkConsent;
    private Button btnHelp;
    private Button btnCancel;
    private Button btnUse;
}
