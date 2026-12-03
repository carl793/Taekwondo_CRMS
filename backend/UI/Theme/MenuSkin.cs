using System.Drawing.Drawing2D;

namespace NTA_CRMS.UI.Theme;

/// <summary>
/// Drop-down menus (the "More" buttons of the event screens) in the skin's colours: a paper card with a
/// fine edge, the item under the pointer in light sage, a destructive item (red in the designer) in clay.
/// In the classic look the menu keeps Windows' own drawing.
/// </summary>
internal static class MenuSkin
{
    private static Look L => Look.Current;

    public static void Apply(ToolStripDropDown menu)
    {
        if (!Skin.On) return;
        menu.Renderer = new Renderer();
        menu.BackColor = L.Paper;
        menu.Font = SkinFonts.Ui(9f, UiWeight.SemiBold);
        menu.Padding = new Padding(Skin.Px(menu, 4), Skin.Px(menu, 6), Skin.Px(menu, 4), Skin.Px(menu, 6));
        foreach (ToolStripItem item in menu.Items)
        {
            if (item is ToolStripSeparator) continue;
            item.Padding = new Padding(Skin.Px(menu, 4), Skin.Px(menu, 5), Skin.Px(menu, 10), Skin.Px(menu, 5));
        }
    }

    /// <summary>Opens <paramref name="menu"/> under <paramref name="button"/>, left edges aligned.</summary>
    public static void ShowUnder(ToolStripDropDown menu, Control button) =>
        menu.Show(button, new Point(0, button.Height + Skin.Px(button, 4)));

    private static bool Danger(Color c) => c.R > c.G + 45 && c.R > c.B + 45;

    private sealed class Colors : ProfessionalColorTable
    {
        public override Color MenuBorder => Look.Mix(L.Lo, L.Paper, 0.35);
        public override Color MenuItemBorder => Color.Transparent;
        public override Color MenuItemSelected => L.RowSelMid;
        public override Color MenuItemSelectedGradientBegin => L.RowSelMid;
        public override Color MenuItemSelectedGradientEnd => L.RowSelMid;
        public override Color ToolStripDropDownBackground => L.Paper;
        public override Color ImageMarginGradientBegin => L.Paper;
        public override Color ImageMarginGradientMiddle => L.Paper;
        public override Color ImageMarginGradientEnd => L.Paper;
        public override Color SeparatorDark => L.Rule;
        public override Color SeparatorLight => L.Paper;
    }

    private sealed class Renderer : ToolStripProfessionalRenderer
    {
        public Renderer() : base(new Colors()) => RoundedEdges = false;

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            if (!e.Item.Selected || !e.Item.Enabled) return;
            var s = e.Item.Owner?.DeviceDpi / 96f ?? 1f;
            var rect = new Rectangle(Point.Empty, e.Item.Size);
            rect.Inflate(-(int)Math.Round(2 * s), -(int)Math.Round(1 * s));
            var smoothing = e.Graphics.SmoothingMode;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Painters.Fill(e.Graphics, rect, 8 * s, L.RowSelMid);
            e.Graphics.SmoothingMode = smoothing;
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = !e.Item.Enabled ? Look.Mix(L.Ink2, L.Paper, 0.45) : Danger(e.Item.ForeColor) ? L.ClayInk : L.Ink;
            base.OnRenderItemText(e);
        }
    }
}
