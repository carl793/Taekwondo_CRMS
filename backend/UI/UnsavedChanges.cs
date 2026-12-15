using System.Runtime.CompilerServices;
using System.Text;

namespace NTA_CRMS.UI;

/// <summary>
/// Asks before an edit dialog throws away what someone typed: Cancel, Esc or the X on a dialog whose fields
/// differ from when it opened asks "Close without saving?" (No is the default, so a quick Enter keeps the work).
/// A dialog closed by its save (DialogResult OK) never asks, and neither does one closed by code or by Windows.
/// The values are compared, not "was anything touched": typing a name and deleting it again closes quietly.
/// A dialog that fills itself in the background calls <see cref="Mark"/> once its data has arrived.
/// </summary>
internal static class UnsavedChanges
{
    /// <summary>The UI probe turns this off (its message-box watcher answers No, which would keep its dialogs open).</summary>
    public static bool Disabled { get; set; }

    private sealed class State { public string? Opened; }
    private static readonly ConditionalWeakTable<Form, State> States = new();

    public static void Guard(Form form)
    {
        if (States.TryGetValue(form, out _)) return;
        States.Add(form, new State());
        // After every Shown handler (some dialogs fill a field there).
        form.Shown += (_, _) => form.BeginInvoke(() => Mark(form));
        form.FormClosing += (_, e) =>
        {
            if (Disabled || e.Cancel || e.CloseReason != CloseReason.UserClosing) return;
            if (form.DialogResult == DialogResult.OK) return;   // saved
            if (!HasChanges(form)) return;
            var answer = MessageBox.Show(form, "Close without saving? What you entered here will be lost.",
                "Discard changes", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
            if (answer != DialogResult.Yes) e.Cancel = true;
        };
    }

    /// <summary>Takes the dialog's current values as its starting point (after it has filled itself).</summary>
    public static void Mark(Form form)
    {
        if (States.TryGetValue(form, out var state) && !form.IsDisposed) state.Opened = Read(form);
    }

    public static bool HasChanges(Form form) =>
        States.TryGetValue(form, out var state) && state.Opened is not null && Read(form) != state.Opened;

    /// <summary>Every editable value in the dialog, in control order, as one string.</summary>
    internal static string Read(Control root)
    {
        var text = new StringBuilder();
        Walk(root, text);
        return text.ToString();
    }

    private static void Walk(Control parent, StringBuilder text)
    {
        foreach (Control c in parent.Controls)
        {
            switch (c)
            {
                case TextBox { ReadOnly: false } t: text.Append('T').Append(t.Text); break;
                case ComboBox b: text.Append('C').Append(b.SelectedIndex).Append(b.Text); break;
                case NumericUpDown n: text.Append('N').Append(n.Text); break;   // the typed text: Value commits only on leaving
                case DateTimePicker d: text.Append('D').Append(d.Checked).Append(d.Value.ToString("O")); break;
                case CheckedListBox l: text.Append('L').AppendJoin(",", l.CheckedIndices.Cast<int>()); break;
                case ListBox l: text.Append('S').AppendJoin(",", l.SelectedIndices.Cast<int>()); break;
                case CheckBox k: text.Append('K').Append(k.CheckState); break;
                case RadioButton r: text.Append('R').Append(r.Checked); break;
                case DataGridView { ReadOnly: false } g:
                    text.Append('G').Append(g.Rows.Count);
                    foreach (DataGridViewRow row in g.Rows)
                        foreach (DataGridViewCell cell in row.Cells)
                            if (!cell.ReadOnly) text.Append('|').Append(cell.Value);
                    break;
            }
            text.Append('\u001f');
            if (c is not (DataGridView or UpDownBase)) Walk(c, text);
        }
    }
}
