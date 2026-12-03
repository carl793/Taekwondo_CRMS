using NTA_CRMS.UI.Theme;

namespace NTA_CRMS.UI;

/// <summary>
/// The "?" of a dialog: instead of instruction lines on the dialog itself, a round button (placed in the
/// designer) opens a small card with them, next to it. Pages use the main window's "?" instead
/// (DataTabBase.HelpText).
/// </summary>
internal static class PageHelp
{
    public static void Attach(Button button, string text, string title = "How this works")
    {
        if (Skin.On) Skin.SetRole(button, Role.Help);
        else UiKit.Secondary(button);
        Panel? card = null;
        button.Click += (_, _) =>
        {
            if (button.FindForm() is not { } form) return;
            if (card is { IsDisposed: false, Visible: true })
            {
                card.Visible = false;
                Skin.Pressed(button, false);
                return;
            }
            if (card is null || card.IsDisposed) card = Build(form, text, title);
            Place(card, button, form);
            card.Visible = true;
            card.BringToFront();
            Skin.Pressed(button, true);
        };
    }

    private static Panel Build(Form form, string text, string title)
    {
        var width = Skin.Px(form, 380);
        var pad = new Padding(Skin.Px(form, 18), Skin.Px(form, 12), Skin.Px(form, 18), Skin.Px(form, 14));
        var font = Skin.On ? SkinFonts.Records(9.25f) : new Font("Segoe UI", 9F);
        var body = new Label { Dock = DockStyle.Fill, Text = text, UseMnemonic = false, Font = font, ForeColor = UiKit.Ink };
        var eyebrow = new Label { Dock = DockStyle.Top, Height = Skin.Px(form, 22), Text = title, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold), ForeColor = UiKit.Muted };
        var height = TextRenderer.MeasureText(text, font, new Size(width - pad.Horizontal, 0), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height;
        var card = new Panel
        {
            Name = "pnlHelpCard",
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = UiKit.Paper,
            Padding = pad,
            Size = new Size(width, height + eyebrow.Height + pad.Vertical + Skin.Px(form, 8)),
            Visible = false
        };
        card.Controls.Add(body);
        card.Controls.Add(eyebrow);
        if (Skin.On) Skin.SetRole(eyebrow, Role.Eyebrow);
        form.Controls.Add(card);
        return card;
    }

    /// <summary>Above the button when there is room, otherwise below it; always inside the dialog.</summary>
    private static void Place(Panel card, Button button, Form form)
    {
        var at = form.PointToClient(button.Parent!.PointToScreen(button.Location));
        var gap = Skin.Px(form, 10);
        var x = Math.Max(gap, Math.Min(at.X, form.ClientSize.Width - card.Width - gap));
        var y = at.Y - card.Height - gap;
        if (y < gap) y = Math.Min(at.Y + button.Height + gap, Math.Max(gap, form.ClientSize.Height - card.Height - gap));
        card.Location = new Point(x, y);
    }
}
