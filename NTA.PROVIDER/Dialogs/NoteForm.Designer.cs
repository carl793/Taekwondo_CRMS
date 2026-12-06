namespace NTA.PROVIDER.Dialogs;

partial class NoteForm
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
        txtNote = new TextBox();
        lblError = new Label();
        btnCancel = new Button();
        btnOk = new Button();
        SuspendLayout();
        //
        // lblPrompt
        //
        lblPrompt.Location = new Point(16, 14);
        lblPrompt.Name = "lblPrompt";
        lblPrompt.Size = new Size(448, 48);
        lblPrompt.TabIndex = 0;
        lblPrompt.Text = "Note";
        //
        // txtNote
        //
        txtNote.AcceptsReturn = true;
        txtNote.Location = new Point(16, 66);
        txtNote.MaxLength = 1000;
        txtNote.Multiline = true;
        txtNote.Name = "txtNote";
        txtNote.ScrollBars = ScrollBars.Vertical;
        txtNote.Size = new Size(448, 96);
        txtNote.TabIndex = 1;
        //
        // lblError
        //
        lblError.ForeColor = Color.Firebrick;
        lblError.Location = new Point(16, 170);
        lblError.Name = "lblError";
        lblError.Size = new Size(250, 32);
        lblError.TabIndex = 2;
        //
        // btnCancel
        //
        btnCancel.DialogResult = DialogResult.Cancel;
        btnCancel.Location = new Point(274, 172);
        btnCancel.Name = "btnCancel";
        btnCancel.Size = new Size(90, 30);
        btnCancel.TabIndex = 3;
        btnCancel.Text = "Cancel";
        //
        // btnOk
        //
        btnOk.Location = new Point(372, 172);
        btnOk.Name = "btnOk";
        btnOk.Size = new Size(92, 30);
        btnOk.TabIndex = 2;
        btnOk.Text = "OK";
        btnOk.Click += btnOk_Click;
        //
        // NoteForm
        //
        AcceptButton = null;
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        BackColor = Color.White;
        CancelButton = btnCancel;
        ClientSize = new Size(480, 214);
        Controls.Add(lblPrompt);
        Controls.Add(txtNote);
        Controls.Add(lblError);
        Controls.Add(btnCancel);
        Controls.Add(btnOk);
        Font = new Font("Segoe UI", 9F);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "NoteForm";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Note";
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Label lblPrompt;
    private TextBox txtNote;
    private Label lblError;
    private Button btnCancel;
    private Button btnOk;
}
