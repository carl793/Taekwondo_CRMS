using System.Media;
using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA_CRMS.UI;
using NTA_CRMS.UI.Camera;
using NTA_CRMS.UI.Theme;

namespace NTA_CRMS.Dialogs;

/// <summary>
/// Check-In (spec 3.4). Staff only pick the athlete; Allowed / Denied is the system's
/// evaluation (membership + overdue charges), re-checked by the service at save time.
/// When the system says DENIED, nobody can "check in" the athlete: the main button records the
/// denied entry, or staff (any role) record it AND request an override. The entry stays Denied
/// either way; only an Admin's approval in Business Management → Operations lets the athlete in.
/// The athlete recorded is always the one whose evaluation is on screen (never looked up by name).
///
/// Scan QR code opens the PC's camera beside the form. A scanned athlete code only SELECTS the athlete, exactly
/// as picking the name does: the same evaluation, once-a-day rule, denied entry and override request follow, and
/// staff still press the button. Picking a name by hand always works too. The athlete's photo shows with the
/// verdict, so the desk can see that the code is being used by its owner.
/// </summary>
public partial class CheckInForm : Form
{
    private readonly AppServices _services;
    private Guid? _previewFor;
    private CheckInOutcome? _lastOutcome;
    private int _photoLoad;

    /// <summary>The scanner was on when the window last closed, so it opens on again (until the app closes).</summary>
    private static bool _scanOnOpen;

    private CheckInForm(AppServices services, Guid? athleteId)
        : this(services, athleteId, services.Athletes.AthleteOptions()) { }

    /// <param name="athletes">The athlete choices (read in the background by <see cref="Open"/>).</param>
    private CheckInForm(AppServices services, Guid? athleteId, List<ListOption> athletes)
    {
        _services = services;
        InitializeComponent();
        Skin.Attach(this);
        PageHelp.Attach(btnHelp, "Allowed or Denied is decided by the system from the membership status and any overdue charges, " +
            "and the check-in time is stamped automatically. An athlete is let in once a day." + Environment.NewLine +
            "A denied entry is still recorded as Denied. Staff can ask an Admin for an override, with a note; the Admin approves or " +
            "rejects it in Business Management → Operations.");
        UiKit.Primary(btnCheckIn);
        UiKit.Secondary(btnClose, btnOverride, btnScan);
        lblScan.ForeColor = UiKit.Muted;
        camera.CodeRead += CodeRead;
        camera.StatusChanged += (state, text) =>
        {
            switch (state)
            {
                case CameraState.Starting: ShowScan("Starting the camera…", problem: false); break;
                case CameraState.Running: ShowScan(text.Length > 0 ? text + " Hold the athlete's QR code up to the camera." : "Hold the athlete's QR code up to the camera.", problem: false); break;
                case CameraState.Failed: ShowScan(text + " Pick the athlete by name instead.", problem: true); break;
            }
        };
        FormClosing += (_, _) =>
        {
            _scanOnOpen = camera.Visible;
            if (camera.IsRunning) LastCamera = camera.CameraIndex;
            camera.Stop();   // the camera light goes out with the window
        };
        if (_scanOnOpen && athleteId is null) Shown += (_, _) => SetScanning(true);
        UiKit.MakeSearchable(cboAthlete);
        UiKit.Prompt(cboAthlete, "Select athlete (type to search)");
        // Initial state FIRST: binding with a preselected athlete runs the preview, which must not
        // be undone afterwards (that left "Check in" disabled when opened from an athlete card).
        ResetButtons();
        SetCallout(null);
        UiKit.Bind(cboAthlete, athletes, athleteId);
        if (athleteId is not null && _previewFor != athleteId) cboAthlete_SelectedIndexChanged(this, EventArgs.Empty);
    }

    /// <summary>Neutral callout (statuses are not colour-coded); the verdict is in the text and the buttons.</summary>
    private void SetCallout(bool? allowed)
    {
        (pnlOutcome.BackColor, pnlAccent.BackColor, lblVerdict.ForeColor) = (UiKit.Canvas, UiKit.Line, UiKit.Ink);
    }

    private bool? _willBeAllowed;

    private void ResetButtons()
    {
        _willBeAllowed = null;
        btnCheckIn.Text = "Check in";
        UiKit.Primary(btnCheckIn);
        btnCheckIn.Enabled = false;
        btnOverride.Visible = false;
    }

    /// <summary>Allowed: "Check in". Denied: "Record denied entry" + request / let-in option.</summary>
    private void ShowButtons(bool allowed)
    {
        _willBeAllowed = allowed;
        btnCheckIn.Enabled = true;
        btnCheckIn.Text = allowed ? "Check in" : "Record denied entry";
        if (allowed) UiKit.Primary(btnCheckIn); else UiKit.DangerButton(btnCheckIn);
        btnOverride.Visible = !allowed;
        btnOverride.Text = "Request override...";
    }

    /// <summary>True if at least one check-in was recorded. Optionally opens with an athlete preselected (Cards view).</summary>
    internal static bool Open(IWin32Window owner, AppServices services, Guid? athleteId = null)
    {
        // The athlete list is read in the background ("Opening..." if the database is slow).
        if (!Opening.Load(owner, services.Athletes.AthleteOptions, out var athletes)) return false;
        using var form = new CheckInForm(services, athleteId, athletes);
        form.ShowDialog(owner);
        return form.Recorded;
    }

    public bool Recorded { get; private set; }

    private void cboAthlete_SelectedIndexChanged(object? sender, EventArgs e)
    {
        var athleteId = UiKit.SelectedGuid(cboAthlete);
        if (athleteId == _previewFor) return;
        _previewFor = athleteId;
        ResetButtons();

        if (athleteId is not { } id)
        {
            lblVerdict.Text = "Select an athlete to see the system evaluation.";
            lblDetails.Text = "";
            SetCallout(null);
            ShowPortrait(null, null, null);
            return;
        }

        var preview = _services.Attendance.Preview(id);
        if (!UiKit.Check(this, preview, "Check In")) return;
        var p = preview.Value!;
        ShowPortrait(p.AthleteId, p.AthleteName, p.PhotoUrl);

        if (p.CheckedInToday is { } already)
        {
            // Once a day: nothing to record (the buttons stay disabled).
            lblVerdict.Text = "Already checked in today — not recorded again";
            lblDetails.Text = already;
            SetCallout(null);
            return;
        }

        lblVerdict.Text = p.WillBeAllowed
            ? $"Entry will be ALLOWED — membership active (expires {p.MembershipExpiry})"
            : $"Entry will be DENIED — {p.DenialReason}";
        SetCallout(p.WillBeAllowed);
        lblDetails.Text =
            $"Membership: {p.MembershipStatus} (expiry {p.MembershipExpiry})\r\n" +
            (p.OverdueChargeCount == 0
                ? "Overdue unpaid charges: none\r\n"
                : $"Overdue unpaid charges: {p.OverdueChargeCount} totalling ₱{p.OverdueAmount:#,##0.00}\r\n") +
            (p.DeniedEarlierToday is { } earlier ? $"\r\nNote: {earlier}" : "") +
            (p.WillBeAllowed ? "" : "\r\nRecord the denied entry, or record it and request an override for an Admin to approve.");
        ShowButtons(p.WillBeAllowed);
    }

    private void btnCheckIn_Click(object sender, EventArgs e)
    {
        // The athlete whose evaluation is shown (not a name lookup: two athletes can share a name).
        if (_previewFor is not { } athleteId)
        {
            UiKit.ShowInfo(this, "Select an athlete from the list.");
            return;
        }

        Record(athleteId, null);
    }

    /// <summary>
    /// Records the check-in (the service decides Allowed / Denied again at save time). For a denied
    /// entry, <paramref name="overrideNote"/> also requests an override for an Admin to decide.
    /// </summary>
    private void Record(Guid athleteId, string? overrideNote)
    {
        var athlete = cboAthlete.Text;
        var result = _services.Attendance.CheckIn(athleteId);
        if (!UiKit.Check(this, result, "Check In")) return;
        Recorded = true;
        _lastOutcome = result.Value!;
        lblResult.ForeColor = UiKit.Ink;

        if (_lastOutcome.IsAllowed)
            lblResult.Text = $"✔ {athlete} checked in at {_lastOutcome.CheckInTime}.";
        else if (overrideNote is null)
            lblResult.Text = $"✖ {athlete} was DENIED at {_lastOutcome.CheckInTime}: {_lastOutcome.DenialReason}. The denied entry has been recorded.";
        else
        {
            var request = _services.Attendance.RequestOverride(_lastOutcome.AttendanceId, overrideNote);
            lblResult.Text = request.Succeeded
                ? $"✖ {athlete} was DENIED ({_lastOutcome.DenialReason}). Override requested: an Admin will review it in Business Management → Operations."
                : $"✖ {athlete} was DENIED and recorded, but the request failed: {request.ErrorText}";
        }

        // Ready for the next athlete.
        _previewFor = null;
        cboAthlete.SelectedIndex = -1;
        cboAthlete.Text = "";
        ResetButtons();
        lblVerdict.Text = camera.Visible ? "Scan the next athlete's code, or select them." : "Select the next athlete.";
        lblDetails.Text = "";
        SetCallout(null);
        ShowPortrait(null, null, null);
        cboAthlete.Focus();
    }

    // ---- Photo and QR scanning -----------------------------------------------------------------

    /// <summary>The athlete's photo beside the verdict (their initials when there is none, nothing when no one is selected).</summary>
    private async void ShowPortrait(Guid? athleteId, string? name, string? photoUrl)
    {
        var load = ++_photoLoad;
        portrait.Picture = null;
        portrait.Initials = name is null ? "" : AthletePortrait.InitialsOf(name);
        if (athleteId is not { } id) return;
        var bytes = await _services.Photos.LoadAsync(id, photoUrl);
        if (IsDisposed || load != _photoLoad) return;
        using var photo = PhotoImage.Load(bytes);
        portrait.Picture = photo;
    }

    private void btnScan_Click(object? sender, EventArgs e) => SetScanning(!camera.Visible);

    /// <summary>Opens (or folds away) the camera beside the form; the camera is on only while it shows.</summary>
    private void SetScanning(bool on)
    {
        var width = on ? camera.Right + cboAthlete.Left : pnlOutcome.Right + pnlOutcome.Left;
        camera.Visible = lblScan.Visible = on;
        ClientSize = new Size(width, ClientSize.Height);
        btnScan.Text = on ? "Stop scanning" : "Scan QR code";
        // Keep the wider window on the screen.
        var area = Screen.FromControl(this).WorkingArea;
        if (Right > area.Right) Left = Math.Max(area.Left, area.Right - Width);
        if (on) camera.Start(LastCamera);
        else
        {
            if (camera.IsRunning) LastCamera = camera.CameraIndex;
            camera.Stop();
        }
    }

    /// <summary>The camera used last time (a desk PC with two cameras keeps the one staff use).</summary>
    private static int LastCamera { get; set; }

    private void ShowScan(string text, bool problem)
    {
        lblScan.Text = text;
        lblScan.ForeColor = problem ? UiKit.Danger : UiKit.Muted;
    }

    /// <summary>A code was read: select its athlete (the evaluation follows as for a picked name).</summary>
    private void CodeRead(string text)
    {
        var found = _services.Athletes.FindByQr(text);
        if (!found.Succeeded)
        {
            SystemSounds.Exclamation.Play();
            ShowScan(found.ErrorText, problem: true);
            return;
        }
        SystemSounds.Asterisk.Play();
        var id = found.Value;
        _previewFor = null;   // the same athlete scanned again is evaluated again
        UiKit.Select(cboAthlete, id);
        // Registered after this window opened: refresh the list, then pick them.
        if (!Equals(UiKit.SelectedGuid(cboAthlete), id)) UiKit.Bind(cboAthlete, _services.Athletes.AthleteOptions(), id);
        if (_previewFor != id) cboAthlete_SelectedIndexChanged(this, EventArgs.Empty);
        ShowScan($"Read: {cboAthlete.Text}. Check the photo, then {(btnCheckIn.Enabled ? btnCheckIn.Text.ToLowerInvariant() : "pick the next athlete")}.", problem: false);
        if (btnCheckIn.Enabled) btnCheckIn.Focus();
    }

    private void btnOverride_Click(object sender, EventArgs e)
    {
        if (_willBeAllowed is not false || _previewFor is not { } athleteId) return;
        var reason = ReasonPromptForm.Ask(this, "Request override",
            $"{cboAthlete.Text} is denied by the system. Why should an Admin let them in? * (e.g. will pay the renewal today)\n" +
            "The entry is recorded as Denied and sent to the Admin's queue (Business Management → Operations) to approve or reject.",
            "Record + request override");
        if (reason is null) return;
        Record(athleteId, reason);
    }
}
