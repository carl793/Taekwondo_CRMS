using System.Text.Json;
using System.Text.Json.Nodes;

namespace NTA_CRMS.UI.Theme;

/// <summary>
/// Display choices of the person using this PC (Windows user), kept in %LOCALAPPDATA%\NTA_CRMS\preferences.json
/// beside errors.log: they belong to the screen in front of the person, not to the club's data, so they are
/// never synced. Today it holds dark mode; the other settings of the menu can join it later.
/// A missing or unreadable file means the defaults (light).
/// </summary>
internal static class UiPreferences
{
    /// <summary>Where the choices are kept. The UI probe points it at a file of its own so tests never change the user's.</summary>
    internal static string FilePath { get; set; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NTA_CRMS", "preferences.json");

    /// <summary>Dark mode was chosen. Read once per start; <see cref="ThemeSwitch"/> keeps it up to date.</summary>
    public static bool Dark => Read()?["theme"] is JsonValue v && v.TryGetValue<string>(out var theme) && theme == "dark";

    public static void SaveDark(bool dark) => Write(o => o["theme"] = dark ? "dark" : "light");

    private static JsonObject? Read()
    {
        try
        {
            return File.Exists(FilePath) ? JsonNode.Parse(File.ReadAllText(FilePath)) as JsonObject : null;
        }
        catch
        {
            return null;   // unreadable: the defaults
        }
    }

    private static void Write(Action<JsonObject> change)
    {
        try
        {
            var o = Read() ?? new JsonObject();
            change(o);
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath, o.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
        }
        catch
        {
            // Best effort: the choice still applies until the app closes.
        }
    }
}
