using NTA_CRMS.UI;

namespace NTA_CRMS.Dialogs;

/// <summary>Date + time picker, used for Reschedule.</summary>
public partial class DateTimePromptForm : Form
{
    public DateTimePromptForm(string title, string prompt, DateTime initialLocal)
    {
        InitializeComponent();
        Text = title;
        lblPrompt.Text = prompt;
        dtpDate.MinDate = DateTime.Today;
        var start = initialLocal < DateTime.Now ? DateTime.Today.AddDays(1).AddHours(17) : initialLocal;
        dtpDate.Value = start.Date;
        dtpTime.Value = DateTime.Today.Add(start.TimeOfDay);
        UiKit.Primary(btnOk);
        UiKit.Secondary(btnCancel);
    }

    public DateTime SelectedLocal => UiKit.Combine(dtpDate, dtpTime);

    public static DateTime? Ask(IWin32Window owner, string title, string prompt, DateTime initialLocal)
    {
        using var form = new DateTimePromptForm(title, prompt, initialLocal);
        return form.ShowDialog(owner) == DialogResult.OK ? form.SelectedLocal : null;
    }

    private void btnOk_Click(object sender, EventArgs e)
    {
        if (SelectedLocal <= DateTime.Now)
        {
            MessageBox.Show(this, "Pick a date and time in the future.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        DialogResult = DialogResult.OK;
        Close();
    }
}
