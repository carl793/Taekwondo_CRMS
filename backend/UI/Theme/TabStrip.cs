using System.Runtime.CompilerServices;

namespace NTA_CRMS.UI.Theme;

/// <summary>
/// Shows a TabControl's pages as a pill switcher (a raised track with the open page carved in sage)
/// and hides the control's own tab headers, so its pages fill it. The TabControl stays the real
/// owner of the pages: selecting a pill selects the page, and selecting a page in code moves the pill.
/// </summary>
internal static class TabStrip
{
    private const int TcmAdjustRect = 0x1328;

    private static readonly ConditionalWeakTable<TabControl, Control> Strips = new();

    /// <summary>Hides the headers: the page area is the whole control.</summary>
    private sealed class Headless : NativeWindow
    {
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == TcmAdjustRect)
            {
                m.Result = 1;   // leave the rectangle as it is: no header strip, no border
                return;
            }
            base.WndProc(ref m);
        }
    }

    /// <summary>Uses <paramref name="strip"/> (a designer FlowLayoutPanel) as the switcher for <paramref name="tabs"/>.</summary>
    public static void Attach(TabControl tabs, Control strip)
    {
        if (!Skin.On || Strips.TryGetValue(tabs, out _)) return;
        Strips.Add(tabs, strip);
        Skin.State(tabs).Role = Role.Tabs;
        Skin.SetRole(strip, Role.Track);
        HideHeaders(tabs);
        Build(tabs, strip);
        tabs.SelectedIndexChanged += (_, _) => Sync(tabs, strip);
        tabs.ControlAdded += (_, _) => Build(tabs, strip);
        tabs.ControlRemoved += (_, _) => Build(tabs, strip);
    }

    /// <summary>A tab control without a designed switcher gets one just above it.</summary>
    public static void Auto(TabControl tabs)
    {
        if (Strips.TryGetValue(tabs, out _) || tabs.Parent is not { } parent) return;
        var gap = Skin.Px(tabs, 10);
        var strip = new FlowLayoutPanel
        {
            Name = tabs.Name + "Strip",
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = false,
            Padding = new Padding(Skin.Px(tabs, 5)),
            Margin = Padding.Empty
        };
        if (tabs.Dock == DockStyle.Fill)
        {
            // Docked controls lay out from the back of the list: right after the TabControl means "above it".
            var holder = new Panel { Name = tabs.Name + "StripHolder", Dock = DockStyle.Top, Height = Skin.Px(tabs, 40) + 2 * gap, Padding = new Padding(gap, gap, gap, gap / 2) };
            holder.Controls.Add(strip);
            strip.Location = new Point(gap, gap);
            var index = parent.Controls.GetChildIndex(tabs);
            parent.Controls.Add(holder);
            parent.Controls.SetChildIndex(holder, index + 1);
        }
        else
        {
            strip.Location = tabs.Location;
            strip.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            var height = Skin.Px(tabs, 40) + gap;
            tabs.SetBounds(tabs.Left, tabs.Top + height, tabs.Width, Math.Max(40, tabs.Height - height));
            parent.Controls.Add(strip);
        }
        Attach(tabs, strip);
    }

    private static void HideHeaders(TabControl tabs)
    {
        var headless = new Headless();
        void Assign()
        {
            headless.AssignHandle(tabs.Handle);
            foreach (TabPage page in tabs.TabPages) page.SetBounds(0, 0, tabs.Width, tabs.Height);
        }
        if (tabs.IsHandleCreated) Assign();
        tabs.HandleCreated += (_, _) => Assign();
        tabs.HandleDestroyed += (_, _) => headless.ReleaseHandle();
        tabs.Resize += (_, _) =>
        {
            foreach (TabPage page in tabs.TabPages) page.SetBounds(0, 0, tabs.Width, tabs.Height);
        };
    }

    private static void Build(TabControl tabs, Control strip)
    {
        strip.SuspendLayout();
        foreach (var old in strip.Controls.OfType<Button>().ToList()) old.Dispose();
        var heavy = SkinFonts.Ui(8.75f, UiWeight.ExtraBold);
        foreach (TabPage page in tabs.TabPages)
        {
            var pill = new Button
            {
                Name = "pill" + page.Name,
                Text = page.Text,
                Tag = page,
                UseMnemonic = false,
                AutoSize = false,
                Height = Skin.Px(tabs, 30),
                Margin = new Padding(Skin.Px(tabs, 2), 0, Skin.Px(tabs, 2), 0),
                Font = SkinFonts.Ui(8.75f, UiWeight.SemiBold)
            };
            pill.Width = TextRenderer.MeasureText(page.Text, heavy, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Width + Skin.Px(tabs, 32);
            Skin.SetRole(pill, Role.Segment);
            pill.Click += (_, _) =>
            {
                if (tabs.SelectedTab != page) Motion.Crossfade(tabs, () => tabs.SelectedTab = page);
            };
            strip.Controls.Add(pill);
        }
        strip.ResumeLayout(true);
        Sync(tabs, strip);
    }

    private static void Sync(TabControl tabs, Control strip)
    {
        foreach (var pill in strip.Controls.OfType<Button>()) Skin.Pressed(pill, pill.Tag == tabs.SelectedTab);
    }
}
