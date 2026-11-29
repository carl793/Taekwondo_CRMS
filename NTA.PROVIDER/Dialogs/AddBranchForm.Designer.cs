namespace NTA.PROVIDER.Dialogs;

partial class AddBranchForm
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
        lblTenant = new Label();
        lblName = new Label();
        txtName = new TextBox();
        lblAddress = new Label();
        txtAddress = new TextBox();
        lblError = new Label();
        btnCancel = new Button();
        btnAdd = new Button();
        SuspendLayout();
        // 
        // lblTenant
        // 
        lblTenant.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        lblTenant.Location = new Point(20, 14);
        lblTenant.Name = "lblTenant";
        lblTenant.Size = new Size(360, 20);
        lblTenant.TabIndex = 0;
        lblTenant.Text = "";
        // 
        // lblName
        // 
        lblName.AutoSize = true;
        lblName.Location = new Point(20, 44);
        lblName.Name = "lblName";
        lblName.TabIndex = 1;
        lblName.Text = "Branch name";
        // 
        // txtName
        // 
        txtName.Location = new Point(20, 64);
        txtName.Name = "txtName";
        txtName.Size = new Size(360, 23);
        txtName.TabIndex = 2;
        // 
        // lblAddress
        // 
        lblAddress.AutoSize = true;
        lblAddress.Location = new Point(20, 96);
        lblAddress.Name = "lblAddress";
        lblAddress.TabIndex = 3;
        lblAddress.Text = "Address";
        // 
        // txtAddress
        // 
        txtAddress.Location = new Point(20, 116);
        txtAddress.Name = "txtAddress";
        txtAddress.Size = new Size(360, 23);
        txtAddress.TabIndex = 4;
        // 
        // lblError
        // 
        lblError.ForeColor = Color.FromArgb(176, 42, 42);
        lblError.Location = new Point(20, 144);
        lblError.Name = "lblError";
        lblError.Size = new Size(360, 22);
        lblError.TabIndex = 5;
        lblError.Text = "";
        // 
        // btnCancel
        // 
        btnCancel.DialogResult = DialogResult.Cancel;
        btnCancel.Location = new Point(154, 170);
        btnCancel.Name = "btnCancel";
        btnCancel.Size = new Size(110, 32);
        btnCancel.TabIndex = 6;
        btnCancel.Text = "Cancel";
        // 
        // btnAdd
        // 
        btnAdd.Location = new Point(270, 170);
        btnAdd.Name = "btnAdd";
        btnAdd.Size = new Size(110, 32);
        btnAdd.TabIndex = 7;
        btnAdd.Text = "Add branch";
        btnAdd.Click += btnAdd_Click;
        // 
        // AddBranchForm
        // 
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        AcceptButton = btnAdd;
        BackColor = Color.White;
        CancelButton = btnCancel;
        ClientSize = new Size(400, 214);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Add branch";
        Controls.Add(lblTenant);
        Controls.Add(lblName);
        Controls.Add(txtName);
        Controls.Add(lblAddress);
        Controls.Add(txtAddress);
        Controls.Add(lblError);
        Controls.Add(btnCancel);
        Controls.Add(btnAdd);
        Name = "AddBranchForm";
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Label lblTenant;
    private Label lblName;
    private TextBox txtName;
    private Label lblAddress;
    private TextBox txtAddress;
    private Label lblError;
    private Button btnCancel;
    private Button btnAdd;
}
