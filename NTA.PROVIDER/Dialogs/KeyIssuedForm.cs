using NTA.APPLICATION.Provider;

namespace NTA.PROVIDER.Dialogs;

/// <summary>Shows a newly issued branch key exactly once (Master keeps only its hash).</summary>
public partial class KeyIssuedForm : Form
{
    internal KeyIssuedForm(IssuedKey issued)
    {
        InitializeComponent();
        lblIntro.Text = $"Branch key for {issued.CompanyName} — {issued.BranchName}. Enter it on that branch's workstation " +
                        "(sign-in screen → Activate). Publish it first with \"Sync Master to cloud\".";
        txtKey.Text = issued.Key;
    }

    private void btnCopy_Click(object? sender, EventArgs e)
    {
        Clipboard.SetText(txtKey.Text);
        btnCopy.Text = "Copied";
    }
}
