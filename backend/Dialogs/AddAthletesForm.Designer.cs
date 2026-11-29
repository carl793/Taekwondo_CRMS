namespace NTA_CRMS.Dialogs;

partial class AddAthletesForm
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
        lblIntro = new Label();
        picker = new UI.AthletePicker();
        lblError = new Label();
        btnCancel = new Button();
        btnSave = new Button();
        SuspendLayout();
        // 
        // lblIntro
        // 
        lblIntro.ForeColor = Color.FromArgb(98, 112, 120);
        lblIntro.Location = new Point(16, 12);
        lblIntro.Name = "lblIntro";
        lblIntro.Size = new Size(912, 20);
        lblIntro.TabIndex = 0;
        lblIntro.Text = "";
        // 
        // picker
        // 
        picker.Location = new Point(16, 36);
        picker.Name = "picker";
        picker.Size = new Size(912, 420);
        picker.TabIndex = 1;
        // 
        // lblError
        // 
        lblError.Location = new Point(16, 462);
        lblError.Name = "lblError";
        lblError.Size = new Size(680, 62);
        lblError.TabIndex = 2;
        lblError.Text = "";
        // 
        // btnCancel
        // 
        btnCancel.DialogResult = DialogResult.Cancel;
        btnCancel.Location = new Point(706, 484);
        btnCancel.Name = "btnCancel";
        btnCancel.Size = new Size(90, 32);
        btnCancel.TabIndex = 3;
        btnCancel.Text = "Cancel";
        // 
        // btnSave
        // 
        btnSave.Location = new Point(804, 484);
        btnSave.Name = "btnSave";
        btnSave.Size = new Size(124, 32);
        btnSave.TabIndex = 4;
        btnSave.Text = "Add";
        btnSave.Click += btnSave_Click;
        // 
        // AddAthletesForm
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(944, 532);
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Add athletes";
        BackColor = Color.White;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        CancelButton = btnCancel;
        Controls.Add(lblIntro);
        Controls.Add(picker);
        Controls.Add(lblError);
        Controls.Add(btnCancel);
        Controls.Add(btnSave);
        Name = "AddAthletesForm";
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Label lblIntro;
    private UI.AthletePicker picker;
    private Label lblError;
    private Button btnCancel;
    private Button btnSave;
}
