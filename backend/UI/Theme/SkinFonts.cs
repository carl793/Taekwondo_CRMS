using System.Drawing.Text;
using System.Reflection;
using System.Runtime.InteropServices;

namespace NTA_CRMS.UI.Theme;

/// <summary>
/// The two typefaces the club chose, shipped inside the app (UI/Fonts, SIL Open Font License; see
/// UI/Fonts/FONTS.md): Bricolage Grotesque for the interface, Atkinson Hyperlegible for tables, records
/// and amounts. Each font is registered twice: with GDI+ (painted text) and with GDI (text boxes,
/// tables, labels), privately for this process. If loading fails, Segoe UI stands in.
/// </summary>
internal static class SkinFonts
{
    public const string Text = "Bricolage Grotesque";
    public const string TextSemiBold = "Bricolage Grotesque SemiBold";
    public const string TextExtraBold = "Bricolage Grotesque ExtraBold";
    public const string Display = "Bricolage Grotesque Display";
    public const string Data = "Atkinson Hyperlegible";

    private static readonly Dictionary<string, FontFamily> Families = new();
    private static readonly List<PrivateFontCollection> Collections = new();   // kept alive with the fonts
    private static readonly Dictionary<(string, float, FontStyle), Font> Cache = new();

    static SkinFonts()
    {
        try
        {
            Load();
        }
        catch
        {
            // Segoe UI stands in (see Get).
        }
    }

    /// <summary>True when every family loaded.</summary>
    public static bool Loaded => Families.Count == 5;

    private static void Load()
    {
        var assembly = Assembly.GetExecutingAssembly();
        // One collection per family: GDI+ silently refuses fonts added to a collection after one of its
        // families gained a second style (Atkinson Hyperlegible Regular + Bold share one family).
        var groups = assembly.GetManifestResourceNames()
            .Where(n => n.StartsWith("NTA_CRMS.Fonts.", StringComparison.Ordinal) && n.EndsWith(".ttf", StringComparison.OrdinalIgnoreCase))
            .GroupBy(n => n.Contains("Atkinson", StringComparison.Ordinal) ? "Atkinson" : n);
        foreach (var group in groups)
        {
            var collection = new PrivateFontCollection();
            foreach (var resource in group.OrderBy(n => n.Contains("Bold", StringComparison.Ordinal)))
            {
                using var stream = assembly.GetManifestResourceStream(resource)!;
                var bytes = new byte[stream.Length];
                stream.ReadExactly(bytes);
                // GDI+ reads memory fonts lazily, so this block stays allocated for the life of the process.
                var memory = Marshal.AllocCoTaskMem(bytes.Length);
                Marshal.Copy(bytes, 0, memory, bytes.Length);
                collection.AddMemoryFont(memory, bytes.Length);
                uint installed = 0;
                AddFontMemResourceEx(memory, (uint)bytes.Length, IntPtr.Zero, ref installed);
            }
            Collections.Add(collection);
            foreach (var family in collection.Families) Families[family.Name] = family;
        }
    }

    /// <summary>Interface text (Bricolage Grotesque) in one of its three weights.</summary>
    public static Font Ui(float points, UiWeight weight = UiWeight.Regular) => weight switch
    {
        UiWeight.SemiBold => Get(TextSemiBold, points),
        UiWeight.ExtraBold => Get(TextExtraBold, points),
        _ => Get(Text, points)
    };

    /// <summary>Page titles and big numbers (Bricolage Grotesque, display optical size, extra bold).</summary>
    public static Font Title(float points) => Get(Display, points);

    /// <summary>Tables, records, amounts and form fields (Atkinson Hyperlegible).</summary>
    public static Font Records(float points, bool bold = false) => Get(Data, points, bold ? FontStyle.Bold : FontStyle.Regular);

    /// <summary>True when <paramref name="font"/> is one of the skin's own typefaces.</summary>
    public static bool IsSkinFont(Font font) =>
        font.Name is Text or TextSemiBold or TextExtraBold or Display or Data;

    private static Font Get(string family, float points, FontStyle style = FontStyle.Regular)
    {
        points = (float)Math.Round(points * 4, MidpointRounding.AwayFromZero) / 4f;
        var key = (family, points, style);
        if (Cache.TryGetValue(key, out var font)) return font;
        if (Families.TryGetValue(family, out var loaded))
        {
            font = new Font(loaded, points, style, GraphicsUnit.Point);
        }
        else
        {
            var bold = style == FontStyle.Bold || family is TextSemiBold or TextExtraBold or Display;
            font = new Font("Segoe UI", points, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Point);
        }
        Cache[key] = font;   // shared by many controls: never disposed
        return font;
    }

    [DllImport("gdi32.dll")]
    private static extern IntPtr AddFontMemResourceEx(IntPtr pbFont, uint cbFont, IntPtr pdv, ref uint pcFonts);
}

internal enum UiWeight
{
    Regular,
    SemiBold,
    ExtraBold
}
