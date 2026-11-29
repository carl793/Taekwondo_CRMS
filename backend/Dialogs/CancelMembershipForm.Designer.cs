namespace NTA_CRMS.Dialogs;

partial class CancelMembershipForm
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
        optAll = new RadioButton();
        optFuture = new RadioButton();
        pnlPeriods = new Panel();
        chkKeepOwed = new CheckBox();
        lblEntries = new Label();
        chkWithdraw = new CheckBox();
        chkRefundEntries = new CheckBox();
        lblTotal = new Label();
        lblMethod = new Label();
        cboMethod = new ComboBox();
        lblReason = new Label();
        txtReason = new TextBox();
        lblError = new Label();
        btnCancel = new Button();
        btnOk = new Button();
        pnlPeriods.SuspendLayout();
        SuspendLayout();
        // 
        // lblIntro
        // 
        lblIntro.Location = new Point(16, 14);
        lblIntro.Name = "lblIntro";
        lblIntro.Size = new Size(528, 40);
        lblIntro.TabIndex = 0;
        lblIntro.Text = "";
        // 
        // optAll
        // 
        optAll.AutoSize = true;
        optAll.Checked = true;
        optAll.Location = new Point(16, 58);
        optAll.Name = "optAll";
        optAll.TabIndex = 1;
        optAll.Text = "Cancel the whole membership (it ends today)";
        optAll.CheckedChanged += opt_CheckedChanged;
        // 
        // optFuture
        // 
        optFuture.AutoSize = true;
        optFuture.Location = new Point(16, 82);
        optFuture.Name = "optFuture";
        optFuture.TabIndex = 2;
        optFuture.Text = "Cancel only the renewal paid ahead";
        // 
        // pnlPeriods
        // 
        pnlPeriods.AutoScroll = true;
        pnlPeriods.BorderStyle = BorderStyle.FixedSingle;
        pnlPeriods.Location = new Point(16, 112);
        pnlPeriods.Name = "pnlPeriods";
        pnlPeriods.Size = new Size(528, 150);
        pnlPeriods.TabIndex = 3;
        // 
        // chkKeepOwed
        // 
        chkKeepOwed.AutoSize = true;
        chkKeepOwed.Location = new Point(16, 268);
        chkKeepOwed.Name = "chkKeepOwed";
        chkKeepOwed.TabIndex = 4;
        chkKeepOwed.Text = "Keep the unpaid amount as owed";
        // 
        // lblEntries
        // 
        lblEntries.ForeColor = Color.FromArgb(98, 112, 120);
        lblEntries.Location = new Point(16, 294);
        lblEntries.Name = "lblEntries";
        lblEntries.Size = new Size(528, 58);
        lblEntries.TabIndex = 5;
        lblEntries.Text = "";
        // 
        // chkWithdraw
        // 
        chkWithdraw.AutoSize = true;
        chkWithdraw.Checked = true;
        chkWithdraw.Location = new Point(16, 356);
        chkWithdraw.Name = "chkWithdraw";
        chkWithdraw.TabIndex = 6;
        chkWithdraw.Text = "Withdraw from these events (unpaid fees cancelled)";
        chkWithdraw.CheckedChanged += chkWithdraw_CheckedChanged;
        // 
        // chkRefundEntries
        // 
        chkRefundEntries.AutoSize = true;
        chkRefundEntries.Checked = true;
        chkRefundEntries.Location = new Point(16, 380);
        chkRefundEntries.Name = "chkRefundEntries";
        chkRefundEntries.TabIndex = 7;
        chkRefundEntries.Text = "Refund event fees already paid";
        // 
        // lblTotal
        // 
        lblTotal.AutoSize = true;
        lblTotal.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        lblTotal.Location = new Point(16, 412);
        lblTotal.Name = "lblTotal";
        lblTotal.TabIndex = 8;
        lblTotal.Text = "";
        // 
        // lblMethod
        // 
        lblMethod.AutoSize = true;
        lblMethod.Location = new Point(300, 414);
        lblMethod.Name = "lblMethod";
        lblMethod.TabIndex = 9;
        lblMethod.Text = "Given back as";
        // 
        // cboMethod
        // 
        cboMethod.DropDownStyle = ComboBoxStyle.DropDownList;
        cboMethod.Location = new Point(392, 410);
        cboMethod.Name = "cboMethod";
        cboMethod.Size = new Size(152, 23);
        cboMethod.TabIndex = 10;
        // 
        // lblReason
        // 
        lblReason.AutoSize = true;
        lblReason.Location = new Point(16, 440);
        lblReason.Name = "lblReason";
        lblReason.TabIndex = 11;
        lblReason.Text = "Reason *";
        // 
        // txtReason
        // 
        txtReason.Multiline = true;
        txtReason.ScrollBars = ScrollBars.Vertical;
        txtReason.MaxLength = 500;
        txtReason.Location = new Point(16, 460);
        txtReason.Name = "txtReason";
        txtReason.Size = new Size(528, 70);
        txtReason.TabIndex = 12;
        // 
        // lblError
        // 
        lblError.Location = new Point(16, 536);
        lblError.Name = "lblError";
        lblError.Size = new Size(290, 44);
        lblError.TabIndex = 13;
        lblError.Text = "";
        // 
        // btnCancel
        // 
        btnCancel.DialogResult = DialogResult.Cancel;
        btnCancel.Location = new Point(312, 544);
        btnCancel.Name = "btnCancel";
        btnCancel.Size = new Size(90, 32);
        btnCancel.TabIndex = 14;
        btnCancel.Text = "Close";
        // 
        // btnOk
        // 
        btnOk.Location = new Point(408, 544);
        btnOk.Name = "btnOk";
        btnOk.Size = new Size(136, 32);
        btnOk.TabIndex = 15;
        btnOk.Text = "Cancel membership";
        btnOk.Click += btnOk_Click;
        // 
        // CancelMembershipForm
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(560, 592);
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Cancel membership";
        BackColor = Color.White;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        CancelButton = btnCancel;
        Controls.Add(lblIntro);
        Controls.Add(optAll);
        Controls.Add(optFuture);
        Controls.Add(pnlPeriods);
        Controls.Add(chkKeepOwed);
        Controls.Add(lblEntries);
        Controls.Add(chkWithdraw);
        Controls.Add(chkRefundEntries);
        Controls.Add(lblTotal);
        Controls.Add(lblMethod);
        Controls.Add(cboMethod);
        Controls.Add(lblReason);
        Controls.Add(txtReason);
        Controls.Add(lblError);
        Controls.Add(btnCancel);
        Controls.Add(btnOk);
        Name = "CancelMembershipForm";
        pnlPeriods.ResumeLayout(false);
        pnlPeriods.PerformLayout();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Label lblIntro;
    private RadioButton optAll;
    private RadioButton optFuture;
    private Panel pnlPeriods;
    private CheckBox chkKeepOwed;
    private Label lblEntries;
    private CheckBox chkWithdraw;
    private CheckBox chkRefundEntries;
    private Label lblTotal;
    private Label lblMethod;
    private ComboBox cboMethod;
    private Label lblReason;
    private TextBox txtReason;
    private Label lblError;
    private Button btnCancel;
    private Button btnOk;
}
