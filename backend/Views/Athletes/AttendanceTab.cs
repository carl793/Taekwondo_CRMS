using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA.DOMAIN.Common;
using NTA_CRMS.Dialogs;
using NTA_CRMS.UI;
using NTA_CRMS.UI.Theme;

namespace NTA_CRMS.Views.Athletes;

/// <summary>
/// Attendance (spec 3.3): Table = check-in history; Cards = pick a student to open the same check-in view.
/// Version 3: Table / Cards as pills; columns Athlete · Time · Result · Note (the denial reason and the
/// override's state) · Recorded by; Check in is the main button. Admins review a requested override with
/// Review override (the entry itself stays Denied).
/// </summary>
public partial class AttendanceTab : DataTabBase
{
    private readonly AppServices _services;
    private bool _cardsView;
    private DateRange? _dates;

    internal AttendanceTab(AppServices services)
    {
        _services = services;
        InitializeComponent();
        flpCards.Resize += (_, _) => AthleteCards.Fit(flpCards);   // each row fills the width
        if (Skin.On) Skin.Icon(txtSearch, Icons.Search);
        UiKit.StyleGrid(grid);
        UiKit.Primary(btnCheckIn);
        UiKit.Secondary(btnOverride);
        btnOverride.Visible = services.Session.IsAdmin;
        flpCards.BackColor = UiKit.Paper;
        grid.DataBindingComplete += (_, _) => UiKit.Columns(grid,
            ("AthleteName", "Athlete", 24), ("CheckInDateTime", "Time", 19), ("Status", "Result", 15), ("Note", "Note", 27), ("RecordedBy", "Recorded by", 15));
        grid.CellToolTipTextNeeded += (_, e) =>
        {
            // Who asked for the override, who decided, and why.
            if (e.RowIndex >= 0 && UiKit.RowAt<AttendanceListItem>(grid, e.RowIndex) is { Override.Length: > 0 } row) e.ToolTipText = row.Override;
        };
        Pills.Set(flpView, [("table", "Table"), ("cards", "Cards")], "table", view =>
        {
            ShowView(cards: Equals(view, "cards"));
            RefreshData();
        });
        ShowView(cards: false);
    }

    public override string HelpText =>
        "Table shows the check-in history (the last 7 days at first: choose Any date in the date filter to see everything). Cards lists the athletes: " +
        "click a card to check that athlete in.\r\n" +
        "The system decides Allowed or Denied from the membership and any overdue charges, once a day per athlete. A denied entry stays " +
        "recorded as Denied. Staff can ask for an override; an Admin approves or rejects it (Review override, or Business Management → " +
        "Operations), always with a reason. Point at a note to see who asked and why.";

    protected override void InitializeFilters()
    {
        BindStatusFilter();
        // Default to the last 7 days (open-ended, so today's check-ins always show); "Any date" shows everything.
        _dates = DateRange.Attach(btnDates, RefreshData, DateOnly.FromDateTime(DateTime.Today.AddDays(-6)));
    }

    public override void RefreshData()
    {
        if (_cardsView) RenderCards();
        else RenderTable();
    }

    // ---- Table view ------------------------------------------------------------------------

    private void RenderTable()
    {
        var filter = new AttendanceFilter
        {
            Search = txtSearch.Text,
            Status = UiKit.SelectedCode(cboStatus),
            From = _dates?.From,
            To = _dates?.To
        };
        LoadAsync(() => _services.Attendance.List(filter), rows =>
        {
            GridPager.Bind(grid, rows);
            var byOverride = rows.Count(r => r.Status == AttendanceDisplayStatuses.AllowedByOverride);
            var pending = rows.Count(r => r.Status == AttendanceDisplayStatuses.OverridePending);
            lblCount.Text = $"Showing {rows.Count} check-in record(s) · {rows.Count(r => r.Status == AttendanceDisplayStatuses.Denied)} denied" +
                            (byOverride > 0 ? $" · {byOverride} let in by override" : "") + (pending > 0 ? $" · {pending} override(s) pending" : "");
            UpdateButtons();
        });
    }

    private void UpdateButtons() =>
        btnOverride.Enabled = !_cardsView && UiKit.SelectedRow<AttendanceListItem>(grid) is { OverrideRequested: true };

    private void grid_SelectionChanged(object? sender, EventArgs e) => AfterGrid(UpdateButtons);   // after the table's own change

    private void btnOverride_Click(object? sender, EventArgs e)
    {
        if (UiKit.SelectedRow<AttendanceListItem>(grid) is { OverrideRequested: true } row && OverrideReviewForm.Open(FindForm()!, _services, row))
            RefreshData();
    }

    // ---- Cards view --------------------------------------------------------------------------

    private void RenderCards()
    {
        // Cards list athletes: the status filter is their membership status here.
        var filter = new AthleteFilter { Search = txtSearch.Text, MembershipStatus = UiKit.SelectedCode(cboStatus) };
        LoadAsync(() => _services.Athletes.List(filter), athletes =>
        {
            flpCards.SuspendLayout();
            foreach (Control c in flpCards.Controls.Cast<Control>().ToList()) c.Dispose();
            flpCards.Controls.Clear();
            foreach (var a in athletes) flpCards.Controls.Add(BuildCard(a));
            AthleteCards.Fit(flpCards);
            flpCards.ResumeLayout();
            lblCount.Text = $"Showing {athletes.Count} athlete card(s): click a card to check that athlete in";
        });
    }

    private Control BuildCard(AthleteListItem a)
    {
        var validity = a.MembershipStatus switch
        {
            MembershipStatuses.Active => $"Expires {a.MembershipExpiry}",
            MembershipStatuses.Suspended => "Membership suspended",
            _ => "Membership expired"
        };
        return AthleteCards.Build(a.Name, a.BeltRank, a.MembershipStatus, [validity, a.AgeCategory], UiKit.Paper, (_, _) =>
        {
            if (CheckInForm.Open(FindForm()!, _services, a.AthleteId)) RefreshData();
        });
    }

    // ---- Toolbar ------------------------------------------------------------------------------

    private void ShowView(bool cards)
    {
        _cardsView = cards;
        grid.Visible = !cards;
        flpCards.Visible = cards;
        // Table = check-in records (status + dates); cards = athletes (membership status).
        btnDates.Visible = !cards;
        BindStatusFilter();
        UpdateButtons();
    }

    private void BindStatusFilter()
    {
        var wasLoading = Loading;
        Loading = true;
        try
        {
            if (_cardsView)
                UiKit.Bind(cboStatus, ListOption.WithAll(ListOption.FromCodes(MembershipStatuses.All, x => x), "All memberships"), null);
            else
                UiKit.Bind(cboStatus, ListOption.WithAll(ListOption.FromCodes(AttendanceDisplayStatuses.All, x => x), "All check-in records"), null);
        }
        finally
        {
            Loading = wasLoading;
        }
    }

    /// <summary>The dashboard's quick action opens the same dialog as btnCheckIn.</summary>
    public override bool StartMainAction()
    {
        btnCheckIn_Click(btnCheckIn, EventArgs.Empty);
        return true;
    }

    private void btnCheckIn_Click(object sender, EventArgs e)
    {
        if (CheckInForm.Open(FindForm()!, _services)) RefreshData();
    }
}
