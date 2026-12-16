using System.Diagnostics;

namespace NTA_CRMS.UI;

/// <summary>Saves an exported file where the user chooses, and offers to open it.</summary>
internal static class FileSaver
{
    /// <param name="saved">Runs once the file is written (a report export is then kept in the audit log).</param>
    public static void Save(IWin32Window? owner, string fileName, string extension, Func<byte[]> build, Action? saved = null)
    {
        using var dialog = new SaveFileDialog
        {
            FileName = fileName + extension,
            DefaultExt = extension,
            Filter = extension == ".pdf" ? "PDF document (*.pdf)|*.pdf" : "Excel workbook (*.xlsx)|*.xlsx",
            OverwritePrompt = true
        };
        if (dialog.ShowDialog(owner) != DialogResult.OK) return;
        try
        {
            Cursor.Current = Cursors.WaitCursor;
            File.WriteAllBytes(dialog.FileName, build());
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(owner, "The file couldn't be saved. If it is open in another program, close it there first.\n\n" + ex.Message, "Export", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        finally { Cursor.Current = Cursors.Default; }
        saved?.Invoke();
        if (!UiKit.Confirm(owner, $"Saved:\n{dialog.FileName}\n\nOpen it now?", "Export")) return;
        try { Process.Start(new ProcessStartInfo(dialog.FileName) { UseShellExecute = true }); }
        catch (Exception) { UiKit.ShowInfo(owner, "No program is set up to open this kind of file. It is saved at:\n" + dialog.FileName, "Export"); }
    }
}
