using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA_CRMS.UI;
using NTA_CRMS.UI.Theme;

namespace NTA_CRMS.Dialogs;

/// <summary>Adds many athletes to an open test or roster in one save.</summary>
public partial class AddAthletesForm : Form
{
    private readonly Func<AthletePicker, BulkResult> _save;

    private AddAthletesForm(string title, string intro, Func<AthletePicker, BulkResult> save)
    {
        _save = save;
        InitializeComponent();
        Skin.Attach(this);
        Text = title;
        lblIntro.Text = intro;
        lblError.ForeColor = UiKit.Danger;
        UiKit.Primary(btnSave);
        UiKit.Secondary(btnCancel);
        picker.SelectionChanged += () => { btnSave.Enabled = picker.Count > 0; btnSave.Text = picker.Count > 0 ? $"Add ({picker.Count})" : "Add"; };
        btnSave.Enabled = false;
    }

    internal static bool ToTest(IWin32Window owner, AppServices services, Guid testId, PromotionTestFormModel test)
    {
        // The list is read in the background ("Opening..." if the database is slow).
        if (!Opening.Load(owner, () => services.PromotionTests.Candidates(testId, AthletePicker.FirstEveryone(true)), out var rows)) return false;
        using var form = new AddAthletesForm($"Add athletes to {test.Name}",
            "Athletes with enough sessions are listed. Tick \"Show everyone\" to add others with a reason." + Fee(test.FeeAmount),
            p => services.PromotionTests.AddParticipants(testId, p.TestPicks()));
        form.picker.Setup(true, everyone => services.PromotionTests.Candidates(testId, everyone), rows);
        return form.ShowDialog(owner) == DialogResult.OK;
    }

    internal static bool ToTournament(IWin32Window owner, AppServices services, Guid tournamentId, TournamentFormModel tournament)
    {
        if (!Opening.Load(owner, () => services.Tournaments.Candidates(tournamentId, tournament.EventDate), out var rows)) return false;
        using var form = new AddAthletesForm($"Add athletes to {tournament.Name}",
            "Active members, with the division each gets on the event date." + Fee(tournament.FeeAmount),
            p => services.Tournaments.AddEntries(tournamentId, p.RosterPicks()));
        form.picker.Setup(false, _ => services.Tournaments.Candidates(tournamentId, tournament.EventDate), rows);
        return form.ShowDialog(owner) == DialogResult.OK;
    }

    private static string Fee(decimal fee) => fee > 0 ? $" One unpaid fee of {AppClock.FormatMoney(fee)} is raised per athlete." : "";

    private void btnSave_Click(object? sender, EventArgs e)
    {
        lblError.Text = "";
        var result = _save(picker);
        if (!result.Succeeded)
        {
            picker.ShowProblems(result.Problems);
            lblError.Text = string.Join(Environment.NewLine, result.Errors.Take(4)) + (result.Errors.Count > 4 ? $"{Environment.NewLine}...and {result.Errors.Count - 4} more" : "");
            return;
        }
        UiKit.ShowInfo(this, result.Message, Text);
        DialogResult = DialogResult.OK;
        Close();
    }
}
