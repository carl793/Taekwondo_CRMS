using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA.APPLICATION.Services;
using NTA_CRMS.UI;
using NTA_CRMS.UI.Camera;
using NTA_CRMS.UI.Theme;

namespace NTA_CRMS.Dialogs;

/// <summary>
/// An athlete's complete record (read-only): overview, attendance history and development
/// history. Development history (promotion tests, tournaments) is a Standard-plan feature: in
/// Basic the tab says so instead of showing empty tables. "Edit details" (Manager+) opens the
/// existing athlete form, so editing rules stay in one place.
/// The Overview's left card shows the athlete's photo, or their check-in QR code: one button switches between
/// them. From there staff add or change the photo (camera or file) and save or replace the QR code.
/// </summary>
public partial class AthleteProfileForm : Form
{
    private readonly AppServices _services;
    private readonly Guid _athleteId;
    private bool _changed;
    private readonly Button _btnBelt = new() { Text = "Correct belt...", Size = new Size(120, 30), Anchor = AnchorStyles.Top | AnchorStyles.Right, Visible = false };
    private readonly Button _btnCancelMembership = new() { Text = "Cancel membership...", Size = new Size(150, 30), Anchor = AnchorStyles.Top | AnchorStyles.Right, Visible = false };
    private readonly Button _btnDates = new() { Text = "Correct dates...", Size = new Size(120, 30), Anchor = AnchorStyles.Top | AnchorStyles.Right, Visible = false };
    private AthleteProfile? _profile;
    /// <summary>The card shows the QR code (true) or the photo.</summary>
    private bool _showCode;
    private Image? _photo;
    private int _photoLoad;

    private AthleteProfileForm(AppServices services, Guid athleteId)
    {
        _services = services;
        _athleteId = athleteId;
        InitializeComponent();
        Skin.Attach(this);
        BackColor = UiKit.Canvas;
        lblName.ForeColor = UiKit.Ink;
        UiKit.Primary(btnEdit);
        UiKit.Secondary(btnClose);
        UiKit.StyleGrid(gridCheckIns);
        lblAttendance.ForeColor = UiKit.Ink;
        // Admin actions in the footer (from the Standard plan for belts).
        UiKit.Secondary(_btnBelt);
        UiKit.DangerButton(_btnCancelMembership);
        UiKit.Secondary(_btnDates);
        pnlFooter.Controls.AddRange([_btnBelt, _btnCancelMembership, _btnDates]);
        _btnBelt.Click += (_, _) => CorrectBelt();
        _btnCancelMembership.Click += (_, _) => CancelMembership();
        _btnDates.Click += (_, _) => CorrectDates();
        UiKit.Secondary(btnShowCode, btnPhotoAction, btnReplaceCode);
        lblIdentity.ForeColor = UiKit.Muted;
        Disposed += (_, _) => _photo?.Dispose();
    }

    // ---- Photo and check-in QR code -------------------------------------------------------------

    /// <summary>Shows the photo or the QR code in the card, with the buttons that fit what is shown.</summary>
    private void ShowIdentity()
    {
        if (_profile is not { } p) return;
        portrait.Initials = AthletePortrait.InitialsOf(p.FullName);
        if (_showCode)
        {
            var code = _services.Athletes.QrCode(p.AthleteId);
            using var image = code.Succeeded ? PhotoImage.Load(code.Value!.Png) : null;
            portrait.IsCode = image is not null;
            portrait.Picture = image;
            portrait.Note = null;
            lblIdentity.Text = code.Succeeded ? "Check-in QR code: scan it in Attendance → Check in" : code.ErrorText;
            btnShowCode.Text = "Show photo";
            btnPhotoAction.Text = "Save QR code image...";
            btnPhotoAction.Visible = code.Succeeded;
            btnReplaceCode.Visible = p.CanReplaceQr;
            return;
        }
        portrait.IsCode = false;
        portrait.Picture = _photo;
        portrait.Note = p.PhotoPending ? "Uploads with the next Sync" : null;
        lblIdentity.Text = p.PhotoPending ? "Photo taken offline: kept on this PC until the next Sync"
            : p.PhotoUrl is null ? "No photo yet"
            : _photo is null ? "Photo (shows once this PC reaches the cloud)" : "Photo";
        btnShowCode.Text = "Show QR code";
        btnPhotoAction.Text = p.HasPhoto ? "Change photo..." : "Add photo...";
        btnPhotoAction.Visible = p.CanSetPhoto;
        btnReplaceCode.Visible = false;
    }

    /// <summary>Loads the photo (this PC's copy, or a download the first time) without holding up the window.</summary>
    private async void LoadPhoto(AthleteProfile p)
    {
        var load = ++_photoLoad;
        var bytes = await _services.Photos.LoadAsync(p.AthleteId, p.PhotoUrl);
        if (IsDisposed || load != _photoLoad) return;
        _photo?.Dispose();
        _photo = PhotoImage.Load(bytes);
        ShowIdentity();
    }

    private void btnShowCode_Click(object? sender, EventArgs e)
    {
        _showCode = !_showCode;
        ShowIdentity();
    }

    private async void btnPhotoAction_Click(object? sender, EventArgs e)
    {
        if (_profile is not { } p) return;
        if (_showCode)
        {
            SaveCode(p);
            return;
        }
        var choice = PhotoCaptureForm.Ask(this, p.FullName, _photo, p.CanRemovePhoto);
        if (choice is null) return;
        UseWaitCursor = true;
        btnPhotoAction.Enabled = false;
        try
        {
            var outcome = choice.Remove
                ? await Task.Run(() => _services.Photos.RemoveAsync(p.AthleteId))
                : await Task.Run(() => _services.Photos.SaveAsync(p.AthleteId, choice.Jpeg!, consent: true));
            if (IsDisposed) return;
            if (!outcome.Succeeded) UiKit.ShowInfo(this, outcome.Message, "Photo");
            else if (outcome.Kind == PhotoOutcomeKind.Pending) UiKit.ShowInfo(this, outcome.Message, "Photo kept on this PC");
            _changed |= outcome.Succeeded;
        }
        finally
        {
            if (!IsDisposed)
            {
                UseWaitCursor = false;
                btnPhotoAction.Enabled = true;
            }
        }
        if (!IsDisposed) Reload();
    }

    /// <summary>Saves the QR code as a PNG (to print, or to send to the athlete's phone).</summary>
    private void SaveCode(AthleteProfile p)
    {
        var code = _services.Athletes.QrCode(p.AthleteId, pixelsPerModule: 16);
        if (!UiKit.Check(this, code, "QR code")) return;
        using var dialog = new SaveFileDialog
        {
            Title = "Save the check-in QR code", Filter = "PNG image (*.png)|*.png", DefaultExt = "png",
            FileName = $"{string.Concat(p.FullName.Split(Path.GetInvalidFileNameChars()))} check-in QR code.png"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            File.WriteAllBytes(dialog.FileName, code.Value!.Png);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            UiKit.ShowInfo(this, "The image could not be saved there: " + ex.Message, "QR code");
        }
    }

    private void btnReplaceCode_Click(object? sender, EventArgs e)
    {
        if (_profile is not { } p) return;
        var reason = ReasonPromptForm.Ask(this, "Replace QR code",
            $"{p.FullName} gets a new check-in QR code and the old one stops working (on the other PCs after they sync). " +
            "Use this when the code was lost or shared. Why? * (e.g. phone lost)", "Replace code");
        if (reason is null || !UiKit.Check(this, _services.Athletes.ReplaceQr(p.AthleteId, reason), "Replace QR code")) return;
        _changed = true;
        _showCode = true;
        Reload();
        UiKit.ShowInfo(this, "A new QR code was issued. Save its image, or show it on this screen, for the athlete to keep.", "Replace QR code");
    }

    /// <summary>
    /// Right-to-left from Close: only the buttons shown take a place. (Uses the flags, not Visible:
    /// a control reads Visible = false until its form is on screen.)
    /// </summary>
    private void PlaceButtons(AthleteProfile p)
    {
        var x = btnClose.Left;
        foreach (var b in new[] { (_btnBelt, p.CanCorrectBelt), (_btnDates, p.CanCorrectDates), (_btnCancelMembership, p.CanCancelMembership) }.Where(x => x.Item2).Select(x => x.Item1))
        {
            x -= 10 + b.Width;
            b.Location = new Point(x, btnClose.Top);
        }
    }

    private void CorrectDates()
    {
        if (_profile is not { } p) return;
        var answer = DateReasonForm.Ask(this, "Correct membership dates",
            $"Use this only when the current period was recorded with the wrong start date. The period keeps its length and moves with the new start; the expiry follows. Renewals are recorded in Payments.",
            "Correct start date *", p.MembershipStart ?? AppClock.Today);
        if (answer is null || !UiKit.Check(this, _services.Athletes.CorrectMembershipStart(_athleteId, answer.Date, answer.Reason), "Correct membership dates")) return;
        _changed = true;
        Reload();
    }

    private void CorrectBelt()
    {
        if (_profile is not { } p) return;
        var answer = ChoiceReasonForm.Ask(this, "Correct belt", $"{p.FullName} is recorded as {p.BeltRank}. Use this only when the recorded belt is wrong; promotions are recorded through a test. Sessions keep counting.",
            "Correct belt *", _services.Athletes.LoadLookups().BeltRankOptions(), p.BeltRankId);
        if (answer is null || !UiKit.Check(this, _services.Athletes.CorrectBelt(_athleteId, answer.Value as Guid?, answer.Reason), "Correct belt")) return;
        _changed = true;
        Reload();
    }

    private void CancelMembership()
    {
        if (!CancelMembershipForm.Open(this, _services, _athleteId)) return;
        _changed = true;
        Reload();
    }

    /// <returns>True if the athlete was edited (the caller refreshes its list).</returns>
    internal static bool Open(IWin32Window owner, AppServices services, Guid athleteId)
    {
        // Read in the background ("Opening..." if the database is slow); later refreshes (after an edit) use Reload.
        if (!Opening.Load(owner, () => services.AthleteRecords.Profile(athleteId), out var profile)) return false;
        if (!UiKit.Check(owner, profile, "Athlete profile")) return false;
        using var form = new AthleteProfileForm(services, athleteId);
        form.Display(profile.Value!);
        form.ShowDialog(owner);
        return form._changed;
    }

    private bool Reload()
    {
        var result = _services.AthleteRecords.Profile(_athleteId);
        if (!result.Succeeded)
        {
            UiKit.Check(this, result, "Athlete profile");
            return false;
        }
        Display(result.Value!);
        return true;
    }

    private void Display(AthleteProfile p)
    {
        _profile = p;
        _btnBelt.Visible = p.CanCorrectBelt;
        _btnCancelMembership.Visible = p.CanCancelMembership;
        _btnDates.Visible = p.CanCorrectDates;
        PlaceButtons(p);
        Text = $"Athlete profile — {p.FullName}";
        ShowIdentity();
        LoadPhoto(p);
        lblName.Text = p.FullName;
        lblSummary.Text = $"{p.BeltRank} · {p.Specialization} · {p.AgeCategory} · {p.MembershipStatus} membership";
        btnEdit.Visible = p.CanEdit;
        lblFooterNote.Text = p.CanEdit ? "Read-only view. Use Edit details to change the record." : "Read-only view.";

        // ---- Overview: two columns of sections
        pnlOverview.SuspendLayout();
        pnlOverview.Controls.Clear();
        int left = 0, right = 0;
        Section(pnlOverview, "Personal", 0, ref left,
            ("Gender", p.Gender), ("Birthdate", $"{p.Birthdate} ({p.Age} years old)"), ("Contact number", p.Contact),
            ("Email", p.Email), ("Address", p.Address), ("Emergency contact", p.EmergencyContact),
            ("Guardian", p.Guardian.Length > 0 ? p.Guardian : "Not required (adult)"), ("Email updates", p.EmailUpdates));
        Section(pnlOverview, "Membership", 392, ref right,
            ("Plan", p.Plan), ("Status", p.MembershipStatus), ("Paid period", p.MembershipPeriod), ("Enrolled", p.Enrolled));
        right += 10;
        var classification = new List<(string, string)>
        {
            ("Belt rank", p.BeltRank), ("Specialization", p.Specialization), ("Age category", p.AgeCategory), ("Weight", p.Weight), ("Weight category", p.WeightCategory)
        };
        if (p.PromotionProgress is { } progress) classification.Insert(1, ("Next belt", progress));
        Section(pnlOverview, "Classification", 392, ref right, classification.ToArray());
        if (p.BalanceDue is not null)
        {
            left += 10;
            Section(pnlOverview, "Payments", 0, ref left, ("Balance due", p.BalanceDue), ("Paid to date", p.PaidToDate ?? "—"), ("Last payment", p.LastPayment ?? "—"));
        }
        pnlOverview.ResumeLayout();

        // ---- Attendance (recorded history; check-ins are part of every plan)
        lblAttendance.Text = $"{p.SessionsAttended} session(s) attended in total  ·  {p.SessionsThisMonth} this month  ·  last check-in {p.LastCheckIn}\r\n" +
                             "Latest 10 check-ins (denied entries included). The full log is in Athletes → Attendance.";
        gridCheckIns.DataSource = p.RecentCheckIns;

        // ---- Development history: shown only when the plan tracks it
        pnlDevelopment.SuspendLayout();
        pnlDevelopment.Controls.Clear();
        var y = 0;
        HistoryBlock(ref y, "Belt promotion history",
            p.Promotions is null ? null : p.Promotions.Cast<object>().ToList(),
            $"Promotion test history is not available in the {p.PlanName} plan.",
            "Promotion tests, and the sessions counted toward an athlete's next belt, are tracked from the Standard plan.",
            "No belt promotions recorded yet.");
        y += 16;
        HistoryBlock(ref y, "Tournament history",
            p.Tournaments is null ? null : p.Tournaments.Cast<object>().ToList(),
            $"Tournament participation history is not available in the {p.PlanName} plan.",
            "Tournament events and rosters are tracked from the Standard plan.",
            "No tournaments joined yet.");
        pnlDevelopment.ResumeLayout();
    }

    private static void Section(Panel host, string title, int x, ref int y, params (string Label, string Value)[] rows)
    {
        host.Controls.Add(new Label
        {
            Text = title.ToUpperInvariant(), Location = new Point(x, y), AutoSize = true,
            ForeColor = UiKit.Brand, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold)
        });
        y += 24;
        foreach (var (label, value) in rows)
        {
            host.Controls.Add(new Label { Text = label, Location = new Point(x, y), Size = new Size(122, 20), ForeColor = UiKit.Muted });
            var text = new Label { Text = value, Location = new Point(x + 124, y), Size = new Size(244, 20), ForeColor = UiKit.Ink, AutoEllipsis = true };
            // The font the skin gives a plain label, set here so the value can be measured now. A long value
            // ("30/30 sessions toward Brown (ready to test)", payments with a refund) takes a second line instead
            // of being cut (2026-12-07).
            if (Skin.On) text.Font = SkinFonts.Ui(8.5f);
            var need = text.GetPreferredSize(new Size(text.Width, 0)).Height;
            if (need > text.Height) text.Height = Math.Min(need + 2, 40);
            host.Controls.Add(text);
            y += Math.Max(22, text.Height + 2);
        }
    }

    private void HistoryBlock(ref int y, string title, List<object>? rows, string unavailable, string upgrade, string empty)
    {
        pnlDevelopment.Controls.Add(new Label
        {
            Text = title.ToUpperInvariant(), Location = new Point(0, y), AutoSize = true,
            ForeColor = UiKit.Brand, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold)
        });
        y += 26;
        if (rows is null)
        {
            var box = new Panel { Location = new Point(0, y), Size = new Size(800, 64), BackColor = UiKit.Canvas, BorderStyle = BorderStyle.FixedSingle };
            box.Controls.Add(new Label { Text = unavailable, Location = new Point(12, 10), AutoSize = true, ForeColor = UiKit.Ink, Font = new Font("Segoe UI", 9F, FontStyle.Bold) });
            box.Controls.Add(new Label { Text = upgrade, Location = new Point(12, 34), AutoSize = true, ForeColor = UiKit.Ink });
            pnlDevelopment.Controls.Add(box);
            y += 72;
            return;
        }
        if (rows.Count == 0)
        {
            pnlDevelopment.Controls.Add(new Label { Text = empty, Location = new Point(0, y), AutoSize = true, ForeColor = UiKit.Muted });
            y += 28;
            return;
        }
        // Ten rows a page with no inner scrolling (QA round): the table fits the page; the « ‹ › » strip shows under it
        // only when there is more than one page.
        var grid = new DataGridView { Location = new Point(0, y), Size = new Size(800, 200) };
        UiKit.StyleGrid(grid);
        pnlDevelopment.Controls.Add(grid);   // the skin sets its row height here
        grid.Height = grid.ColumnHeadersHeight + Math.Min(rows.Count, GridPager.PageSize) * grid.RowTemplate.Height + 3;
        var paged = rows.Count > GridPager.PageSize;
        if (paged) grid.Height += GridPager.StripHeight(grid);   // the strip takes its height from the table
        if (rows[0] is ProfilePromotion) Show(rows.Cast<ProfilePromotion>().ToList());
        else Show(rows.Cast<ProfileTournament>().ToList());
        y = (paged ? GridPager.For(grid).Bottom : grid.Bottom) + 8;

        void Show<T>(List<T> list)
        {
            if (paged) GridPager.Bind(grid, list);
            else grid.DataSource = list;
        }
    }

    private void btnEdit_Click(object? sender, EventArgs e)
    {
        if (!AthleteEditForm.Open(this, _services, _athleteId)) return;
        _changed = true;
        Reload();
    }

    private void btnClose_Click(object? sender, EventArgs e) => Close();
}
