namespace NTA_CRMS.UI;

/// <summary>
/// The athlete cards of the Cards views (Athlete records, Attendance): near square, everything centred
/// (initials, name, belt, membership chip, then a few short lines), and sized so each row fills the
/// width evenly (Angga, 2026-11-30: the old wide cards left empty space on the right).
/// </summary>
internal static class AthleteCards
{
    private const int Gap = 16, MinWidth = 196, Pad = 10;

    /// <summary>One card. <paramref name="lines"/> are the short muted lines under the chip.</summary>
    public static Panel Build(string name, string belt, string status, IEnumerable<string> lines, Color back, EventHandler open)
    {
        var card = new Panel { BackColor = back, BorderStyle = BorderStyle.FixedSingle, Cursor = Cursors.Hand, Margin = new Padding(Gap / 2, 0, Gap / 2, Gap) };
        var avatar = new Label
        {
            Text = Initials(name),
            Size = new Size(44, 44),
            TextAlign = ContentAlignment.MiddleCenter,
            BackColor = UiKit.Canvas,
            ForeColor = UiKit.Ink,
            Font = new Font("Segoe UI", 9.75F, FontStyle.Bold)
        };
        if (Theme.Skin.On) Theme.Skin.SetRole(avatar, Theme.Role.Avatar);
        var title = Line(name, UiKit.Ink, bold: true);
        var beltLine = Line(belt.Length > 0 ? belt + " belt" : "", UiKit.Muted);
        var chip = UiKit.Badge(status, status);
        var rest = lines.Where(l => l.Length > 0).Select(l => Line(l, UiKit.Muted)).ToList();
        card.Controls.AddRange([avatar, title, beltLine, chip, .. rest]);
        card.Height = 158 + 18 * rest.Count;
        card.Tag = new Layout(avatar, title, beltLine, chip, rest);
        card.Click += open;
        foreach (Control child in card.Controls)
        {
            child.Click += open;
            child.Cursor = Cursors.Hand;
        }
        return card;
    }

    private sealed record Layout(Label Avatar, Label Title, Label Belt, Label Chip, List<Label> Lines);

    private static Label Line(string text, Color ink, bool bold = false) => new()
    {
        Text = text,
        UseMnemonic = false,
        AutoSize = false,
        AutoEllipsis = true,
        TextAlign = ContentAlignment.MiddleCenter,
        ForeColor = ink,
        Height = bold ? 22 : 18,
        Font = bold ? new Font("Segoe UI", 10F, FontStyle.Bold) : new Font("Segoe UI", 9F)
    };

    /// <summary>Sizes every card so the row fills <paramref name="flow"/>'s width, then centres each card's parts.</summary>
    public static void Fit(FlowLayoutPanel flow)
    {
        var cards = flow.Controls.OfType<Panel>().Where(p => p.Tag is Layout).ToList();
        if (cards.Count == 0) return;
        var room = flow.ClientSize.Width - flow.Padding.Horizontal - SystemInformation.VerticalScrollBarWidth - 2;
        var columns = Math.Max(1, room / (MinWidth + Gap));
        var width = Math.Max(MinWidth - 20, room / columns - Gap);
        flow.SuspendLayout();
        foreach (var card in cards)
        {
            card.Width = width;
            Arrange(card, width);
        }
        flow.ResumeLayout();
    }

    private static void Arrange(Panel card, int width)
    {
        var l = (Layout)card.Tag!;
        var inner = width - 2 * Pad - 2;
        l.Avatar.Location = new Point((width - 2 - l.Avatar.Width) / 2, 14);
        l.Title.SetBounds(Pad, 64, inner, l.Title.Height);
        l.Belt.SetBounds(Pad, 86, inner, l.Belt.Height);
        var chipWidth = l.Chip.PreferredSize.Width;
        l.Chip.Location = new Point((width - 2 - chipWidth) / 2, 108);
        var y = 138;
        foreach (var line in l.Lines)
        {
            line.SetBounds(Pad, y, inner, line.Height);
            y += 18;
        }
    }

    private static string Initials(string name) =>
        string.Concat(name.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(p => char.ToUpperInvariant(p[0])));
}
