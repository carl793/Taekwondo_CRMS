using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA.DOMAIN.Common;
using NTA_CRMS.UI;
using NTA_CRMS.UI.Theme;

namespace NTA_CRMS.Dialogs;

/// <summary>
/// Everyone's result in one form: Passed, Failed or Absent per athlete, saved together. An unpaid
/// athlete needs a reason (a Manager's decision, audited) to pass or fail.
/// </summary>
public partial class RecordResultsForm : Form
{
    private const string ResultColumn = "colResult", ReasonColumn = "colReason", NotesColumn = "colNotes", ProblemColumn = "colProblem";
    private readonly AppServices _services;
    private readonly Guid _testId;
    private readonly List<PromotionParticipantRow> _rows;

    private RecordResultsForm(AppServices services, Guid testId, PromotionTestDetail detail)
    {
        _services = services;
        _testId = testId;
        _rows = detail.Participants.Where(p => p.IsActive).ToList();
        InitializeComponent();
        Skin.Attach(this);
        UnsavedChanges.Guard(this);   // Cancel, Esc or X asks before typed changes are lost
        Text = $"Results: {detail.Form.Name}";
        lblIntro.Text = "Passed: the athlete moves to the belt shown and the session count restarts. Failed and Absent change nothing; sessions are kept. " +
                        "Saving completes the test. An unpaid athlete needs a reason to pass or fail.";
        lblError.ForeColor = UiKit.Danger;
        UiKit.Primary(btnSave);
        UiKit.Secondary(btnCancel, btnAllPassed);
        BuildGrid();
        ShowTotals();
    }

    internal static bool Open(IWin32Window owner, AppServices services, Guid testId, PromotionTestDetail detail)
    {
        using var form = new RecordResultsForm(services, testId, detail);
        return form.ShowDialog(owner) == DialogResult.OK;
    }

    private void BuildGrid()
    {
        UiKit.StyleGrid(grid);
        grid.ReadOnly = false;
        grid.EditMode = DataGridViewEditMode.EditOnEnter;
        grid.SelectionMode = DataGridViewSelectionMode.CellSelect;
        void Text(string name, string header, float weight, bool readOnly) =>
            grid.Columns.Add(new DataGridViewTextBoxColumn { Name = name, HeaderText = header, FillWeight = weight, ReadOnly = readOnly, SortMode = DataGridViewColumnSortMode.NotSortable });
        Text("colAthlete", "Athlete", 120, true);
        Text("colBelts", "Testing for", 100, true);
        Text("colPayment", "Payment", 80, true);
        var result = new DataGridViewComboBoxColumn { Name = ResultColumn, HeaderText = "Result *", FillWeight = 70, FlatStyle = FlatStyle.Flat, SortMode = DataGridViewColumnSortMode.NotSortable };
        result.Items.AddRange(PromotionResults.Recordable.Cast<object>().ToArray());
        grid.Columns.Add(result);
        Text(ReasonColumn, "Reason if unpaid", 130, false);
        Text(NotesColumn, "Notes", 110, false);
        Text(ProblemColumn, "", 130, true);
        foreach (var r in _rows)
        {
            var i = grid.Rows.Add();
            grid.Rows[i].SetValues(r.Athlete, r.Belts, r.Payment);
            grid.Rows[i].Cells[ReasonColumn].Value = r.UnpaidAllowed ? "(already allowed)" : "";
            grid.Rows[i].Tag = r;
            grid.Rows[i].Cells[ReasonColumn].ReadOnly = !r.IsOwed || r.UnpaidAllowed;
        }
    }

    private string? ResultOf(DataGridViewRow row) => row.Cells[ResultColumn].Value as string;

    private void ShowTotals()
    {
        var results = grid.Rows.Cast<DataGridViewRow>().Select(ResultOf).ToList();
        lblTotals.Text = $"{results.Count(r => r == PromotionResults.Passed)} passed · {results.Count(r => r == PromotionResults.Failed)} failed · " +
                         $"{results.Count(r => r == PromotionResults.Absent)} absent · {results.Count(r => r is null)} to record";
    }

    /// <summary>Commits the combo at once, so the totals don't lag one click behind.</summary>
    private void grid_CurrentCellDirtyStateChanged(object? sender, EventArgs e)
    {
        if (grid.IsCurrentCellDirty && grid.CurrentCell?.OwningColumn?.Name == ResultColumn) grid.CommitEdit(DataGridViewDataErrorContexts.Commit);
    }

    private void grid_CellValueChanged(object? sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex >= 0) ShowTotals();
    }

    private void grid_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex >= 0 && grid.Columns[e.ColumnIndex].Name == ProblemColumn && e.CellStyle is not null) e.CellStyle.ForeColor = UiKit.Danger;
    }

    private void btnAllPassed_Click(object? sender, EventArgs e)
    {
        foreach (DataGridViewRow row in grid.Rows) row.Cells[ResultColumn].Value = PromotionResults.Passed;
        ShowTotals();
    }

    private void btnSave_Click(object? sender, EventArgs e)
    {
        grid.EndEdit();
        lblError.Text = "";
        var inputs = grid.Rows.Cast<DataGridViewRow>().Select(row => (Row: (PromotionParticipantRow)row.Tag!, Grid: row))
            .Select(x => new TestResultInput(x.Row.ParticipantId, ResultOf(x.Grid) ?? "", x.Grid.Cells[NotesColumn].Value as string,
                x.Row.UnpaidAllowed ? null : x.Grid.Cells[ReasonColumn].Value as string)).ToList();
        var passed = inputs.Count(i => i.Result == PromotionResults.Passed);
        if (inputs.All(i => i.Result.Length > 0) && !UiKit.Confirm(this, $"Save the results of {inputs.Count} athlete(s)?\n\n{lblTotals.Text}\n\n{passed} belt(s) will change. This completes the test.", Text)) return;
        var result = _services.PromotionTests.RecordResults(_testId, inputs);
        foreach (DataGridViewRow row in grid.Rows) row.Cells[ProblemColumn].Value = result.Problems.GetValueOrDefault(((PromotionParticipantRow)row.Tag!).ParticipantId, "");
        if (!result.Succeeded)
        {
            lblError.Text = result.Problems.Count > 0 ? result.Errors[0] + " See the last column." : result.ErrorText;
            return;
        }
        UiKit.ShowInfo(this, result.Message, "Results recorded");
        DialogResult = DialogResult.OK;
        Close();
    }
}
