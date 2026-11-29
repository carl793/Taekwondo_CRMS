namespace NTA_CRMS.Dialogs;

partial class ChoiceReasonForm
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
        lblChoice = new Label();
        cboChoice = new ComboBox();
        lblReason = new Label();
        txtReason = new TextBox();
        lblError = new Label();
        btnCancel = new Button();
        btnOk = new Button();
        SuspendLayout();
        // 
        // lblPrompt
        // 
        lblPrompt.Location = new Point(16, 14);
        lblPrompt.Name = "lblPrompt";
        lblPrompt.Size = new Size(428, 56);
        lblPrompt.TabIndex = 0;
        lblPrompt.Text = "";
        // 
        // lblChoice
        // 
        lblChoice.AutoSize = true;
        lblChoice.Location = new Point(16, 76);
        lblChoice.Name = "lblChoice";
        lblChoice.TabIndex = 1;
        lblChoice.Text = "Choose *";
        // 
        // cboChoice
        // 
        cboChoice.DropDownStyle = ComboBoxStyle.DropDownList;
        cboChoice.Location = new Point(16, 96);
        cboChoice.Name = "cboChoice";
        cboChoice.Size = new Size(428, 23);
        cboChoice.TabIndex = 2;
        // 
        // lblReason
        // 
        lblReason.AutoSize = true;
        lblReason.Location = new Point(16, 128);
        lblReason.Name = "lblReason";
        lblReason.TabIndex = 3;
        lblReason.Text = "Reason *";
        // 
        // txtReason
        // 
        txtReason.Multiline = true;
        txtReason.ScrollBars = ScrollBars.Vertical;
        txtReason.MaxLength = 500;
        txtReason.Location = new Point(16, 148);
        txtReason.Name = "txtReason";
        txtReason.Size = new Size(428, 90);
        txtReason.TabIndex = 4;
        // 
        // lblError
        // 
        lblError.Location = new Point(16, 244);
        lblError.Name = "lblError";
        lblError.Size = new Size(210, 40);
        lblError.TabIndex = 5;
        lblError.Text = "";
        // 
        // btnCancel
        // 
        btnCancel.DialogResult = DialogResult.Cancel;
        btnCancel.Location = new Point(232, 252);
        btnCancel.Name = "btnCancel";
        btnCancel.Size = new Size(90, 32);
        btnCancel.TabIndex = 6;
        btnCancel.Text = "Cancel";
        // 
        // btnOk
        // 
        btnOk.Location = new Point(328, 252);
        btnOk.Name = "btnOk";
        btnOk.Size = new Size(116, 32);
        btnOk.TabIndex = 7;
        btnOk.Text = "Save";
        btnOk.Click += btnOk_Click;
        // 
        // ChoiceReasonForm
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(460, 298);
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Choose";
        BackColor = Color.White;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        CancelButton = btnCancel;
        Controls.Add(lblPrompt);
        Controls.Add(lblChoice);
        Controls.Add(cboChoice);
        Controls.Add(lblReason);
        Controls.Add(txtReason);
        Controls.Add(lblError);
        Controls.Add(btnCancel);
        Controls.Add(btnOk);
        Name = "ChoiceReasonForm";
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Label lblPrompt;
    private Label lblChoice;
    private ComboBox cboChoice;
    private Label lblReason;
    private TextBox txtReason;
    private Label lblError;
    private Button btnCancel;
    private Button btnOk;
}
