using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA.DOMAIN.Common;
using NTA_CRMS.Dialogs;
using NTA_CRMS.UI;

namespace NTA_CRMS.Views.Athletes;

/// <summary>
/// Attendance (mock + spec 3.3): Table = check-in history; Cards = pick a student to open the
/// same check-in view. Admin-only "Override" appears per denied row (status stays Denied).
/// </summary>
public partial class AttendanceTab : DataTabBase
{
    private const string OverrideColumn = "colOverride";
    private readonly AppServices _services;
    private bool _cardsView;

    internal AttendanceTab(AppServices services)
    {
        _services = services;
        InitializeComponent();
        UiKit.StyleGrid(grid);
        UiKit.Primary(btnCheckIn);
        lblTitle.ForeColor = UiKit.Ink;
        flpCards.BackColor = Color.White;
        grid.CellFormatting += grid_CellFormatting;
        lblOverrideNote.Text = "A denied entry stays Denied. Staff can request an override; an Admin approves or rejects it in Business Management → Operations.";
        ShowView(cards: false);
    }

    protected override void InitializeFilters()
    {
        BindStatusFilter();
        // Default to the last 7 days; untick "From" to see everything.
        dtpFrom.Value = DateTime.Today.AddDays(-6);
        dtpFrom.Checked = true;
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
            From = UiKit.CheckedDate(dtpFrom),
            To = UiKit.CheckedDate(dtpTo)
        };
        LoadAsync(() => _services.Attendance.List(filter), rows =>
        {
            grid.DataSource = rows;
            if (_services.Session.IsAdmin) UiKit.ActionColumn(grid, OverrideColumn, "Action", 80);
            var byOverride = rows.Count(r => r.Status == AttendanceDisplayStatuses.AllowedByOverride);
            var pending = rows.Count(r => r.Status == AttendanceDisplayStatuses.OverridePending);
            lblCount.Text = $"Showing {rows.Count} check-in record(s) · {rows.Count(r => r.Status == AttendanceDisplayStatuses.Denied)} denied" +
                            (byOverride > 0 ? $" · {byOverride} let in by override" : "") + (pending > 0 ? $" · {pending} override(s) pending" : "");
        });
    }

    private void grid_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (grid.Columns[e.ColumnIndex].Name != OverrideColumn || UiKit.RowAt<AttendanceListItem>(grid, e.RowIndex) is not { } row) return;
        e.Value = row.OverrideRequested ? "Review" : "";
    }

    private void grid_CellContentClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (grid.Columns[e.ColumnIndex].Name == OverrideColumn && UiKit.RowAt<AttendanceListItem>(grid, e.RowIndex) is { OverrideRequested: true } row
            && OverrideReviewForm.Open(FindForm()!, _services, row))
            RefreshData();
    }

    private void grid_CellDoubleClick(object? sender, DataGridViewCellEventArgs e) { }

    private void grid_SelectionChanged(object? sender, EventArgs e) { }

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
            flpCards.ResumeLayout();
            lblCount.Text = $"Showing {athletes.Count} student card(s) — click a card to check that student in";
        });
    }

    private Control BuildCard(AthleteListItem a)
    {
        var card = new Panel
        {
            Size = new Size(248, 96),
            Margin = new Padding(0, 0, 12, 12),
            BackColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle,
            Cursor = Cursors.Hand
        };
        var name = new Label { Text = a.Name, Font = new Font("Segoe UI", 10F, FontStyle.Bold), ForeColor = UiKit.Ink, Location = new Point(10, 8), Size = new Size(226, 20) };
        var belt = new Label { Text = a.BeltRank, ForeColor = UiKit.Muted, Location = new Point(10, 28), AutoSize = true };
        var badge = UiKit.Badge(a.MembershipStatus, a.MembershipStatus);
        badge.Location = new Point(10, 50);
        var validity = new Label
        {
            Text = a.MembershipStatus switch
            {
                MembershipStatuses.Active => $"Expires {a.MembershipExpiry}",
                MembershipStatuses.Suspended => "Membership suspended",
                _ => "Membership expired"
            },
            ForeColor = UiKit.Muted, Location = new Point(96, 52), AutoSize = true
        };
        var age = new Label { Text = a.AgeCategory, ForeColor = UiKit.Muted, Location = new Point(10, 74), AutoSize = true };
        card.Controls.AddRange([name, belt, badge, validity, age]);

        void Open(object? s, EventArgs e)
        {
            if (CheckInForm.Open(FindForm()!, _services, a.AthleteId)) RefreshData();
        }
        card.Click += Open;
        foreach (Control child in card.Controls) { child.Click += Open; child.Cursor = Cursors.Hand; }
        return card;
    }

    // ---- Toolbar ------------------------------------------------------------------------------

    private void ShowView(bool cards)
    {
        _cardsView = cards;
        grid.Visible = !cards;
        flpCards.Visible = cards;
        // Table = check-in records (status + dates); cards = athletes (membership status).
        lblFrom.Visible = dtpFrom.Visible = lblTo.Visible = dtpTo.Visible = !cards;
        lblOverrideNote.Visible = !cards;
        BindStatusFilter();
        if (cards) { UiKit.Primary(btnCards); UiKit.Secondary(btnTable); }
        else { UiKit.Primary(btnTable); UiKit.Secondary(btnCards); }
        UiKit.Primary(btnCheckIn);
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

    private void btnTable_Click(object sender, EventArgs e) { ShowView(cards: false); RefreshData(); }

    private void btnCards_Click(object sender, EventArgs e) { ShowView(cards: true); RefreshData(); }

    private void btnCheckIn_Click(object sender, EventArgs e)
    {
        if (CheckInForm.Open(FindForm()!, _services)) RefreshData();
    }
}
