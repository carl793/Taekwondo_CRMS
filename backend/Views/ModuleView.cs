using NTA.APPLICATION.Common;
using NTA.DOMAIN.Licensing;
using NTA_CRMS.UI;
using NTA_CRMS.UI.Theme;

namespace NTA_CRMS.Views;

/// <summary>
/// One tab of a module, guarded by a feature code (locks #1 tier and #2 branch type) and an
/// optional minimum role (lock #3). The services enforce the same locks on every call.
/// </summary>
internal sealed record ModuleTab(string Caption, string Feature, Func<DataTabBase>? Create, string? MinimumRole = null)
{
    public bool VisibleTo(UserSession session) =>
        session.CanRead(Feature) && (MinimumRole is null || session.HasAtLeast(MinimumRole));
}

/// <summary>
/// A module page. The main window shows the module's title (with the "?" button) in its header; this
/// view holds the pill switcher for the module's tabs (shown only when there is more than one), the
/// "How this page works" card the "?" opens, and the tabs themselves. Only the tabs this session may
/// see are added; a read-only tab (lapsed subscription, extra branch after a lapse, suspended account)
/// says so in its caption, and the services refuse changes.
/// </summary>
public partial class ModuleView : UserControl
{
    private readonly string _description;

    internal ModuleView(string title, string description, UserSession session, params ModuleTab[] tabs)
    {
        InitializeComponent();
        Title = title;
        _description = description;
        BackColor = UiKit.Canvas;

        foreach (var tab in tabs)
        {
            if (!tab.VisibleTo(session)) continue;
            var access = session.Access(tab.Feature);

            var caption = access == FeatureAccess.ReadOnly ? tab.Caption + " (read-only)" : tab.Caption;
            var page = new TabPage(caption) { BackColor = UiKit.Canvas, Padding = new Padding(8), Tag = tab.Feature };
            var content = tab.Create?.Invoke() ?? new ComingSoonTab(tab.Caption);
            content.Dock = DockStyle.Fill;
            content.HelpChanged += (_, _) => { if (CurrentTab == content) ShowHelpText(); };
            page.Controls.Add(content);
            tabModule.TabPages.Add(page);
        }
        tabModule.SelectedIndexChanged += (_, _) =>
        {
            ActivateCurrentTab();
            ShowHelpText();
        };

        if (Skin.On)
        {
            // The pages switch through pills; the TabControl's own headers are hidden.
            TabStrip.Attach(tabModule, flpTabs);
            pnlHeader.Visible = tabModule.TabPages.Count > 1;
            Skin.SetRole(lblHelpTitle, Role.Eyebrow);
            lblHelp.Font = SkinFonts.Records(9.5f);
            lblHelp.ForeColor = UiKit.Ink;
            lblHelpNote.Font = SkinFonts.Records(9.5f);
            lblHelpNote.ForeColor = UiKit.Muted;
        }
        else
        {
            pnlHeader.Visible = false;   // the classic look keeps the TabControl's own tabs
            pnlHelp.BackColor = Color.White;
        }
        pnlHelpHost.Resize += (_, _) => SizeHelp();
    }

    /// <summary>The module's name, shown as the page title by the main window.</summary>
    public string Title { get; }

    /// <summary>True while the "How this page works" card is open.</summary>
    public bool HelpOpen => pnlHelpHost.Visible;

    /// <summary>Opens or closes the "How this page works" card (the "?" beside the title).</summary>
    public void ToggleHelp()
    {
        pnlHelpHost.Visible = !pnlHelpHost.Visible;
        ShowHelpText();
    }

    private DataTabBase? CurrentTab => tabModule.SelectedTab?.Controls.OfType<DataTabBase>().FirstOrDefault();

    /// <summary>The page's own instructions (or the module's description, for a page without any), and its quieter note.</summary>
    private void ShowHelpText()
    {
        var page = CurrentTab?.HelpText;
        var note = CurrentTab?.HelpNote;
        if (CurrentTab is { } tab) note = string.IsNullOrWhiteSpace(note) ? tab.ShortcutText : note + Environment.NewLine + tab.ShortcutText;
        lblHelp.Text = string.IsNullOrWhiteSpace(page) ? _description : page;
        lblHelpNote.Text = note ?? "";
        lblHelpNote.Visible = !string.IsNullOrWhiteSpace(note);
        SizeHelp();
    }

    /// <summary>The card is as tall as its text at the current width.</summary>
    private void SizeHelp()
    {
        if (!pnlHelpHost.Visible || lblHelp.Text.Length == 0) return;
        var width = Math.Max(120, pnlHelp.ClientSize.Width - pnlHelp.Padding.Horizontal);
        const TextFormatFlags wrap = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix;
        var text = TextRenderer.MeasureText(lblHelp.Text, lblHelp.Font, new Size(width, 0), wrap);
        var note = 0;
        if (lblHelpNote.Visible)
        {
            note = TextRenderer.MeasureText(lblHelpNote.Text, lblHelpNote.Font, new Size(width, 0), wrap).Height + lblHelpNote.Padding.Vertical;
            if (lblHelpNote.Height != note) lblHelpNote.Height = note;
        }
        var height = text.Height + note + lblHelpTitle.Height + pnlHelp.Padding.Vertical + pnlHelpHost.Padding.Vertical + 6;
        if (pnlHelpHost.Height != height) pnlHelpHost.Height = height;
    }

    /// <summary>True when the session can see at least one of the tabs (all three locks).</summary>
    internal static bool AnyVisible(UserSession session, IEnumerable<ModuleTab> tabs) =>
        tabs.Any(t => t.VisibleTo(session));

    /// <summary>Brings the tab for <paramref name="feature"/> to the front. False if it isn't shown.</summary>
    public bool SelectFeature(string feature)
    {
        foreach (TabPage page in tabModule.TabPages)
        {
            if (!Equals(page.Tag, feature)) continue;
            if (tabModule.SelectedTab == page) ActivateCurrentTab();
            else tabModule.SelectedTab = page;   // SelectedIndexChanged activates it
            return true;
        }
        return false;
    }

    /// <summary>Starts the main task of the tab for <paramref name="feature"/> (it must be the open tab).</summary>
    public bool StartMainAction(string feature) =>
        Equals(tabModule.SelectedTab?.Tag, feature) && CurrentTab is { } tab && tab.StartMainAction();

    /// <summary>A shortcut key for the open tab (F5, Ctrl+F, Ctrl+N, Esc). True when the tab used it.</summary>
    public bool HandleShortcut(Keys keys) => CurrentTab?.HandleShortcut(keys) == true;

    public void ActivateCurrentTab()
    {
        if (CurrentTab is { } tab) tab.Activate();
    }
}

/// <summary>Placeholder for a feature the plan includes but whose screen ships in a later release.</summary>
internal sealed class ComingSoonTab : DataTabBase
{
    public ComingSoonTab(string feature)
    {
        Controls.Add(new Label
        {
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter,
            ForeColor = UiKit.Muted,
            Font = new Font("Segoe UI", 11F),
            Text = $"{feature} is included in this plan.\nIts screen arrives in the next release."
        });
    }
}
