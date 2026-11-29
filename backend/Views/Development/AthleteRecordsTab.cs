using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA.DOMAIN.Common;
using NTA_CRMS.Dialogs;
using NTA_CRMS.UI;

namespace NTA_CRMS.Views.Development;

/// <summary>
/// Development &amp; Retention → Athlete Records. Table or cards; either opens the athlete's full
/// profile (personal details, membership, attendance, payments, and — when the plan tracks
/// development — promotion and tournament history). Editing stays in the profile (Manager+).
/// </summary>
public partial class AthleteRecordsTab : DataTabBase
{
    private const string OpenColumn = "colOpen";
    private readonly AppServices _services;
    private bool _cardsView;

    internal AthleteRecordsTab(AppServices services)
    {
        _services = services;
        InitializeComponent();
        UiKit.StyleGrid(grid);
        UiKit.Primary(btnOpen);
        lblTitle.ForeColor = UiKit.Ink;
        flpCards.BackColor = Color.White;
        grid.CellFormatting += grid_CellFormatting;
        ShowView(cards: false);
    }

    protected override void InitializeFilters()
    {
        var lookups = _services.AthleteRecords.LoadLookups();
        UiKit.Bind(cboBelt, ListOption.WithAll(lookups.BeltRankOptions(), "All belts"));
        UiKit.Bind(cboStatus, ListOption.WithAll(ListOption.FromCodes(MembershipStatuses.All, s => s), "All memberships"));
        UiKit.Bind(cboSpec, ListOption.WithAll(ListOption.FromCodes(Specializations.All, s => s), "All specializations"));
    }

    public override void RefreshData()
    {
        var filter = new AthleteRecordFilter
        {
            Search = txtSearch.Text,
            BeltRankId = UiKit.SelectedGuid(cboBelt),
            MembershipStatus = UiKit.SelectedCode(cboStatus),
            Specialization = UiKit.SelectedCode(cboSpec)
        };
        LoadAsync(() => _services.AthleteRecords.List(filter), rows =>
        {
            if (_cardsView) RenderCards(rows);
            else
            {
                grid.DataSource = rows;
                UiKit.ActionColumn(grid, OpenColumn, "Profile", 80);
            }
            var active = rows.Count(r => r.MembershipStatus == MembershipStatuses.Active);
            lblCount.Text = $"Showing {rows.Count} athlete(s) · {active} with an active membership";
        });
    }

    private void grid_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (grid.Columns[e.ColumnIndex].Name == OpenColumn && e.RowIndex >= 0) e.Value = "Open";
    }

    private void grid_CellContentClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (grid.Columns[e.ColumnIndex].Name == OpenColumn && UiKit.RowAt<AthleteRecordItem>(grid, e.RowIndex) is { } row)
            OpenProfile(row.AthleteId);
    }

    private void grid_CellDoubleClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (UiKit.RowAt<AthleteRecordItem>(grid, e.RowIndex) is { } row) OpenProfile(row.AthleteId);
    }

    private void btnOpen_Click(object? sender, EventArgs e)
    {
        if (UiKit.SelectedRow<AthleteRecordItem>(grid) is { } row) OpenProfile(row.AthleteId);
        else UiKit.ShowInfo(FindForm(), "Select an athlete first.", "Athlete records");
    }

    private void OpenProfile(Guid athleteId)
    {
        if (AthleteProfileForm.Open(FindForm()!, _services, athleteId)) RefreshData();
    }

    // ---- Cards view ---------------------------------------------------------------------

    private void RenderCards(List<AthleteRecordItem> rows)
    {
        flpCards.SuspendLayout();
        foreach (Control c in flpCards.Controls.Cast<Control>().ToList()) c.Dispose();
        flpCards.Controls.Clear();
        foreach (var r in rows) flpCards.Controls.Add(BuildCard(r));
        flpCards.ResumeLayout();
    }

    private Control BuildCard(AthleteRecordItem a)
    {
        var card = new Panel
        {
            Size = new Size(248, 124),
            Margin = new Padding(0, 0, 12, 12),
            BackColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle,
            Cursor = Cursors.Hand
        };
        var initials = new Label
        {
            Text = Initials(a.Athlete),
            Size = new Size(36, 36),
            Location = new Point(10, 10),
            TextAlign = ContentAlignment.MiddleCenter,
            BackColor = UiKit.Canvas,
            ForeColor = UiKit.Ink,
            Font = new Font("Segoe UI", 9F, FontStyle.Bold)
        };
        var name = new Label { Text = a.Athlete, Font = new Font("Segoe UI", 10F, FontStyle.Bold), ForeColor = UiKit.Ink, Location = new Point(54, 10), Size = new Size(184, 20), AutoEllipsis = true };
        var belt = new Label { Text = a.BeltRank, ForeColor = UiKit.Muted, Location = new Point(54, 30), AutoSize = true };
        var badge = UiKit.Badge(a.MembershipStatus, a.MembershipStatus);
        badge.Location = new Point(10, 56);
        var validity = new Label
        {
            Text = a.MembershipStatus switch
            {
                MembershipStatuses.Active => $"Expires {a.ValidUntil}",
                MembershipStatuses.Suspended => "Membership suspended",
                _ => "Membership expired"
            },
            ForeColor = UiKit.Muted, Location = new Point(96, 58), AutoSize = true
        };
        var category = new Label { Text = $"{a.AgeCategory} · {a.WeightCategory} · {a.Specialization}", ForeColor = UiKit.Muted, Location = new Point(10, 82), Size = new Size(228, 18), AutoEllipsis = true };
        var last = new Label { Text = $"Last check-in: {a.LastCheckIn}", ForeColor = UiKit.Muted, Location = new Point(10, 100), AutoSize = true };
        card.Controls.AddRange([initials, name, belt, badge, validity, category, last]);

        void Open(object? s, EventArgs e) => OpenProfile(a.AthleteId);
        card.Click += Open;
        foreach (Control child in card.Controls) { child.Click += Open; child.Cursor = Cursors.Hand; }
        return card;
    }

    private static string Initials(string name) =>
        string.Concat(name.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(p => char.ToUpperInvariant(p[0])));

    // ---- Toolbar ------------------------------------------------------------------------

    private void ShowView(bool cards)
    {
        _cardsView = cards;
        grid.Visible = !cards;
        flpCards.Visible = cards;
        btnOpen.Visible = !cards;   // a card opens its profile when clicked
        if (cards) { UiKit.Primary(btnCards); UiKit.Secondary(btnTable); }
        else { UiKit.Primary(btnTable); UiKit.Secondary(btnCards); }
    }

    private void btnTable_Click(object? sender, EventArgs e) { ShowView(cards: false); RefreshData(); }

    private void btnCards_Click(object? sender, EventArgs e) { ShowView(cards: true); RefreshData(); }
}
