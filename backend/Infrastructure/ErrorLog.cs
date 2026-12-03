namespace NTA_CRMS.Infrastructure;

/// <summary>
/// Unexpected errors in full (where in the code, and why), so a problem seen once can be traced:
/// %LOCALAPPDATA%\NTA_CRMS\errors.log, newest last, kept under 1 MB (the older half is dropped).
/// The message box shows only the short message; this file has the rest. No personal data is added.
/// </summary>
internal static class ErrorLog
{
    /// <summary>Appends the error; returns the file's path, or null when it could not be written.</summary>
    public static string? Write(Exception ex)
    {
        try
        {
            var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NTA_CRMS");
            Directory.CreateDirectory(folder);
            var file = Path.Combine(folder, "errors.log");
            if (File.Exists(file) && new FileInfo(file).Length > 1_000_000)
            {
                var text = File.ReadAllText(file);
                File.WriteAllText(file, text[(text.Length / 2)..]);
            }
            File.AppendAllText(file, $"==== {DateTime.Now:yyyy-MM-dd HH:mm:ss} (app {Application.ProductVersion})\r\n{ex}\r\n\r\n");
            return file;
        }
        catch
        {
            return null;   // never let the error log cause an error
        }
    }
}
