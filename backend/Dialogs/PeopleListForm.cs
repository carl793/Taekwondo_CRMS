using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA_CRMS.UI;
using NTA_CRMS.UI.Theme;

namespace NTA_CRMS.Dialogs;

/// <summary>
/// The campaign planner's people list (QA round, 2026-12-16), in two uses:
///   - Choose: tick athletes one by one (or every one matching the search) for a campaign of chosen people;
///   - See who: the people a group's rules find today, read-only.
/// Ten rows a page, like every list; the selection is kept by id, so it survives searching and paging.
/// </summary>
public partial class PeopleListForm : Form
{
    private const string AnyShown = "any", ActiveShown = "active", EndedShown = "ended";

    private readonly List<AudiencePerson> _people;
    private readonly PickGrid<AudiencePerson>? _pick;

    private PeopleListForm(string title, string intro, List<AudiencePerson> people, IEnumerable<Guid>? picked)
    {
        _people = people;
        InitializeComponent();
        Skin.Attach(this);
        Text = title;
        lblIntro.Text = intro;
        UiKit.Secondary(btnAll, btnClear, btnCancel);
        UiKit.Primary(btnOk);
        UiKit.Bind(cboShow, [new ListOption(AnyShown, "Any"), new ListOption(ActiveShown, "Active now"), new ListOption(EndedShown, "Ended")]);
        if (picked is not null)
        {
            _pick = new PickGrid<AudiencePerson>(grid, p => p.Id);
            foreach (var id in picked) _pick.Picked.Add(id);
            _pick.Changed += ShowPicked;
        }
        else
        {
            UiKit.StyleGrid(grid);
            btnAll.Visible = btnClear.Visible = btnOk.Visible = false;
            btnCancel.Text = "Close";
            AcceptButton = btnCancel;
        }
        grid.DataBindingComplete += (_, _) => UiKit.Columns(grid,
            (nameof(AudiencePerson.Name), "Name", 30), (nameof(AudiencePerson.Membership), "Membership", 26),
            (nameof(AudiencePerson.Belt), "Belt", 18), (nameof(AudiencePerson.EmailNote), "Email", 26));
        Load += (_, _) => Filter();
    }

    /// <summary>Choose athletes one by one. Returns the chosen ids, or null when cancelled.</summary>
    internal static HashSet<Guid>? Choose(IWin32Window owner, AppServices services, IEnumerable<Guid> picked)
    {
        if (!Opening.Load(owner, services.Campaigns.ChoosablePeople, out var people)) return null;
        using var form = new PeopleListForm("Choose people",
            "Tick the athletes this campaign is for (members, active or ended; suspended members are never included). " +
            "Search narrows the list; \"Select all matching\" ticks everyone the search finds, on every page.", people, picked);
        return form.ShowDialog(owner) == DialogResult.OK ? form._pick!.Picked.ToHashSet() : null;
    }

    /// <summary>The people a group's rules find today (read-only).</summary>
    internal static void ShowList(IWin32Window owner, AudiencePreview preview)
    {
        using var form = new PeopleListForm("Who matches today", $"{preview.Text}. {preview.Summary}.", preview.People, null);
        form.ShowDialog(owner);
    }

    private List<AudiencePerson> Matching()
    {
        var search = txtSearch.Text.Trim();
        var show = UiKit.SelectedCode(cboShow) ?? AnyShown;
        return _people.Where(p =>
                (search.Length == 0 || p.Name.Contains(search, StringComparison.CurrentCultureIgnoreCase)) &&
                (show == AnyShown || (show == ActiveShown) == p.Membership.StartsWith("Active", StringComparison.Ordinal)))
            .ToList();
    }

    private void Filter()
    {
        GridPager.ToStart(this);
        var rows = Matching();
        if (_pick is not null) _pick.Bind(rows);
        else GridPager.Bind(grid, rows);
        ShowPicked();
    }

    private void ShowPicked()
    {
        var shown = GridPager.AllRows(grid)?.Count ?? 0;
        lblPicked.Text = _pick is null
            ? $"{_people.Count} {(_people.Count == 1 ? "person" : "people")}" + (shown != _people.Count ? $" · {shown} match the search" : "")
            : $"{_pick.Picked.Count} chosen · {shown} shown";
        btnOk.Enabled = _pick is { Picked.Count: > 0 };
    }

    private void Filter_Changed(object? sender, EventArgs e)
    {
        if (IsHandleCreated) Filter();
    }

    private void btnAll_Click(object? sender, EventArgs e) => _pick?.PickAllShown();

    private void btnClear_Click(object? sender, EventArgs e) => _pick?.Clear();

    private void btnOk_Click(object? sender, EventArgs e)
    {
        DialogResult = DialogResult.OK;
        Close();
    }
}
