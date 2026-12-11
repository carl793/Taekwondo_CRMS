using System.Drawing.Drawing2D;
using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA.DOMAIN.Licensing;
using NTA_CRMS.UI;
using NTA_CRMS.UI.Theme;

namespace NTA_CRMS.Views.Dashboard;

/// <summary>
/// Landing page (the version 3 design approved on 2026-11-29): quick actions; up to eight cards in two
/// groups, "Today at the club" and "Follow up"; the latest check-ins; and "Needs attention", which lists
/// only what is waiting for someone. A card the plan or role can't show leaves its place to the Basic
/// cards (trial classes, open feedback, emails to review), so an Admin always sees eight. Every card and
/// line opens its module; the quick actions open the module's main task. Refreshes every time the
/// Dashboard is opened.
/// </summary>
public partial class DashboardTab : DataTabBase
{
    private sealed record Slot(DashboardCard Card, string Title, string Icon, string Feature);

    private readonly AppServices _services;
    private readonly Action<string, bool> _open;
    private readonly List<Control> _cards = new();
    private readonly List<Control> _lines = new();
    private readonly List<Button> _actions = new();
    private readonly ToolTip _tip = new();

    internal DashboardTab(AppServices services, Action<string, bool> open)
    {
        _services = services;
        _open = open;
        InitializeComponent();
        grid.CellPainting += PaintRecent;   // before the skin's own cell painting
        GridSkin.Drawn(grid, "Athlete");   // the initials and the name keep their column's width
        UiKit.StyleGrid(grid);
        grid.ColumnHeadersVisible = false;   // a list, not a table
        grid.RowTemplate.Height = Skin.Px(this, 38);
        grid.CellToolTipTextNeeded += (_, e) =>
        {
            if (e.RowIndex >= 0 && UiKit.RowAt<RecentCheckInItem>(grid, e.RowIndex) is { Reason.Length: > 0 } row) e.ToolTipText = row.Reason;
        };
        grid.DataBindingComplete += (_, _) => ArrangeRecent();
        grid.CellFormatting += (_, e) =>
        {
            if (e.RowIndex >= 0 && grid.Columns[e.ColumnIndex].DataPropertyName == "Time" && UiKit.RowAt<RecentCheckInItem>(grid, e.RowIndex) is { } row)
            {
                e.Value = When(row.CheckedInUtc);
                e.FormattingApplied = true;
            }
        };
        // Refresh: a small round icon just after the date (Angga, 2026-11-30: the "Refresh" pill under the date
        // looked cluttered). The designer keeps the text "Refresh" for its name; the skin draws the icon instead.
        btnRefresh.AccessibleName = "Refresh";
        _tip.SetToolTip(btnRefresh, "Refresh the numbers");
        if (Skin.On)
        {
            Skin.SetRole(btnRefresh, Role.Round);
            Skin.Icon(btnRefresh, Icons.Refresh);
        }
        else
        {
            UiKit.Secondary(btnRefresh);
            btnRefresh.Text = "⟳";
        }
        lblDate.SizeChanged += (_, _) => PlaceRefresh();

        QuickAction(btnCheckIn, Icons.Check, Features.Attendance, "Check an athlete in", primary: true);
        QuickAction(btnEnroll, Icons.Dobok, Features.Registration, "Enroll a walk-in athlete");
        QuickAction(btnAddLead, Icons.Leads, Features.Leads, "Record a new lead or inquiry");
        QuickAction(btnTakePayment, Icons.Pay, Features.Payments, "Record a payment");
        pnlActions.Resize += (_, _) => PlaceActions();
        PlaceActions();

        if (Skin.On)
        {
            foreach (var eyebrow in new[] { lblDate, lblToday, lblFollowUp }) Skin.SetRole(eyebrow, Role.Eyebrow);
            lblAllClear.Font = SkinFonts.Records(9f);
        }
        lblDate.Text = AppClock.Today.ToString("dddd, MMM d, yyyy");
        PlaceRefresh();
        flpAttention.Resize += (_, _) => SizeLines();
    }

    /// <summary>The refresh icon follows the date (its width changes with the day's name), centred on its line.</summary>
    private void PlaceRefresh() =>
        btnRefresh.Location = new Point(lblDate.Right + 8, lblDate.Top + (lblDate.Height - btnRefresh.Height) / 2);

    public override string HelpText =>
        "The first row of cards is today at the club; the second is what to follow up. Click a card to open its page. " +
        "Needs attention lists only what is waiting for someone (complaints, email drafts, stock to reorder, check-in " +
        "overrides); each line opens the page that deals with it. The round buttons at the top start a check-in, an " +
        "enrollment, a new lead or a payment. The numbers are recounted every time the Dashboard opens, and with the round refresh button beside the date.";

    /// <summary>A quick action shows only when this session can record in its module.</summary>
    private void QuickAction(Button button, string icon, string feature, string tip, bool primary = false)
    {
        var shown = _services.Session.Access(feature) == FeatureAccess.Full;
        button.Visible = shown;
        if (shown) _actions.Add(button);
        button.Click += (_, _) => _open(feature, true);
        _tip.SetToolTip(button, tip);
        if (Skin.On)
        {
            Skin.SetRole(button, Role.Action);
            Skin.Icon(button, icon);
            if (primary) Skin.PrimaryFace(button);
        }
        else if (primary)
        {
            UiKit.Primary(button);
        }
        else
        {
            UiKit.Secondary(button);
        }
    }

    /// <summary>The visible quick actions, right-aligned.</summary>
    private void PlaceActions()
    {
        var x = pnlActions.ClientSize.Width;
        for (var i = _actions.Count - 1; i >= 0; i--)
        {
            x -= _actions[i].Width;
            _actions[i].Left = x;
        }
    }

    public override void RefreshData() =>
        LoadAsync(() =>
        {
            _services.Retention.Refresh();   // so the at-risk card is current (does nothing without the feature)
            return _services.Dashboard.Get();
        }, summary =>
        {
            BuildCards(summary);
            BuildAttention(summary);
            grid.DataSource = summary.RecentCheckIns;
            lblRecentHint.Text = summary.RecentCheckIns.Count == 0 ? "None yet" : $"Latest {summary.RecentCheckIns.Count}";
        });

    private static Slot? Card(DashboardCard? card, string title, string icon, string feature) =>
        card is null ? null : new Slot(card, title, icon, feature);

    private void BuildCards(DashboardSummary s)
    {
        foreach (var c in _cards) c.Dispose();
        _cards.Clear();
        var today = new[]
        {
            Card(s.CheckInsToday, "Check-ins today", Icons.Check, Features.Attendance),
            Card(s.ActiveAthletes, "Active members", Icons.Dobok, Features.Registration),
            Card(s.NextEvent, "Next event", Icons.Calendar, s.NextEventFeature),
            Card(s.PromotionEligible, "Ready to test", Icons.Boards, Features.PromotionTests)
        };
        var followUp = new[]
        {
            Card(s.PendingLeads, "Open leads", Icons.Leads, Features.Leads),
            Card(s.AtRisk, "At-risk athletes", Icons.Bell, Features.RetentionActions),
            Card(s.UnpaidBalances, "Unpaid balances", Icons.Pay, Features.Payments),
            Card(s.CollectedThisMonth, "Collected this month", Icons.Chart, Features.Revenue)
        };
        // Cards the plan or role doesn't have give their place to these, in this order.
        var spare = new Queue<Slot>(new[]
        {
            Card(s.TrialsThisWeek, "Trial classes", Icons.Calendar, Features.TrialBookings),
            Card(s.OpenFeedback, "Open feedback", Icons.Feedback, Features.Feedback),
            Card(s.EmailsToReview, "Emails to review", Icons.Mail, Features.Emails)
        }.OfType<Slot>());
        foreach (var group in new[] { today, followUp })
            for (var i = 0; i < group.Length; i++)
                if (group[i] is null && spare.Count > 0) group[i] = spare.Dequeue();
        Place(tblToday, lblToday, today);
        Place(tblFollowUp, lblFollowUp, followUp);
    }

    /// <summary>Four equal cards in a row with even gaps (a missing card leaves its place at the end of the row empty).</summary>
    private void Place(TableLayoutPanel table, Label caption, Slot?[] slots)
    {
        var gap = Skin.Px(this, 16);
        Padding[] margins =
        [
            new(0, 0, gap * 3 / 4, 0), new(gap / 4, 0, gap / 2, 0), new(gap / 2, 0, gap / 4, 0), new(gap * 3 / 4, 0, 0, 0)
        ];
        table.SuspendLayout();
        var column = 0;
        foreach (var slot in slots.OfType<Slot>())
        {
            var card = new StatCard(slot.Title, slot.Icon, slot.Card, slot.Feature) { Dock = DockStyle.Fill, Margin = margins[column] };
            card.Click += (_, _) => _open(slot.Feature, false);
            _tip.SetToolTip(card, slot.Card.Note);
            table.Controls.Add(card, column, 0);
            _cards.Add(card);
            column++;
        }
        table.ResumeLayout(true);
        table.Visible = caption.Visible = column > 0;
    }

    private void BuildAttention(DashboardSummary s)
    {
        foreach (var line in _lines) line.Dispose();
        _lines.Clear();
        var onCards = _cards.OfType<StatCard>().Select(c => c.Feature).ToHashSet();
        foreach (var item in s.Attention)
        {
            // A card already showing the same count makes the line redundant.
            if (item.Kind == "Emails" && onCards.Contains(Features.Emails)) continue;
            if (item.Kind == "Complaints" && onCards.Contains(Features.Feedback)) continue;
            var line = new AttentionRow(item);
            line.Click += (_, _) => _open(item.Feature, false);
            flpAttention.Controls.Add(line);
            _lines.Add(line);
        }
        lblAllClear.Visible = _lines.Count == 0;
        SizeLines();
    }

    private void SizeLines()
    {
        var width = flpAttention.ClientSize.Width - Skin.Px(this, 2);
        foreach (var line in _lines) line.Width = Math.Max(120, width);
    }

    private void ArrangeRecent()
    {
        if (grid.Columns["Reason"] is { } reason) reason.Visible = false;   // shown when pointing at the status
        if (grid.Columns["Athlete"] is { } athlete) athlete.FillWeight = 52;
        if (grid.Columns["Time"] is { } time)
        {
            time.FillWeight = 26;
            time.DefaultCellStyle.ForeColor = UiKit.Muted;
        }
        if (grid.Columns["Status"] is { } status) status.FillWeight = 26;
        grid.ClearSelection();
    }

    /// <summary>The athlete column: initials in a small raised circle, then the name.</summary>
    private void PaintRecent(object? sender, DataGridViewCellPaintingEventArgs e)
    {
        if (!Skin.On || e.Graphics is null || e.RowIndex < 0 || e.ColumnIndex < 0 || grid.Columns[e.ColumnIndex].DataPropertyName != "Athlete") return;
        var look = Look.Current;
        var s = Skin.Scale(grid);
        var g = e.Graphics;
        var selected = (e.State & DataGridViewElementStates.Selected) != 0;
        if (!selected) e.PaintBackground(e.CellBounds, false);
        var name = e.FormattedValue as string ?? "";
        var d = (int)Math.Round(26 * s);
        var circle = new Rectangle(e.CellBounds.X + (int)Math.Round(6 * s), e.CellBounds.Y + (e.CellBounds.Height - d) / 2, d, d);
        var smoothing = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        Depth.Outer(g, circle, d / 2f, [new Shade(2, 2, 4, look.Lo), new Shade(-2, -2, 4, look.Hi)], s);
        Depth.Face(g, circle, d / 2f, look.FaceA, look.FaceB);
        Depth.Inner(g, circle, d / 2f, look.BevelShades, s);
        g.SmoothingMode = smoothing;
        var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var initials = parts.Length == 0 ? "" : parts.Length == 1 ? parts[0][..1] : parts[0][..1] + parts[^1][..1];
        TextRenderer.DrawText(g, initials.ToUpperInvariant(), SkinFonts.Ui(7.25f, UiWeight.ExtraBold), circle, look.Ink,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
        var x = circle.Right + (int)Math.Round(10 * s);
        TextRenderer.DrawText(g, name, SkinFonts.Records(9.25f, bold: true), new Rectangle(x, e.CellBounds.Y, e.CellBounds.Right - x - 4, e.CellBounds.Height), look.Ink,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        e.Handled = true;
    }

    /// <summary>"Today, 7:45 PM", "Yesterday, 6:30 PM" or "Nov 26, 6:30 PM".</summary>
    private static string When(DateTime utc)
    {
        var local = AppClock.ToLocal(utc);
        var day = DateOnly.FromDateTime(local);
        var today = AppClock.Today;
        var date = day == today ? "Today" : day == today.AddDays(-1) ? "Yesterday" : local.ToString("MMM d");
        return $"{date}, {local:h:mm tt}";
    }

    private void btnRefresh_Click(object? sender, EventArgs e) => RefreshData();
}
