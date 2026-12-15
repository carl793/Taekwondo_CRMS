using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA_CRMS.UI;
using NTA_CRMS.UI.Theme;

namespace NTA_CRMS.Dialogs;

/// <summary>
/// Creates or edits a promotion test or a tournament. Creating one picks its athletes in the same
/// form: everything (event, entries, one fee each) is saved together or not at all.
/// </summary>
public partial class EventForm : Form
{
    private readonly AppServices _services;
    private readonly bool _isTest;
    private readonly Guid? _id;

    private EventForm(AppServices services, bool isTest, Guid? id)
    {
        _services = services;
        _isTest = isTest;
        _id = id;
        InitializeComponent();
        Skin.Attach(this);
        UnsavedChanges.Guard(this);   // Cancel, Esc or X asks before typed changes are lost
        UiKit.Primary(btnSave);
        UiKit.Secondary(btnCancel);
        lblError.ForeColor = UiKit.Danger;
        lblOrganizer.Visible = txtOrganizer.Visible = !isTest;
        chkDue.Text = isTest ? "Payment due date" : "Registration deadline";
    }

    /// <summary>Set when something was saved.</summary>
    internal Guid SavedId { get; private set; }

    internal static Guid? NewTest(IWin32Window owner, AppServices services) => ShowNew(owner, services, isTest: true);

    internal static Guid? NewTournament(IWin32Window owner, AppServices services) => ShowNew(owner, services, isTest: false);

    private static Guid? ShowNew(IWin32Window owner, AppServices services, bool isTest)
    {
        // The new event's defaults and its first list of athletes, read in the background ("Opening..." if the
        // database is slow); the list is read for the event's default date, as the picker would read it here.
        var first = AthletePicker.FirstEveryone(isTest);
        if (!Opening.Load(owner, () =>
            {
                if (isTest)
                {
                    var test = services.PromotionTests.New();
                    return (test: test, tournament: (TournamentFormModel?)null, date: test.EventDate,
                            rows: services.PromotionTests.Candidates(null, first, test.EventDate));
                }
                var tournament = services.Tournaments.New();
                return (test: (PromotionTestFormModel?)null, tournament: tournament, date: tournament.EventDate,
                        rows: services.Tournaments.Candidates(null, tournament.EventDate));
            }, out var data)) return null;
        using var form = new EventForm(services, isTest, null);
        if (data.test is { } m)
            form.Fill(m.Name, m.EventDate, m.StartTime, m.Venue, null, m.FeeAmount, m.PaymentDueDate, m.Notes);
        else if (data.tournament is { } t)
            form.Fill(t.Name, t.EventDate, t.StartTime, t.Venue, t.Organizer, t.FeeAmount, t.RegistrationDeadline, t.Notes);
        form.Text = isTest ? "New promotion test" : "New tournament";
        form.btnSave.Text = isTest ? "Create test" : "Create";
        form.lblPick.Text = isTest
            ? "Athletes with enough sessions are listed. Tick \"Show everyone\" to add others with a reason. More can be added later while the test is open."
            : "Active members, with the division each gets on the event date. More can be added later, until the roster is submitted.";
        form.picker.Setup(isTest, everyone => isTest
            ? services.PromotionTests.Candidates(null, everyone, UiKit.ToDateOnly(form.dtpDate))
            : services.Tournaments.Candidates(null, UiKit.ToDateOnly(form.dtpDate)),
            // The rows read above, unless the date field had to change the default date (then they are read here).
            UiKit.ToDateOnly(form.dtpDate) == data.date ? data.rows : null);
        form.picker.SelectionChanged += form.ShowTotal;
        form.ShowTotal();
        return form.ShowDialog(owner) == DialogResult.OK ? form.SavedId : null;
    }

    internal static bool EditTest(IWin32Window owner, AppServices services, PromotionTestFormModel m)
    {
        using var form = new EventForm(services, true, m.PromotionTestId);
        form.Fill(m.Name, m.EventDate, m.StartTime, m.Venue, null, m.FeeAmount, m.PaymentDueDate, m.Notes);
        return form.ShowEdit(owner, "Edit promotion test");
    }

    internal static bool EditTournament(IWin32Window owner, AppServices services, TournamentFormModel m)
    {
        using var form = new EventForm(services, false, m.TournamentId);
        form.Fill(m.Name, m.EventDate, m.StartTime, m.Venue, m.Organizer, m.FeeAmount, m.RegistrationDeadline, m.Notes);
        return form.ShowEdit(owner, "Edit tournament");
    }

    private bool ShowEdit(IWin32Window owner, string title)
    {
        Text = title;
        picker.Visible = false;
        lblPick.Text = "The fee can be changed only while nobody has paid it. A new date moves the unpaid fees' due date.";
        ClientSize = new Size(ClientSize.Width, 220);
        return ShowDialog(owner) == DialogResult.OK;
    }

    private void Fill(string name, DateOnly date, TimeOnly? time, string? venue, string? organizer, decimal fee, DateOnly? due, string? notes)
    {
        txtName.Text = name;
        UiKit.SetDate(dtpDate, date);
        chkTime.Checked = time is not null;
        dtpTime.Value = DateTime.Today.Add((time ?? new TimeOnly(9, 0)).ToTimeSpan());
        dtpTime.Enabled = chkTime.Checked;
        txtVenue.Text = venue;
        txtOrganizer.Text = organizer;
        numFee.Value = Math.Clamp(fee, numFee.Minimum, numFee.Maximum);
        chkDue.Checked = due is not null;
        UiKit.SetDate(dtpDue, due ?? date);
        dtpDue.Enabled = chkDue.Checked;
        txtNotes.Text = notes;
    }

    private void ShowTotal()
    {
        if (_id is not null) return;
        var total = numFee.Value * picker.Count;
        btnSave.Text = picker.Count == 0 ? _isTest ? "Create test" : "Create" : $"Create ({picker.Count})";
        lblError.ForeColor = UiKit.Muted;
        lblError.Text = picker.Count == 0 ? "" : total > 0 ? $"{picker.Count} athlete(s) × {AppClock.FormatMoney(numFee.Value)} = {AppClock.FormatMoney(total)} in unpaid fees." : $"{picker.Count} athlete(s), free.";
    }

    private void dtpDate_ValueChanged(object? sender, EventArgs e)
    {
        if (!chkDue.Checked) dtpDue.Value = dtpDate.Value;
        if (_id is null && IsHandleCreated) picker.Reload();   // divisions and warnings depend on the date
    }

    private void chkTime_CheckedChanged(object? sender, EventArgs e) => dtpTime.Enabled = chkTime.Checked;

    private void chkDue_CheckedChanged(object? sender, EventArgs e) => dtpDue.Enabled = chkDue.Checked;

    private void btnSave_Click(object? sender, EventArgs e)
    {
        lblError.ForeColor = UiKit.Danger;
        lblError.Text = "";
        TimeOnly? time = chkTime.Checked ? new TimeOnly(dtpTime.Value.Hour, dtpTime.Value.Minute) : null;
        DateOnly? due = chkDue.Checked ? UiKit.ToDateOnly(dtpDue) : null;
        OperationResult result;
        if (_isTest)
        {
            var m = new PromotionTestFormModel
            {
                PromotionTestId = _id, Name = txtName.Text, EventDate = UiKit.ToDateOnly(dtpDate), StartTime = time, Venue = txtVenue.Text,
                FeeAmount = numFee.Value, PaymentDueDate = due, Notes = txtNotes.Text
            };
            result = _id is null ? _services.PromotionTests.Create(m, picker.TestPicks()) : _services.PromotionTests.Update(m);
        }
        else
        {
            var m = new TournamentFormModel
            {
                TournamentId = _id, Name = txtName.Text, EventDate = UiKit.ToDateOnly(dtpDate), StartTime = time, Venue = txtVenue.Text, Organizer = txtOrganizer.Text,
                FeeAmount = numFee.Value, RegistrationDeadline = due, Notes = txtNotes.Text
            };
            result = _id is null ? _services.Tournaments.Create(m, picker.RosterPicks()) : _services.Tournaments.Update(m);
        }
        if (!result.Succeeded)
        {
            if (result is BulkResult { Problems.Count: > 0 } bulk) picker.ShowProblems(bulk.Problems);
            lblError.Text = string.Join(Environment.NewLine, result.Errors.Take(4)) + (result.Errors.Count > 4 ? $"{Environment.NewLine}...and {result.Errors.Count - 4} more" : "");
            return;
        }
        if (result is BulkResult done)
        {
            SavedId = done.Id;
            UiKit.ShowInfo(this, done.Message, Text);
        }
        DialogResult = DialogResult.OK;
        Close();
    }
}
