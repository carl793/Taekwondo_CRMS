using NTA.APPLICATION.Models;
using NTA.DOMAIN.Licensing;
using NTA_CRMS.UI;

namespace NTA_CRMS.Views.Dashboard;

/// <summary>
/// Landing page: four status cards (check-ins today, pending leads, active athletes, open
/// feedback) and the latest check-ins. Admins also get two money cards (collected this month,
/// unpaid balances). Each card opens its module; a card whose module the plan doesn't include is
/// left out. Up to four cards share one row; more wrap into two rows. Managers and Admins also get
/// the Standard plan's cards (at risk, ready to test, next event, low stock).
/// Refreshes every time the Dashboard is opened.
/// </summary>
public partial class DashboardTab : DataTabBase
{
    private readonly AppServices _services;
    private readonly Action<string> _open;
    private readonly List<Panel> _cards = new();
    private readonly ToolTip _tip = new();

    internal DashboardTab(AppServices services, Action<string> openFeature)
    {
        _services = services;
        _open = openFeature;
        InitializeComponent();
        UiKit.StyleGrid(grid);
        UiKit.Secondary(btnLeads, btnAttendance, btnRefresh);
        lblRecent.ForeColor = UiKit.Ink;
        flpCards.BackColor = UiKit.Canvas;
        btnLeads.Visible = services.Session.CanRead(Features.Leads);
        btnAttendance.Visible = services.Session.CanRead(Features.Attendance);
        flpCards.Resize += (_, _) => SizeCards();
    }

    public override void RefreshData() =>
        LoadAsync(() =>
        {
            _services.Retention.Refresh();   // so the at-risk card is current (does nothing without the feature)
            return _services.Dashboard.Get();
        }, summary =>
        {
            BuildCards(summary);
            grid.DataSource = summary.RecentCheckIns;
            lblRecentHint.Text = summary.RecentCheckIns.Count == 0 ? "No check-ins recorded yet." : $"Latest {summary.RecentCheckIns.Count}, newest first";
        });

    private void BuildCards(DashboardSummary s)
    {
        flpCards.SuspendLayout();
        foreach (var c in _cards) c.Dispose();
        _cards.Clear();
        Add(s.CheckInsToday, "Today's check-ins", "athletes let in today", Features.Attendance);
        Add(s.PendingLeads, "Pending leads", "new, contacted or follow-up", Features.Leads);
        Add(s.ActiveAthletes, "Active athletes", "with a current membership", Features.Registration);
        Add(s.OpenFeedback, "Open feedback", "pending or under review", Features.Feedback);
        Add(s.AtRisk, "At-risk athletes", "flagged, not recovered yet", Features.RetentionActions);
        Add(s.PromotionEligible, "Ready to test", "for their next belt", Features.PromotionTests);
        Add(s.NextEvent, "Next event", "test or tournament", s.NextEventFeature);
        Add(s.LowStock, "Low stock", "items to reorder", Features.Inventory);
        Add(s.CollectedThisMonth, "Collected this month", "after discounts, voids excluded", Features.Revenue);
        Add(s.UnpaidBalances, "Unpaid balances", "open charges, as of today", Features.Payments);
        foreach (var c in _cards) flpCards.Controls.Add(c);
        SizeCards();
        flpCards.ResumeLayout();
    }

    private void Add(DashboardCard? card, string title, string caption, string feature)
    {
        if (card is null) return;
        var panel = new Panel
        {
            Height = 118,
            Width = 190,
            Margin = new Padding(0, 0, 12, 0),
            BackColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle,
            Cursor = Cursors.Hand
        };
        var lblTitle = new Label { Text = title, Font = new Font("Segoe UI", 9F, FontStyle.Bold), ForeColor = UiKit.Ink, Location = new Point(14, 12), AutoSize = true };
        var lblValue = new Label
        {
            Text = card.Display ?? card.Value.ToString("#,##0"),
            Font = new Font("Segoe UI", 22F, FontStyle.Bold),
            ForeColor = card.Attention ? UiKit.Warning : UiKit.Ink,
            Location = new Point(12, 32),
            AutoSize = true
        };
        var lblCaption = new Label { Text = caption, ForeColor = UiKit.Muted, Location = new Point(14, 74), AutoSize = true };
        var lblNote = new Label
        {
            Text = card.Note,
            ForeColor = card.Attention ? UiKit.Warning : UiKit.Muted,
            Font = new Font("Segoe UI", 8.25F, card.Attention ? FontStyle.Bold : FontStyle.Regular),
            Location = new Point(14, 92),
            AutoSize = false,
            AutoEllipsis = true,
            Size = new Size(160, 18),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
        };
        var accent = new Panel { Dock = DockStyle.Left, Width = 4, BackColor = card.Attention ? UiKit.Accent : UiKit.Brand };
        panel.Controls.AddRange([lblTitle, lblValue, lblCaption, lblNote, accent]);
        void Open(object? sender, EventArgs e) => _open(feature);
        panel.Click += Open;
        foreach (Control child in panel.Controls) { child.Click += Open; child.Cursor = Cursors.Hand; }
        _tip.SetToolTip(panel, "Open " + (Features.Find(feature)?.Name ?? "module"));
        _tip.SetToolTip(lblNote, card.Note);   // the note may be shortened on a narrow card
        _cards.Add(panel);
    }

    /// <summary>Up to four cards share one row; more wrap into two rows (three, four or five to a row). Cards in a row share its width.</summary>
    private void SizeCards()
    {
        if (_cards.Count == 0) return;
        var perRow = _cards.Count <= 4 ? _cards.Count : Math.Max(3, (_cards.Count + 1) / 2);
        var rows = (_cards.Count + perRow - 1) / perRow;
        flpCards.WrapContents = rows > 1;
        flpCards.Height = rows * 118 + (rows - 1) * 12 + 2;
        var width = (flpCards.ClientSize.Width - 12 * (perRow - 1) - 2) / perRow;
        for (var i = 0; i < _cards.Count; i++)
        {
            _cards[i].Width = Math.Max(180, width);
            var lastInRow = i % perRow == perRow - 1 || i == _cards.Count - 1;
            var lastRow = i / perRow == rows - 1;
            _cards[i].Margin = new Padding(0, 0, lastInRow ? 0 : 12, lastRow ? 0 : 12);
        }
    }

    private void btnLeads_Click(object? sender, EventArgs e) => _open(Features.Leads);

    private void btnAttendance_Click(object? sender, EventArgs e) => _open(Features.Attendance);

    private void btnRefresh_Click(object? sender, EventArgs e) => RefreshData();
}
