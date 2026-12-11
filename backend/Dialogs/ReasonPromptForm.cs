using NTA_CRMS.UI;
using NTA_CRMS.UI.Theme;

namespace NTA_CRMS.Dialogs;

/// <summary>Required-reason prompt (void reason, override reason, suspension reason).</summary>
public partial class ReasonPromptForm : Form
{
    public ReasonPromptForm(string title, string prompt, string confirmText, bool danger = false)
    {
        InitializeComponent();
        Skin.Attach(this);
        UiKit.FitPrompt(this, lblPrompt);   // a long question takes the lines it needs
        Text = title;
        lblPrompt.Text = prompt;
        btnOk.Text = confirmText;
        if (danger) UiKit.DangerButton(btnOk); else UiKit.Primary(btnOk);
        UiKit.Secondary(btnCancel);
    }

    public string Reason => txtReason.Text.Trim();

    /// <summary>Returns the reason, or null if cancelled.</summary>
    public static string? Ask(IWin32Window owner, string title, string prompt, string confirmText, bool danger = false)
    {
        using var form = new ReasonPromptForm(title, prompt, confirmText, danger);
        return form.ShowDialog(owner) == DialogResult.OK ? form.Reason : null;
    }

    private void btnOk_Click(object sender, EventArgs e)
    {
        if (Reason.Length == 0)
        {
            MessageBox.Show(this, "A reason is required.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            txtReason.Focus();
            return;
        }
        DialogResult = DialogResult.OK;
        Close();
    }
}
