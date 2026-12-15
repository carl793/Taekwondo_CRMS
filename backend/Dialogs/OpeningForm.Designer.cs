namespace NTA_CRMS.Dialogs;

partial class OpeningForm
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
        lblWhat = new Label();
        pnlSpin = new Panel();
        lblSlow = new Label();
        btnCancel = new Button();
        SuspendLayout();
        //
        // lblWhat
        //
        lblWhat.Location = new Point(16, 14);
        lblWhat.Name = "lblWhat";
        lblWhat.Size = new Size(308, 22);
        lblWhat.TabIndex = 0;
        lblWhat.Text = "Opening...";
        //
        // pnlSpin
        //
        pnlSpin.Location = new Point(16, 40);
        pnlSpin.Name = "pnlSpin";
        pnlSpin.Size = new Size(308, 84);
        pnlSpin.TabIndex = 1;
        //
        // lblSlow
        //
        lblSlow.Location = new Point(16, 128);
        lblSlow.Name = "lblSlow";
        lblSlow.Size = new Size(212, 52);
        lblSlow.TabIndex = 2;
        lblSlow.Text = "The database is slow to answer. You can cancel and try again in a moment.";
        //
        // btnCancel
        //
        btnCancel.DialogResult = DialogResult.Cancel;
        btnCancel.Location = new Point(234, 146);
        btnCancel.Name = "btnCancel";
        btnCancel.Size = new Size(90, 32);
        btnCancel.TabIndex = 3;
        btnCancel.Text = "Cancel";
        //
        // OpeningForm
        //
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(340, 192);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Please wait";
        BackColor = Color.White;
        CancelButton = btnCancel;
        Controls.Add(lblWhat);
        Controls.Add(pnlSpin);
        Controls.Add(lblSlow);
        Controls.Add(btnCancel);
        Name = "OpeningForm";
        ResumeLayout(false);
    }

    #endregion

    private Label lblWhat;
    private Panel pnlSpin;
    private Label lblSlow;
    private Button btnCancel;
}
