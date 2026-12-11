using NTA_CRMS.UI;
using NTA_CRMS.UI.Theme;

namespace NTA_CRMS.Dialogs;

/// <summary>A date plus a required reason (e.g. correct a membership's start date).</summary>
public partial class DateReasonForm : Form
{
    private DateReasonForm(string title, string prompt, string dateLabel, DateOnly value)
    {
        InitializeComponent();
        Skin.Attach(this);
        UiKit.FitPrompt(this, lblPrompt);   // a long question takes the lines it needs
        Text = title;
        lblPrompt.Text = prompt;
        lblDate.Text = dateLabel;
        lblError.ForeColor = UiKit.Danger;
        UiKit.Primary(btnOk);
        UiKit.Secondary(btnCancel);
        UiKit.SetDate(dtpDate, value);
    }

    internal sealed record Answer(DateOnly Date, string Reason);

    internal static Answer? Ask(IWin32Window owner, string title, string prompt, string dateLabel, DateOnly value)
    {
        using var form = new DateReasonForm(title, prompt, dateLabel, value);
        return form.ShowDialog(owner) == DialogResult.OK ? new Answer(UiKit.ToDateOnly(form.dtpDate), form.txtReason.Text.Trim()) : null;
    }

    private void btnOk_Click(object? sender, EventArgs e)
    {
        if (txtReason.Text.Trim().Length == 0) { lblError.Text = "A reason is required."; txtReason.Focus(); return; }
        DialogResult = DialogResult.OK;
        Close();
    }
}
