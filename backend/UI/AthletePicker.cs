using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA.DOMAIN.Common;
using NTA_CRMS.Dialogs;

namespace NTA_CRMS.UI;

/// <summary>
/// One-to-many athlete picker shared by promotion tests and tournament rosters: a checkbox list
/// with search and filters, "Select all matching" (every page) and a live count. Ticking an athlete who lacks the
/// sessions for a test asks for the reason right away; the service checks everything again.
/// </summary>
public partial class AthletePicker : UserControl
{
    private readonly PickGrid<AthletePickRow> _pick;
    private readonly Dictionary<Guid, string> _reasons = new();
    private Dictionary<Guid, string> _problems = new();
    private Func<bool, List<AthletePickRow>>? _load;
    private List<AthletePickRow> _all = new();
    private bool _forTest, _loading;

    public AthletePicker()
    {
        InitializeComponent();
        _pick = new PickGrid<AthletePickRow>(grid, r => r.AthleteId, r => r.Blocked is null);
        _pick.Changed += ShowCount;
        _pick.BeforePick = AskReason;
        grid.CellFormatting += grid_CellFormatting;
        UiKit.Secondary(btnAll, btnClear);
        ShowCount();
    }

    /// <summary>Raised after the selection changed.</summary>
    internal event Action? SelectionChanged;

    /// <param name="load">Loads the rows; the flag asks for everyone, not only those who meet the requirements.</param>
    /// <param name="first">The first rows, already read in the background (what <paramref name="load"/> gives for the
    /// first view: everyone for a tournament, those who qualify for a test); null reads them here.</param>
    internal void Setup(bool forTest, Func<bool, List<AthletePickRow>> load, List<AthletePickRow>? first = null)
    {
        _forTest = forTest;
        _load = load;
        chkEveryone.Visible = forTest;
        foreach (var c in new Control[] { lblAge, cboAge, lblDiscipline, cboDiscipline }) c.Visible = !forTest;
        Reload(first);
    }

    /// <summary>The flag <see cref="Setup"/>'s first read uses (before anyone ticks "Show everyone").</summary>
    internal static bool FirstEveryone(bool forTest) => !forTest;

    internal int Count => _pick.Picked.Count;

    internal List<PromotionPick> TestPicks() => _pick.Picked.Select(id => new PromotionPick(id, _reasons.GetValueOrDefault(id))).ToList();

    internal List<RosterPick> RosterPicks() => _pick.Picked.Select(id => new RosterPick(id)).ToList();

    /// <summary>Shows why the service refused each athlete, next to their name.</summary>
    internal void ShowProblems(Dictionary<Guid, string> problems)
    {
        _problems = problems;
        grid.Invalidate();
    }

    internal void Reload() => Reload(null);

    private void Reload(List<AthletePickRow>? rows)
    {
        if (_load is null) return;
        _all = rows ?? _load(chkEveryone.Checked || !_forTest);
        // Someone already picked stays in the list even if the reload would leave them out.
        _loading = true;
        try
        {
            UiKit.Bind(cboBelt, ListOption.WithAll(_all.Select(r => (r.BeltRankId, r.Belt)).Distinct().Select(b => new ListOption(b.BeltRankId, b.Belt)), "All belts"), UiKit.SelectedGuid(cboBelt));
            UiKit.Bind(cboGender, ListOption.WithAll(ListOption.FromCodes(Genders.All, g => g), "Everyone"), UiKit.SelectedCode(cboGender));
            UiKit.Bind(cboAge, ListOption.WithAll(_all.Where(r => r.AgeCategory is not null).Select(r => r.AgeCategory!).Distinct().Select(a => new ListOption(a, a)), "All ages"), UiKit.SelectedCode(cboAge));
            UiKit.Bind(cboDiscipline, ListOption.WithAll(ListOption.FromCodes(Specializations.All, s => s), "All disciplines"), UiKit.SelectedCode(cboDiscipline));
            foreach (var combo in new[] { cboBelt, cboGender, cboAge, cboDiscipline }) if (combo.SelectedIndex < 0) combo.SelectedIndex = 0;
        }
        finally { _loading = false; }
        ApplyFilter();
    }

    private void ApplyFilter()
    {
        var text = txtSearch.Text.Trim();
        var belt = UiKit.SelectedGuid(cboBelt);
        var gender = UiKit.SelectedCode(cboGender);
        var age = UiKit.SelectedCode(cboAge);
        var discipline = UiKit.SelectedCode(cboDiscipline);
        _pick.Bind(_all.Where(r =>
            (text.Length == 0 || r.Athlete.Contains(text, StringComparison.OrdinalIgnoreCase))
            && (belt is null || r.BeltRankId == belt) && (gender is null || r.Gender == gender)
            && (_forTest || ((age is null || r.AgeCategory == age) && (discipline is null || r.Discipline == discipline)))).ToList());
        foreach (var name in _forTest
                     ? new[] { nameof(AthletePickRow.Age), nameof(AthletePickRow.Weight), nameof(AthletePickRow.Discipline), nameof(AthletePickRow.Division), nameof(AthletePickRow.Gender) }
                     : new[] { nameof(AthletePickRow.NextBelt), nameof(AthletePickRow.Sessions), nameof(AthletePickRow.Membership) })
            if (grid.Columns[name] is { } column) column.Visible = false;
        if (grid.Columns[nameof(AthletePickRow.Athlete)] is { } athlete) athlete.FillWeight = 130;
        if (grid.Columns[nameof(AthletePickRow.Note)] is { } note) note.FillWeight = 190;
        if (grid.Columns[nameof(AthletePickRow.Division)] is { } division) division.FillWeight = 190;
        if (grid.Columns[nameof(AthletePickRow.Age)] is { } ageColumn) ageColumn.FillWeight = 45;
        ShowCount();
    }

    private bool AskReason(AthletePickRow row)
    {
        if (!_forTest || row.IsEligible) return true;
        var reason = ReasonPromptForm.Ask(FindForm()!, "Reason required",
            $"{row.Athlete} has {row.Sessions} sessions. Why may they test anyway? * (kept with the entry and in the audit log)", "Add athlete");
        if (reason is null) return false;
        _reasons[row.AthleteId] = reason;
        return true;
    }

    private void grid_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (grid.Columns[e.ColumnIndex].DataPropertyName != nameof(AthletePickRow.Note) || UiKit.RowAt<AthletePickRow>(grid, e.RowIndex) is not { } row) return;
        if (_problems.TryGetValue(row.AthleteId, out var problem))
        {
            e.Value = problem;
            if (e.CellStyle is not null) e.CellStyle.ForeColor = UiKit.Danger;
        }
        else if (_reasons.TryGetValue(row.AthleteId, out var reason) && _pick.Picked.Contains(row.AthleteId)) e.Value = "Reason: " + reason;
    }

    private void ShowCount()
    {
        lblPicked.Text = $"{_pick.Picked.Count} selected";
        SelectionChanged?.Invoke();
    }

    private void Filter_Changed(object? sender, EventArgs e) { if (!_loading && _load is not null) ApplyFilter(); }

    private void chkEveryone_CheckedChanged(object? sender, EventArgs e) => Reload();

    /// <summary>Only athletes who need no reason: exceptions are ticked one by one.</summary>
    private void btnAll_Click(object? sender, EventArgs e) => _pick.PickAllShown(r => !_forTest || r.IsEligible);

    private void btnClear_Click(object? sender, EventArgs e) => _pick.Clear();
}
