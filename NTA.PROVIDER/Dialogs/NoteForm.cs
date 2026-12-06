namespace NTA.PROVIDER.Dialogs;

/// <summary>Asks for a short note: a decline reason (required) or an optional note with an approval.</summary>
public partial class NoteForm : Form
{
    private readonly bool _required;

    private NoteForm(string title, string prompt, string ok, bool required)
    {
        _required = required;
        InitializeComponent();
        Text = title;
        lblPrompt.Text = prompt;
        btnOk.Text = ok;
    }

    /// <summary>The note ("" when optional and left empty), or null when cancelled.</summary>
    internal static string? Ask(IWin32Window owner, string title, string prompt, string ok, bool required)
    {
        using var form = new NoteForm(title, prompt, ok, required);
        return form.ShowDialog(owner) == DialogResult.OK ? form.txtNote.Text.Trim() : null;
    }

    private void btnOk_Click(object? sender, EventArgs e)
    {
        if (_required && txtNote.Text.Trim().Length == 0)
        {
            lblError.Text = "A reason is required.";
            return;
        }
        DialogResult = DialogResult.OK;
        Close();
    }
}
