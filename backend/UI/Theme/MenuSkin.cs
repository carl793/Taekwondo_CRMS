using System.Drawing.Drawing2D;

namespace NTA_CRMS.UI.Theme;

/// <summary>
/// Drop-down menus (the "More" buttons of the event screens) in the skin's colours: a paper card with a
/// fine edge, the item under the pointer in light sage, a destructive item (red in the designer) in clay.
/// In the classic look the menu keeps Windows' own drawing. An item that ticks on click (CheckOnClick in the
/// designer, e.g. Dark mode) shows an on/off switch at its right end instead of Windows' tick.
/// </summary>
internal static class MenuSkin
{
    private static Look L => Look.Current;

    public static void Apply(ToolStripDropDown menu)
    {
        if (!Skin.On) return;
        menu.Renderer = new Renderer();
        menu.BackColor = L.Popup;
        menu.Opening += (_, _) => menu.BackColor = L.Popup;   // follows a switch to dark mode or back
        menu.Font = SkinFonts.Ui(9f, UiWeight.SemiBold);
        menu.Padding = new Padding(Skin.Px(menu, 4), Skin.Px(menu, 6), Skin.Px(menu, 4), Skin.Px(menu, 6));
        foreach (ToolStripItem item in menu.Items)
        {
            if (item is ToolStripSeparator) continue;
            var room = item is ToolStripMenuItem { CheckOnClick: true } ? SwitchWidth + 20 : 10;   // the switch's place
            item.Padding = new Padding(Skin.Px(menu, 4), Skin.Px(menu, 5), Skin.Px(menu, room), Skin.Px(menu, 5));
        }
    }

    private const int SwitchWidth = 30, SwitchHeight = 16;

    /// <summary>An on/off switch: a carved track, sage when on, with a raised knob that sits at the on or off end.</summary>
    private static void Switch(Graphics g, ToolStripMenuItem item)
    {
        var s = item.Owner?.DeviceDpi / 96f ?? 1f;
        var w = (int)Math.Round(SwitchWidth * s);
        var h = (int)Math.Round(SwitchHeight * s);
        // The item can be laid out wider than the menu shows it: the switch sits at the menu's visible right edge.
        var right = item.Owner is { } menu ? Math.Min(item.Width, menu.ClientSize.Width - item.Bounds.X) : item.Width;
        var track = new Rectangle(right - w - (int)Math.Round(14 * s), (item.Height - h) / 2, w, h);
        var smoothing = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        if (item.Checked)
        {
            Depth.Face(g, track, h / 2f, L.ToggleA, L.ToggleB);
            Depth.Inner(g, track, h / 2f, L.PrimaryInner, s);
        }
        else
        {
            Painters.Fill(g, track, h / 2f, L.Floor);
            Depth.Inner(g, track, h / 2f, L.InsetSm, s);
        }
        var d = h - (int)Math.Round(4 * s);
        var knob = new Rectangle(item.Checked ? track.Right - d - (int)Math.Round(2 * s) : track.X + (int)Math.Round(2 * s), track.Y + (h - d) / 2, d, d);
        Depth.Face(g, knob, d / 2f, item.Checked ? L.OnPrimary : L.FaceA, item.Checked ? L.OnPrimary : L.FaceB);
        if (!item.Checked) Depth.Inner(g, knob, d / 2f, L.BevelShades, s);
        if (!item.Enabled) Painters.Fill(g, track, h / 2f, Look.Alpha(L.Popup, 0.5));
        g.SmoothingMode = smoothing;
    }

    /// <summary>Opens <paramref name="menu"/> under <paramref name="button"/>, left edges aligned.</summary>
    public static void ShowUnder(ToolStripDropDown menu, Control button) =>
        menu.Show(button, new Point(0, button.Height + Skin.Px(button, 4)));

    private static bool Danger(Color c) => c.R > c.G + 45 && c.R > c.B + 45;

    private sealed class Colors : ProfessionalColorTable
    {
        public override Color MenuBorder => Look.Mix(L.Lo, L.Popup, 0.35);
        public override Color MenuItemBorder => Color.Transparent;
        public override Color MenuItemSelected => L.RowSelMid;
        public override Color MenuItemSelectedGradientBegin => L.RowSelMid;
        public override Color MenuItemSelectedGradientEnd => L.RowSelMid;
        public override Color ToolStripDropDownBackground => L.Popup;
        public override Color ImageMarginGradientBegin => L.Popup;
        public override Color ImageMarginGradientMiddle => L.Popup;
        public override Color ImageMarginGradientEnd => L.Popup;
        public override Color SeparatorDark => L.Rule;
        public override Color SeparatorLight => L.Popup;
    }

    private sealed class Renderer : ToolStripProfessionalRenderer
    {
        public Renderer() : base(new Colors()) => RoundedEdges = false;

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            if (e.Item.Selected && e.Item.Enabled)
            {
                var s = e.Item.Owner?.DeviceDpi / 96f ?? 1f;
                var rect = new Rectangle(Point.Empty, e.Item.Size);
                rect.Inflate(-(int)Math.Round(2 * s), -(int)Math.Round(1 * s));
                var smoothing = e.Graphics.SmoothingMode;
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Painters.Fill(e.Graphics, rect, 8 * s, L.RowSelMid);
                e.Graphics.SmoothingMode = smoothing;
            }
            // The switch is drawn with the item's background: the text step may be cut to the label's own area.
            if (e.Item is ToolStripMenuItem { CheckOnClick: true } toggle) Switch(e.Graphics, toggle);
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = !e.Item.Enabled ? Look.Mix(L.Ink2, L.Popup, 0.45) : Danger(e.Item.ForeColor) ? L.ClayInk : L.Ink;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            if (e.Item is ToolStripMenuItem { CheckOnClick: true }) return;   // the switch shows it
            base.OnRenderItemCheck(e);
        }
    }
}
