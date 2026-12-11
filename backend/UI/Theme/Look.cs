using NTA_CRMS.Infrastructure;

namespace NTA_CRMS.UI.Theme;

/// <summary>One CSS-style box shadow: offset and blur radius in 96-DPI pixels, and its colour.</summary>
internal readonly record struct Shade(int Dx, int Dy, int Blur, Color Color);

/// <summary>How a selected module, tab or filter looks.</summary>
internal enum SelectionStyle
{
    /// <summary>Carved into the surface and tinted sage (version 3, approved).</summary>
    CarvedColour,
    /// <summary>Carved into the surface, no colour (version 2).</summary>
    CarvedNeutral,
    /// <summary>Raised out of the surface (version 1).</summary>
    Raised
}

/// <summary>
/// Design tokens of the neumorphic look, taken from docs/design/crms-redesign-v3.html (the :root block).
/// The setting Ui:Look (appsettings.json, appsettings.Local.json or User Secrets) picks the look:
///   "v3" (default, approved by the club on 2026-11-29), "v2" or "v1" (the earlier proposals, kept so
///   the look can be reverted), or "classic" (no skin: the plain look from before the overhaul).
/// Version 3 only: Ui:Vivid (default 2.1, 1 to 3) makes the accents more colourful (the near-white surfaces much
/// less), and Ui:Contrast (default 1.4, 1 to 2) spreads the colours away from the page's lightness, for screens
/// that show them pale. Ui:Vivid = 1 with Ui:Contrast = 1 draws exactly the design page's colours.
/// Everything is lit from the top left. Sizes are 96-DPI pixels; the skin scales them per screen.
/// Dark mode (2026-12-06, version 3 only): the same look in night colours, chosen in the main window's settings
/// menu and remembered for this Windows user (<see cref="UiPreferences"/>). <see cref="ThemeSwitch"/> swaps
/// <see cref="Current"/> while the app runs.
/// </summary>
internal sealed class Look
{
    public static Look Current { get; private set; } = Create(Setting(), UiPreferences.Dark);

    /// <summary>The look as it will be after a switch to dark or light (<see cref="ThemeSwitch"/> makes it current).</summary>
    internal static Look Make(bool dark) => Create(Setting(), dark);

    /// <summary>Makes <paramref name="look"/> the current look. Only <see cref="ThemeSwitch"/> calls this.</summary>
    internal static void Use(Look look) => Current = look;

    /// <summary>Night colours (dark mode). Version 3 only; the earlier looks and the classic look stay light.</summary>
    public bool Dark { get; private set; }

    /// <summary>Dark mode is offered with the approved look (version 3).</summary>
    public bool CanBeDark => Name == "v3";

    /// <summary>Ui:Look, or the default when the settings can't be read (e.g. inside the Visual Studio designer).</summary>
    private static string? Setting()
    {
        try
        {
            return AppConfig.Configuration["Ui:Look"];
        }
        catch
        {
            return null;
        }
    }

    public string Name = "v3";
    public bool Skinned => Name != "classic";

    // ---- Palette (the club's): primary ink, secondary sage, tertiary sand, accent clay, background paper
    public Color Ink = Hex("#2E3A2F");
    public Color Sage = Hex("#6B7F5B");
    public Color Sand = Hex("#D9C9B2");
    public Color Clay = Hex("#C96F4F");
    public Color Paper = Hex("#F8F6EE");
    /// <summary>Text and icons on the primary (dark green) face and on ticked boxes: paper by day, deep ink at night.</summary>
    public Color OnPrimary = Hex("#F8F6EE");
    /// <summary>Menus, drop-down lists and calendars: paper by day, a raised dark card at night.</summary>
    public Color Popup = Hex("#F8F6EE");

    // ---- Surfaces and light
    public Color Surface = Hex("#E7DDCD");
    public Color Floor = Hex("#DDD2BF");
    public Color Hi = Hex("#FFFDF8");
    public Color Lo = Hex("#C7B9A1");
    public Color LoDeep = Hex("#AA987C");

    // ---- Text
    public Color Ink2 = Hex("#535E4E");       // muted text, 5.1:1 on the surface
    public Color ClayInk = Hex("#8A412D");    // warnings and destructive buttons, 4.9:1 on the darkest face
    public Color Eyebrow = Hex("#4E5F43");    // small uppercase labels, 4.6:1 or better on every face
    public bool Emboss = true;                // titles, big numbers and selections get a 1px light edge

    // ---- Faces (raised surfaces): gradient at 145deg, large panels at 160deg
    public Color FaceA = Hex("#F1E9DB"), FaceB = Hex("#DDD2BE");
    public Color FaceLgA = Hex("#ECE3D4"), FaceLgB = Hex("#E1D7C5");
    public bool Bevel = true;
    public Color BevelHi = Alpha("#FFFDF8", 0.75), BevelLo = Alpha("#2E3A2F", 0.08);

    // ---- Depth (box shadows)
    public Shade[] Raise = [], RaiseSm = [], RaiseHover = [], Inset = [], InsetSm = [], Carve = [];
    /// <summary>Input wells: a tighter inset, so the shading stays in the rim a text box leaves visible.</summary>
    public Shade[] Well = [];

    // ---- Primary button
    public Color PrimaryA = Hex("#4B5E4C"), PrimaryB = Hex("#222C23");
    public Shade[] PrimaryInner = [new(1, 1, 0, Alpha("#FFFFFF", 0.20))];

    // ---- Selections
    public SelectionStyle Selection = SelectionStyle.CarvedColour;
    public Color SelA = Hex("#B8C2A2"), SelB = Hex("#CDD5BB");
    public Shade[] SelShade = [new(2, 2, 0, Alpha("#2E3A2F", 0.18)), new(6, 6, 10, Hex("#93A07E")), new(-5, -5, 9, Alpha("#FFFDF8", 0.8))];
    public bool SelHeavy = true;              // selected text in the heaviest weight (v1: semibold)
    public Color RowSelA = Hex("#C9D0B6"), RowSelB = Hex("#DADFCB");
    public Shade[] RowSelShade = [new(2, 2, 0, Alpha("#2E3A2F", 0.14)), new(5, 5, 9, Hex("#A2AE8E")), new(-4, -4, 8, Alpha("#FFFDF8", 0.8))];
    public bool TrackRaised = true;           // segmented controls: raised track (v1: carved track)
    public Color NavIcon = Hex("#6B7F5B"), NavOnIcon = Hex("#2E3A2F");

    // ---- Chips, badges, counters
    public Color ChipBg = Hex("#DCCCB2"), ChipInk = Hex("#2E3A2F");
    public Color WarnBg = Hex("#EDCFBE"), WarnInk = Hex("#8A412D");
    public Color BadgeA = Hex("#AE583D"), BadgeB = Hex("#93452F");
    public Color CountBg = Hex("#DCCCB2"), HotBg = Hex("#EDCFBE");

    // ---- Brand and icons
    // The belt alone, larger, in ink (Angga, 2026-11-30: no dark tile around it); true puts it back on the tile.
    public bool LogoTile = false;
    public Color BrandInk = Hex("#2E3A2F");
    public bool IconWell = true;              // card icons sit in a round sage well
    public Color IconWellBg = Hex("#D5DBC4"), IconWellInk = Hex("#4E5F43");
    public Color ToggleA = Hex("#7A8E69"), ToggleB = Hex("#5D6F4F");

    // ---- Charts
    public Color ChartMain = Hex("#6B7F5B"), ChartLight = Hex("#C2B39A");

    /// <summary>Hairline between table rows: ink at 10% over the surface.</summary>
    public Color Rule => Mix(Ink, Surface, 0.10);
    /// <summary>The 1px edge under embossed text: light (85% over the surface) by day, a dark drop at night.</summary>
    public Color EmbossInk => Dark ? Mix(Lo, Surface, 0.9) : Mix(Hi, Surface, 0.85);
    public Color SelMid => Mix(SelA, SelB, 0.5);
    public Color RowSelMid => Mix(RowSelA, RowSelB, 0.5);

    private Look() { }

    /// <summary>
    /// How much more colourful than the design page version 3 is drawn (Ui:Vivid; 1 = exactly the page).
    /// Angga, 2026-12-01: on a phone the page looked cream with clear accents, but the laptop's older IPS
    /// panel showed the same colours pale and grey. 1.9 (everything alike) was "too strong, it should still be
    /// white"; 1.5 was "still too pale and lifeless, and it hurts the eye a little" (2026-12-02). Now the
    /// near-white surfaces get only 40% of the boost (they stay light) and the accents all of it: default 1.8.
    /// </summary>
    public double Vivid { get; private set; } = 1;
    public const double DefaultVivid = 2.1;   // Angga picked option C on their laptop (2026-12-02)

    /// <summary>
    /// How far every colour moves away from the page's lightness (Ui:Contrast; 1 = as designed). On a panel with
    /// little contrast, muted text on cream and soft shadows blur together, which tires the eye and looks flat.
    /// The default 1.25 spreads shadows, faces and selections by 25% and text by a quarter of that, so the text
    /// is crisper (muted text 5.95:1 instead of 5.05:1) and the cards stand out, while the page stays light.
    /// </summary>
    public double Contrast { get; private set; } = 1;
    public const double DefaultContrast = 1.4;   // option C: muted text 6.5:1, small labels 5.7:1

    /// <summary>The page's own lightness (OKLab L of the designed surface), what <see cref="Contrast"/> spreads from.</summary>
    private double _pageLightness;

    private static Look Create(string? name, bool dark)
    {
        var look = new Look();
        look.SetDepth();
        switch ((name ?? "v3").Trim().ToLowerInvariant())
        {
            case "classic" or "off" or "plain":
                look.Name = "classic";
                break;
            case "v2":
                look.ApplyV2();
                break;
            case "v1":
                look.ApplyV1();
                break;
            default:
                if (dark) look.ApplyDark();
                else look.ApplyVivid(Setting("Ui:Vivid", DefaultVivid, 1, 3), Setting("Ui:Contrast", DefaultContrast, 1, 2));
                break;
        }
        return look;
    }

    /// <summary>
    /// Version 3 at night (2026-12-06): a warm olive-charcoal surface lit from the top left like the day look (faint
    /// light edge, deep shadow), paper-coloured text, sage selections and a light sage primary button with dark text.
    /// Drawn as designed: Ui:Vivid and Ui:Contrast tune the day colours for Angga's laptop and are not applied here.
    /// Contrast, computed: text 9.1:1 or more on every face, muted text 5.8:1, small labels 6.1:1, clay text 5.6:1,
    /// selected text 5.7:1, primary button text 6.1:1, chips 7.7:1 (warning chips 6.3:1).
    /// </summary>
    private void ApplyDark()
    {
        Dark = true;
        Vivid = 1;
        Contrast = 1;
        Ink = Hex("#EAE4D3"); Sage = Hex("#93AB7E"); Sand = Hex("#D9C9B2"); Clay = Hex("#DA8463");
        Paper = Hex("#F8F6EE"); OnPrimary = Hex("#1A2018"); Popup = Hex("#363C33");
        Surface = Hex("#2A2F29"); Floor = Hex("#232722"); Hi = Hex("#3A4137"); Lo = Hex("#141713"); LoDeep = Hex("#0D0F0C");
        Ink2 = Hex("#B5BCA8"); ClayInk = Hex("#F0A385"); Eyebrow = Hex("#AFC39A");
        FaceA = Hex("#353B32"); FaceB = Hex("#272B25"); FaceLgA = Hex("#323830"); FaceLgB = Hex("#2A2F28");
        BevelHi = Alpha("#FFFFFF", 0.07); BevelLo = Alpha("#000000", 0.35);
        PrimaryA = Hex("#B9CBA4"); PrimaryB = Hex("#8EA475");
        PrimaryInner = [new(1, 1, 0, Alpha("#FFFFFF", 0.30))];
        SelA = Hex("#3D4A36"); SelB = Hex("#4B5A42");
        SelShade = [new(2, 2, 0, Alpha("#000000", 0.40)), new(6, 6, 10, Hex("#1C2218")), new(-5, -5, 9, Alpha("#62735A", 0.55))];
        RowSelA = Hex("#3F4D38"); RowSelB = Hex("#4C5B44");
        RowSelShade = [new(2, 2, 0, Alpha("#000000", 0.32)), new(5, 5, 9, Hex("#1F261B")), new(-4, -4, 8, Alpha("#62735A", 0.5))];
        NavIcon = Hex("#A3B78E"); NavOnIcon = Ink;
        ChipBg = Hex("#4A4337"); ChipInk = Ink;
        WarnBg = Hex("#5E3528"); WarnInk = Hex("#F7BDA4");
        BadgeA = Hex("#AE583D"); BadgeB = Hex("#93452F");
        CountBg = ChipBg; HotBg = WarnBg;
        BrandInk = Hex("#E2D3B8");
        IconWellBg = Hex("#3A4533"); IconWellInk = Hex("#B4C89E");
        ToggleA = Hex("#A9BE93"); ToggleB = Hex("#849A6E");
        ChartMain = Hex("#AAC687"); ChartLight = Hex("#8A7E6A");
        _pageLightness = ToOklab(Surface).L;
        SetDepth();
    }

    private static double Setting(string key, double fallback, double min, double max)
    {
        try
        {
            var text = AppConfig.Configuration[key];
            return double.TryParse(text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v)
                ? Math.Clamp(v, min, max) : fallback;
        }
        catch
        {
            return fallback;   // e.g. inside the Visual Studio designer
        }
    }

    /// <summary>Every colour of the look made more colourful and spread in lightness; then the shadows are rebuilt from them.</summary>
    private void ApplyVivid(double k, double contrast)
    {
        Vivid = k;
        Contrast = contrast;
        _pageLightness = ToOklab(Surface).L;
        if (k <= 1.001 && contrast <= 1.001) return;
        foreach (var field in typeof(Look).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance))
            if (field.FieldType == typeof(Color)) field.SetValue(this, Adjust((Color)field.GetValue(this)!));
        SelShade = SelShade.Select(s => s with { Color = Adjust(s.Color) }).ToArray();
        RowSelShade = RowSelShade.Select(s => s with { Color = Adjust(s.Color) }).ToArray();
        SetDepth();   // Raise, Inset, Carve and the bevel are made from Lo, Hi, LoDeep and Ink
    }

    /// <summary>A hex colour (the report graphs), adjusted like the rest of the look.</summary>
    public string Boosted(string hex) => Vivid <= 1.001 && Contrast <= 1.001 ? hex : ColorTranslator.ToHtml(Adjust(ColorTranslator.FromHtml(hex)));

    /// <summary>One colour of this look: more colour (<see cref="Vivid"/>) and moved away from the page's lightness (<see cref="Contrast"/>).</summary>
    public Color Adjust(Color c)
    {
        if (c.A == 0) return c;
        var (l, a, b) = ToOklab(c);
        var distance = l - _pageLightness;
        if (Math.Abs(distance) > 0.015)
        {
            // Shadows, faces and selections (close to the page) move the full amount; text and accents a quarter of it.
            var spread = Math.Abs(distance) < 0.25 ? Contrast : 1 + (Contrast - 1) * 0.35;
            l = Math.Clamp(_pageLightness + distance * spread, 0.16, 0.995);
        }
        return Boost(c.A, l, a, b, Vivid);
    }

    private NTA.DOCUMENTS.ChartStyle? _charts;

    /// <summary>The report graphs on screen in this look's colours (exports keep the print style).</summary>
    public NTA.DOCUMENTS.ChartStyle Charts => _charts ??= MakeCharts();

    private NTA.DOCUMENTS.ChartStyle MakeCharts()
    {
        var app = NTA.DOCUMENTS.ChartStyle.App;
        if (Dark)
        {
            // Night colours for the same meanings. Checked by computation on the dark card: every mark 3.2:1 or more;
            // the pairs drawn together stay apart for colour-blind readers (OKLab distance 7.5 or more under protan,
            // deutan and tritan simulation), and every graph also has its legend, value labels and table.
            const string green = "#AAC687", paper = "#E6DFCC", sand = "#8A7E6A", clay = "#DC896C", slate = "#7F9DB8";
            return new NTA.DOCUMENTS.ChartStyle
            {
                Background = null, Ink = "#EAE4D3", Muted = "#B5BCA8", Grid = "#EAE4D3", GridAlpha = 0.12, Axis = "#4A5146",
                Default = green, LegendBelow = app.LegendBelow, OnMark = "#1A2018",
                Series = new(StringComparer.OrdinalIgnoreCase)
                {
                    ["Collected"] = green, ["Leads"] = green, ["Let-ins"] = paper, ["Athletes"] = paper,
                    ["Flagged"] = clay, ["Recovered"] = green, ["Passed"] = paper, ["Failed"] = sand,
                    ["Membership"] = green, ["Walk-in"] = sand, ["Promotion Test"] = paper, ["Tournament"] = slate,
                    ["Active"] = green, ["Expires within 7 days"] = clay, ["Expired"] = sand, ["Suspended"] = paper
                }
            };
        }
        if (Vivid <= 1.001 && Contrast <= 1.001) return app;
        return new NTA.DOCUMENTS.ChartStyle
        {
            Background = app.Background, Ink = Boosted(app.Ink), Muted = Boosted(app.Muted), Grid = Boosted(app.Grid), GridAlpha = app.GridAlpha,
            Axis = Boosted(app.Axis), Default = Boosted(app.Default), LegendBelow = app.LegendBelow, OnMark = app.OnMark,
            Series = app.Series.ToDictionary(p => p.Key, p => Boosted(p.Value), StringComparer.OrdinalIgnoreCase)
        };
    }

    /// <summary>
    /// More colour at lightness <paramref name="l"/>: the chroma in OKLCH is multiplied (near-white surfaces by 40% of
    /// the amount, accents fully, colours that are already strong less), and pulled back until it fits in sRGB.
    /// </summary>
    private static Color Boost(int alpha, double l, double a, double b, double k)
    {
        var chroma = Math.Sqrt(a * a + b * b);
        var weight = chroma < 0.03 ? 0.4 : chroma < 0.045 ? 0.4 + (chroma - 0.03) / 0.015 * 0.6 : chroma <= 0.08 ? 1 : Math.Max(0.35, 1 - (chroma - 0.08) / 0.06);
        var f = chroma < 1e-4 ? 1 : 1 + (k - 1) * weight;
        for (var i = 0; i < 60; i++)
        {
            var (r, g, bl) = FromOklab(l, a * f, b * f);
            if (r is >= -0.5 and <= 255.5 && g is >= -0.5 and <= 255.5 && bl is >= -0.5 and <= 255.5)
                return Color.FromArgb(alpha, Byte(r), Byte(g), Byte(bl));
            f *= 0.9;   // out of sRGB: less colour until it fits (down to grey at that lightness)
        }
        var (gr, gg, gb) = FromOklab(l, 0, 0);
        return Color.FromArgb(alpha, Byte(gr), Byte(gg), Byte(gb));
    }

    private static int Byte(double v) => (int)Math.Round(Math.Clamp(v, 0, 255));

    private static double ToLinear(int v)
    {
        var c = v / 255.0;
        return c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
    }

    private static double FromLinear(double c) => 255 * (c <= 0.0031308 ? 12.92 * c : 1.055 * Math.Pow(c, 1 / 2.4) - 0.055);

    private static (double L, double A, double B) ToOklab(Color c)
    {
        double r = ToLinear(c.R), g = ToLinear(c.G), b = ToLinear(c.B);
        var l = Math.Cbrt(0.4122214708 * r + 0.5363325363 * g + 0.0514459929 * b);
        var m = Math.Cbrt(0.2119034982 * r + 0.6806995451 * g + 0.1073969566 * b);
        var s = Math.Cbrt(0.0883024619 * r + 0.2817188376 * g + 0.6299787005 * b);
        return (0.2104542553 * l + 0.7936177850 * m - 0.0040720468 * s,
                1.9779984951 * l - 2.4285922050 * m + 0.4505937099 * s,
                0.0259040371 * l + 0.7827717662 * m - 0.8086757660 * s);
    }

    private static (double R, double G, double B) FromOklab(double L, double a, double b)
    {
        var l = Math.Pow(L + 0.3963377774 * a + 0.2158037573 * b, 3);
        var m = Math.Pow(L - 0.1055613458 * a - 0.0638541728 * b, 3);
        var s = Math.Pow(L - 0.0894841775 * a - 1.2914855480 * b, 3);
        return (FromLinear(4.0767416621 * l - 3.3077115913 * m + 0.2309699292 * s),
                FromLinear(-1.2684380046 * l + 2.6097574011 * m - 0.3413193965 * s),
                FromLinear(-0.0041960863 * l - 0.7034186147 * m + 1.7076147010 * s));
    }

    private void SetDepth()
    {
        var bevel = Bevel ? new[] { new Shade(1, 1, 0, BevelHi), new Shade(-1, -1, 0, BevelLo) } : [];
        Raise = [new(10, 10, 22, Lo), new(-9, -9, 20, Hi)];
        RaiseSm = [new(5, 5, 11, Lo), new(-5, -5, 11, Hi)];
        RaiseHover = [new(7, 7, 14, Lo), new(-7, -7, 14, Hi)];
        Inset = [new(7, 7, 14, Lo), new(-7, -7, 14, Hi)];
        InsetSm = [new(3, 3, 7, Lo), new(-3, -3, 7, Hi)];
        Well = [new(2, 2, 5, Lo), new(-2, -2, 5, Hi)];
        Carve = [new(2, 2, 0, Alpha(Ink, 0.16)), new(7, 7, 11, LoDeep), new(-6, -6, 10, Hi)];
        BevelShades = bevel;
    }

    /// <summary>The 1px inner edge of every raised face (light top-left, dark bottom-right).</summary>
    public Shade[] BevelShades = [];

    private void ApplyV2()
    {
        Name = "v2";
        Surface = Hex("#E6E0D3"); Floor = Hex("#DBD3C3"); Hi = Hex("#FFFFFF"); Lo = Hex("#C2B7A2"); LoDeep = Hex("#A99C83");
        ClayInk = Hex("#974A34");
        FaceA = Hex("#EFEAE0"); FaceB = Hex("#DCD5C6"); FaceLgA = Hex("#EAE5DA"); FaceLgB = Hex("#E0D9CA");
        BevelHi = Alpha("#FFFFFF", 0.7); BevelLo = Alpha("#2E3A2F", 0.07);
        PrimaryA = Hex("#435444"); PrimaryB = Hex("#212A22");
        SetDepth();
        Carve = [new(2, 2, 0, Alpha(Ink, 0.14)), new(7, 7, 11, LoDeep), new(-6, -6, 10, Hi)];
        Selection = SelectionStyle.CarvedNeutral;
        SelA = SelB = Floor; SelShade = Carve;
        RowSelA = RowSelB = Floor; RowSelShade = Carve;
        NavIcon = Ink2; NavOnIcon = Sage;
        Eyebrow = Ink2;
        ChipBg = Color.Transparent; ChipInk = Ink2; WarnBg = Color.Transparent; WarnInk = ClayInk;
        BadgeA = BadgeB = Clay; CountBg = HotBg = Color.Transparent;
        LogoTile = false; BrandInk = Ink;
        IconWell = false; IconWellInk = Sage;
    }

    private void ApplyV1()
    {
        Name = "v1";
        Surface = Hex("#EEE9DD"); Floor = Surface; Hi = Hex("#FFFFFF"); Lo = Hex("#CFC6B3"); LoDeep = Lo;
        Ink2 = Hex("#5B6655"); ClayInk = Hex("#A2513A");
        FaceA = FaceB = FaceLgA = FaceLgB = Surface;
        Bevel = false; Emboss = false;
        SetDepth();
        Raise = [new(6, 6, 14, Lo), new(-6, -6, 14, Hi)];
        RaiseSm = [new(3, 3, 7, Lo), new(-3, -3, 7, Hi)];
        RaiseHover = [new(4, 4, 9, Lo), new(-4, -4, 9, Hi)];
        Inset = [new(4, 4, 9, Lo), new(-4, -4, 9, Hi)];
        InsetSm = [new(2, 2, 5, Lo), new(-2, -2, 5, Hi)];
        Well = InsetSm;
        Carve = InsetSm;
        PrimaryA = Hex("#3B4A3C"); PrimaryB = Hex("#252F26"); PrimaryInner = [];
        Selection = SelectionStyle.Raised; SelHeavy = false;
        SelA = SelB = Surface; SelShade = [];
        TrackRaised = false;
        RowSelA = RowSelB = Mix(Color.White, Surface, 0.55); RowSelShade = [];
        NavIcon = Ink2; NavOnIcon = Sage;
        Eyebrow = Ink2;
        ChipBg = Color.Transparent; ChipInk = Ink2; WarnBg = Color.Transparent; WarnInk = ClayInk;
        BadgeA = BadgeB = Clay; CountBg = HotBg = Color.Transparent;
        LogoTile = false; BrandInk = Ink;
        IconWell = false; IconWellInk = Sage;
    }

    // ---- Colour helpers --------------------------------------------------------------------

    public static Color Hex(string hex) => ColorTranslator.FromHtml(hex);

    public static Color Alpha(string hex, double alpha) => Alpha(Hex(hex), alpha);

    public static Color Alpha(Color c, double alpha) => Color.FromArgb((int)Math.Round(255 * alpha), c.R, c.G, c.B);

    /// <summary><paramref name="top"/> laid over <paramref name="bottom"/> at <paramref name="amount"/> (0..1).</summary>
    public static Color Mix(Color top, Color bottom, double amount) => Color.FromArgb(
        (int)Math.Round(top.R * amount + bottom.R * (1 - amount)),
        (int)Math.Round(top.G * amount + bottom.G * (1 - amount)),
        (int)Math.Round(top.B * amount + bottom.B * (1 - amount)));
}
