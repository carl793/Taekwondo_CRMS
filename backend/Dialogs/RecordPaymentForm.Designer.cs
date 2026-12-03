namespace NTA_CRMS.Dialogs;

partial class RecordPaymentForm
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
        counter = new NTA_CRMS.Views.Payments.PaymentCounter();
        SuspendLayout();
        //
        // counter
        //
        counter.Dock = DockStyle.Fill;
        counter.Location = new Point(20, 14);
        counter.Name = "counter";
        counter.Size = new Size(460, 446);
        counter.TabIndex = 0;
        //
        // RecordPaymentForm
        //
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        BackColor = Color.White;
        ClientSize = new Size(500, 472);
        Controls.Add(counter);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "RecordPaymentForm";
        Padding = new Padding(20, 14, 20, 12);
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Record payment";
        ResumeLayout(false);
    }

    #endregion

    private NTA_CRMS.Views.Payments.PaymentCounter counter;
}
