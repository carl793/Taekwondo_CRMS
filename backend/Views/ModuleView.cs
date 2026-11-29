using NTA.APPLICATION.Common;
using NTA.DOMAIN.Licensing;
using NTA_CRMS.UI;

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
/// A module page: heading (eyebrow / title / subtitle) over a tab strip, like the mock.
/// Only the tabs this session may see are added; a read-only tab (lapsed subscription, extra
/// branch after a lapse, suspended account) says so in its caption — the services refuse changes.
/// </summary>
public partial class ModuleView : UserControl
{
    internal ModuleView(string title, string subtitle, UserSession session, params ModuleTab[] tabs)
    {
        InitializeComponent();
        BackColor = UiKit.Canvas;
        lblEyebrow.ForeColor = UiKit.Muted;
        lblTitle.ForeColor = UiKit.Ink;
        lblSubtitle.ForeColor = UiKit.Muted;
        lblTitle.UseMnemonic = false;   // "Leads & Inquiries": the & is text, not a shortcut
        lblTitle.Text = title;
        lblSubtitle.Text = subtitle;

        foreach (var tab in tabs)
        {
            if (!tab.VisibleTo(session)) continue;
            var access = session.Access(tab.Feature);

            var caption = access == FeatureAccess.ReadOnly ? tab.Caption + " (read-only)" : tab.Caption;
            var page = new TabPage(caption) { BackColor = UiKit.Canvas, Padding = new Padding(8), Tag = tab.Feature };
            var content = tab.Create?.Invoke() ?? new ComingSoonTab(tab.Caption);
            content.Dock = DockStyle.Fill;
            page.Controls.Add(content);
            tabModule.TabPages.Add(page);
        }
        tabModule.SelectedIndexChanged += (_, _) => ActivateCurrentTab();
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

    public void ActivateCurrentTab()
    {
        if (tabModule.SelectedTab?.Controls.OfType<DataTabBase>().FirstOrDefault() is { } tab)
            tab.Activate();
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
