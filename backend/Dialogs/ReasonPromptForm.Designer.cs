namespace NTA_CRMS.Dialogs;

partial class ReasonPromptForm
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
        lblPrompt = new Label();
        txtReason = new TextBox();
        btnCancel = new Button();
        btnOk = new Button();
        SuspendLayout();
        // 
        // lblPrompt
        // 
        lblPrompt.Location = new Point(16, 14);
        lblPrompt.Name = "lblPrompt";
        lblPrompt.Size = new Size(428, 40);
        lblPrompt.TabIndex = 0;
        lblPrompt.Text = "Reason *";
        // 
        // txtReason
        // 
        txtReason.Multiline = true;
        txtReason.ScrollBars = ScrollBars.Vertical;
        txtReason.Location = new Point(16, 58);
        txtReason.Name = "txtReason";
        txtReason.Size = new Size(428, 120);
        txtReason.TabIndex = 1;
        // 
        // btnCancel
        // 
        btnCancel.DialogResult = DialogResult.Cancel;
        btnCancel.Location = new Point(250, 200);
        btnCancel.Name = "btnCancel";
        btnCancel.Size = new Size(90, 32);
        btnCancel.TabIndex = 2;
        btnCancel.Text = "Cancel";
        // 
        // btnOk
        // 
        btnOk.Location = new Point(346, 200);
        btnOk.Name = "btnOk";
        btnOk.Size = new Size(98, 32);
        btnOk.TabIndex = 3;
        btnOk.Text = "Confirm";
        btnOk.Click += btnOk_Click;
        // 
        // ReasonPromptForm
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(460, 250);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Reason required";
        BackColor = Color.White;
        CancelButton = btnCancel;
        Controls.Add(lblPrompt);
        Controls.Add(txtReason);
        Controls.Add(btnCancel);
        Controls.Add(btnOk);
        Name = "ReasonPromptForm";
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Label lblPrompt;
    private TextBox txtReason;
    private Button btnCancel;
    private Button btnOk;
}
