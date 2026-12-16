using System.Globalization;
using System.Runtime.CompilerServices;
using NTA_CRMS.UI.Theme;

namespace NTA_CRMS.UI;

/// <summary>
/// A date-range filter drawn as one carved field with a calendar icon ("Nov 1 – Nov 29", or "Any date"),
/// as in the version 3 design. The designer holds a plain Button; clicking it opens a small card with
/// quick ranges and a From and a To calendar. Apply uses the two dates; Any date clears the filter.
/// </summary>
internal sealed class DateRange
{
    private static readonly ConditionalWeakTable<Button, DateRange> Ranges = new();

    private readonly Button _button;
    private readonly string _anyText;
    private readonly Action _changed;
    private readonly bool _allowAny;

    private DateRange(Button button, string anyText, Action changed, bool allowAny)
    {
        _button = button;
        _anyText = anyText;
        _changed = changed;
        _allowAny = allowAny;
    }

    public DateOnly? From { get; private set; }

    public DateOnly? To { get; private set; }

    /// <summary>
    /// Turns <paramref name="button"/> into the range field. <paramref name="changed"/> runs after the user
    /// picks another range. Without <paramref name="allowAny"/> both dates are always set (a report's period).
    /// </summary>
    public static DateRange Attach(Button button, Action changed, DateOnly? from = null, DateOnly? to = null, string anyText = "Any date", bool allowAny = true)
    {
        var range = new DateRange(button, anyText, changed, allowAny) { From = from, To = to };
        Ranges.AddOrUpdate(button, range);
        if (Skin.On)
        {
            Skin.SetRole(button, Role.Field);
            Skin.Icon(button, Icons.Calendar);
        }
        button.TextAlign = ContentAlignment.MiddleLeft;
        button.UseMnemonic = false;
        button.Click += (_, _) => range.Open();
        range.Show();
        return range;
    }

    /// <summary>Sets the range from code; with <paramref name="raise"/> the screen is told, as after a pick.</summary>
    public void Set(DateOnly? from, DateOnly? to, bool raise = false)
    {
        if (from is { } a && to is { } b && b < a) (from, to) = (b, a);
        var changed = from != From || to != To;
        From = from;
        To = to;
        Show();
        if (!raise || !changed) return;
        GridPager.ToStartNear(_button);   // other dates: the list starts at page 1
        _changed();
    }

    private void Show()
    {
        _button.Text = Describe(From, To, _anyText);
        _button.ForeColor = From is null && To is null ? UiKit.Muted : UiKit.Ink;
        _button.Invalidate();
    }

    /// <summary>"Nov 1 – Nov 29" within this year, "Dec 1, 2025 – Jan 31, 2026" across years, "From Nov 1", "Until Nov 29".</summary>
    public static string Describe(DateOnly? from, DateOnly? to, string anyText)
    {
        var year = DateTime.Today.Year;
        var withYear = from is { } f && f.Year != year || to is { } t && t.Year != year;
        string Day(DateOnly d) => d.ToString(withYear ? "MMM d, yyyy" : "MMM d", CultureInfo.InvariantCulture);
        return (from, to) switch
        {
            (null, null) => anyText,
            ({ } a, null) => "From " + Day(a),
            (null, { } b) => "Until " + Day(b),
            ({ } a, { } b) when a == b => Day(a),
            ({ } a, { } b) => $"{Day(a)} – {Day(b)}"
        };
    }

    // ---- The card that opens under the field -------------------------------------------------

    private void Open()
    {
        var s = Skin.Scale(_button);
        int P(float px) => (int)Math.Round(px * s);
        var today = DateOnly.FromDateTime(DateTime.Today);
        var monthStart = new DateOnly(today.Year, today.Month, 1);

        var card = new Panel { Name = "pnlDateRange", BackColor = Skin.On ? Look.Current.Surface : SystemColors.Window };
        var from = new MonthCalendar { Name = "calFrom", MaxSelectionCount = 1, ShowWeekNumbers = false };
        var to = new MonthCalendar { Name = "calTo", MaxSelectionCount = 1, ShowWeekNumbers = false };
        from.SetDate((From ?? monthStart).ToDateTime(TimeOnly.MinValue));
        to.SetDate((To ?? today).ToDateTime(TimeOnly.MinValue));
        _ = from.Handle;   // a calendar sizes itself to its month once it exists
        _ = to.Handle;
        if (Skin.On && Look.Current.Dark)
        {
            NativeTheme.NightCalendar(from);
            NativeTheme.NightCalendar(to);
        }

        var pad = P(14);
        var gap = P(14);
        var cal = from.Size;
        var top = pad;

        // Quick ranges: one click picks and closes.
        var quick = new (string Text, DateOnly From, DateOnly To)[]
        {
            ("This month", monthStart, monthStart.AddMonths(1).AddDays(-1)),
            ("Last month", monthStart.AddMonths(-1), monthStart.AddDays(-1)),
            ("Last 30 days", today.AddDays(-29), today),
            ("This year", new DateOnly(today.Year, 1, 1), new DateOnly(today.Year, 12, 31))
        };
        var x = pad;
        var buttons = new List<Button>();
        foreach (var (text, a, b) in quick)
        {
            var preset = new Button { Text = text, UseMnemonic = false, Height = P(30), Location = new Point(x, top) };
            preset.Width = TextRenderer.MeasureText(text, SkinFonts.Ui(8.75f, UiWeight.SemiBold)).Width + P(22);
            UiKit.Secondary(preset);
            preset.Tag = (a, b);
            card.Controls.Add(preset);
            buttons.Add(preset);
            x += preset.Width + P(8);
        }
        top += P(30) + P(14);

        Label Caption(string text, int left) => new()
        {
            Text = text,
            AutoSize = false,
            Location = new Point(left, top),
            Size = new Size(cal.Width, P(18)),
            Font = new Font("Segoe UI", 7.5F, FontStyle.Bold),
            ForeColor = Skin.FieldCaption
        };
        var fromLabel = Caption("From", pad);
        var toLabel = Caption("To", pad + cal.Width + gap);
        if (Skin.On)
        {
            Skin.SetRole(fromLabel, Role.Eyebrow);
            Skin.SetRole(toLabel, Role.Eyebrow);
        }
        card.Controls.Add(fromLabel);
        card.Controls.Add(toLabel);
        top += P(22);

        from.Location = new Point(pad, top);
        to.Location = new Point(pad + cal.Width + gap, top);
        card.Controls.Add(from);
        card.Controls.Add(to);
        top += cal.Height + P(14);

        var width = Math.Max(pad * 2 + cal.Width * 2 + gap, x - P(8) + pad);
        var apply = new Button { Text = "Apply", Size = new Size(P(96), P(32)), Location = new Point(width - pad - P(96), top) };
        var any = new Button { Text = _anyText, UseMnemonic = false, Size = new Size(P(110), P(32)), Location = new Point(apply.Left - P(10) - P(110), top) };
        UiKit.Primary(apply);
        UiKit.Secondary(any);
        if (_allowAny) card.Controls.Add(any);
        card.Controls.Add(apply);
        card.Size = new Size(width, top + P(32) + pad);

        var host = new ToolStripControlHost(card) { Margin = Padding.Empty, Padding = Padding.Empty, AutoSize = false, Size = card.Size };
        var drop = new ToolStripDropDown { Padding = Padding.Empty, AutoClose = true, DropShadowEnabled = true };
        if (Skin.On) drop.BackColor = Look.Current.Surface;
        drop.Items.Add(host);

        void Pick(DateOnly? a, DateOnly? b)
        {
            drop.Close();
            Set(a, b, raise: true);
        }
        foreach (var preset in buttons)
            preset.Click += (_, _) =>
            {
                var (a, b) = ((DateOnly, DateOnly))preset.Tag!;
                Pick(a, b);
            };
        apply.Click += (_, _) => Pick(DateOnly.FromDateTime(from.SelectionStart), DateOnly.FromDateTime(to.SelectionStart));
        any.Click += (_, _) => Pick(null, null);
        drop.Closed += (_, _) =>
        {
            if (_button.IsHandleCreated && !_button.IsDisposed) _button.BeginInvoke(new Action(drop.Dispose));
            else drop.Dispose();
        };

        if (Skin.On) Skin.Apply(card);
        drop.Show(_button, new Point(0, _button.Height + P(6)));
        from.Focus();
    }
}
