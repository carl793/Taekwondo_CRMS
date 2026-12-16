using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA.DOMAIN.Common;
using NTA_CRMS.Dialogs;
using NTA_CRMS.UI;
using NTA_CRMS.UI.Theme;

namespace NTA_CRMS.Views.Development;

/// <summary>
/// Development &amp; Retention → Athlete Records (version 3 design). Columns: Athlete · Belt ·
/// Specialization · Category ("Teens · Fin") · Membership · Expires · Last check-in. Table or cards;
/// Open profile (or a double-click, or a click on a card) opens the athlete's full profile (personal
/// details, membership, attendance, payments, and — when the plan tracks development — promotion and
/// tournament history). Editing stays in the profile (Manager+).
/// </summary>
public partial class AthleteRecordsTab : DataTabBase
{
    private readonly AppServices _services;
    private bool _cardsView;

    internal AthleteRecordsTab(AppServices services)
    {
        _services = services;
        InitializeComponent();
        flpCards.Resize += (_, _) => AthleteCards.Fit(flpCards);   // each row fills the width
        UiKit.StyleGrid(grid);
        UiKit.Primary(btnOpen);
        if (Skin.On) Skin.Icon(txtSearch, Icons.Search);
        else flpCards.BackColor = Color.White;
        grid.DataBindingComplete += (_, _) => UiKit.Columns(grid,
            (nameof(AthleteRecordItem.Athlete), "Athlete", 22),
            (nameof(AthleteRecordItem.BeltRank), "Belt", 11),
            (nameof(AthleteRecordItem.Specialization), "Specialization", 14),
            (nameof(AthleteRecordItem.Category), "Category", 17),
            (nameof(AthleteRecordItem.MembershipStatus), "Membership", 13),
            (nameof(AthleteRecordItem.ValidUntil), "Expires", 12),
            (nameof(AthleteRecordItem.LastCheckIn), "Last check-in", 13));
        // Ten a page in both views: the cards show the page the pager is on.
        GridPager.For(grid).PageChanged += () => { if (_cardsView) RenderCards(GridPager.For(grid).Current<AthleteRecordItem>().ToList()); };
        Pills.Set(flpView, [("table", "Table"), ("cards", "Cards")], "table", view =>
        {
            ShowView(cards: Equals(view, "cards"));
            RefreshData();
        });
        ShowView(cards: false);
    }

    public override string HelpText =>
        "Every athlete's record: personal details, membership, attendance and payments, and (when the plan includes development) " +
        "promotion tests and tournaments. Open profile, a double-click, or a click on a card opens it; Managers and Admins edit from there.";

    public override string HelpNote =>
        "Category is the age category and the weight category, kept up to date from the birthdate and the weight. Last check-in counts let-in visits only.";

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
            GridPager.Bind(grid, rows);
            if (_cardsView) RenderCards(GridPager.For(grid).Current<AthleteRecordItem>().ToList());
            var active = rows.Count(r => r.MembershipStatus == MembershipStatuses.Active);
            lblCount.Text = $"Showing {rows.Count} athlete(s) · {active} with an active membership" + (_cardsView ? " · click a card to open the profile" : "");
        });
    }

    private void grid_CellDoubleClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (UiKit.RowAt<AthleteRecordItem>(grid, e.RowIndex) is { } row) OpenProfile(row.AthleteId);
    }

    private void grid_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode != Keys.Enter || UiKit.SelectedRow<AthleteRecordItem>(grid) is not { } row) return;
        e.Handled = true;
        OpenProfile(row.AthleteId);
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
        AthleteCards.Fit(flpCards);
        flpCards.ResumeLayout();
    }

    private Control BuildCard(AthleteRecordItem a)
    {
        var validity = a.MembershipStatus switch
        {
            MembershipStatuses.Active => $"Expires {a.ValidUntil}",
            MembershipStatuses.Suspended => "Membership suspended",
            _ => "Membership expired"
        };
        return AthleteCards.Build(a.Athlete, a.BeltRank, a.MembershipStatus,
            [validity, $"{a.Category} · {a.Specialization}", $"Last check-in: {a.LastCheckIn}"], Color.White, (_, _) => OpenProfile(a.AthleteId));
    }

    // ---- Toolbar ------------------------------------------------------------------------

    private void ShowView(bool cards)
    {
        _cardsView = cards;
        grid.Visible = !cards;
        flpCards.Visible = cards;
        btnOpen.Visible = !cards;   // a card opens its profile when clicked
    }
}
