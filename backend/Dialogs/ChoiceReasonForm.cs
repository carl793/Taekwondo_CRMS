using NTA.APPLICATION.Common;
using NTA_CRMS.UI;
using NTA_CRMS.UI.Theme;

namespace NTA_CRMS.Dialogs;

/// <summary>One choice plus a reason (correct a belt, correct a result, change a discipline).</summary>
public partial class ChoiceReasonForm : Form
{
    private readonly bool _reasonRequired;

    private ChoiceReasonForm(string title, string prompt, string choiceLabel, IEnumerable<ListOption> options, object? selected, bool reasonRequired,
        string? reasonLabel = null, int reasonLength = 500)
    {
        _reasonRequired = reasonRequired;
        InitializeComponent();
        Skin.Attach(this);
        UiKit.FitPrompt(this, lblPrompt);   // a long question takes the lines it needs
        Text = title;
        if (reasonLabel is not null) lblReason.Text = reasonLabel;
        txtReason.MaxLength = reasonLength;
        lblPrompt.Text = prompt;
        lblChoice.Text = choiceLabel;
        lblError.ForeColor = UiKit.Danger;
        UiKit.Primary(btnOk);
        UiKit.Secondary(btnCancel);
        UiKit.Bind(cboChoice, options, selected);
        lblReason.Visible = txtReason.Visible = reasonRequired;
        if (reasonRequired) return;
        // No reason: pull the buttons up under the choice.
        lblError.Top = 130;
        btnOk.Top = btnCancel.Top = 138;
        ClientSize = new Size(ClientSize.Width, 184);
    }

    internal sealed record Answer(object Value, string Reason);

    internal static Answer? Ask(IWin32Window owner, string title, string prompt, string choiceLabel, IEnumerable<ListOption> options, object? selected = null, bool reasonRequired = true,
        string? reasonLabel = null, int reasonLength = 500)
    {
        using var form = new ChoiceReasonForm(title, prompt, choiceLabel, options, selected, reasonRequired, reasonLabel, reasonLength);
        return form.ShowDialog(owner) == DialogResult.OK ? new Answer(UiKit.Selected(form.cboChoice)!.Value!, form.txtReason.Text.Trim()) : null;
    }

    private void btnOk_Click(object? sender, EventArgs e)
    {
        if (UiKit.Selected(cboChoice)?.Value is null) { lblError.Text = "Choose one."; return; }
        if (_reasonRequired && txtReason.Text.Trim().Length == 0) { lblError.Text = _reasonRequired && lblReason.Text != "Reason *" ? "Please fill this in." : "A reason is required."; txtReason.Focus(); return; }
        DialogResult = DialogResult.OK;
        Close();
    }
}
