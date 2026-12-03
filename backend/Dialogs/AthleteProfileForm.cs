using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA_CRMS.UI;
using NTA_CRMS.UI.Theme;

namespace NTA_CRMS.Dialogs;

/// <summary>
/// An athlete's complete record (read-only): overview, attendance history and development
/// history. Development history (promotion tests, tournaments) is a Standard-plan feature: in
/// Basic the tab says so instead of showing empty tables. "Edit details" (Manager+) opens the
/// existing athlete form, so editing rules stay in one place.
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
        using var form = new AthleteProfileForm(services, athleteId);
        if (!form.Reload()) return false;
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
        Section(pnlOverview, "Membership", 410, ref right,
            ("Plan", p.Plan), ("Status", p.MembershipStatus), ("Paid period", p.MembershipPeriod), ("Enrolled", p.Enrolled));
        right += 10;
        var classification = new List<(string, string)>
        {
            ("Belt rank", p.BeltRank), ("Specialization", p.Specialization), ("Age category", p.AgeCategory), ("Weight", p.Weight), ("Weight category", p.WeightCategory)
        };
        if (p.PromotionProgress is { } progress) classification.Insert(1, ("Next belt", progress));
        Section(pnlOverview, "Classification", 410, ref right, classification.ToArray());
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
            host.Controls.Add(new Label { Text = label, Location = new Point(x, y), Size = new Size(130, 20), ForeColor = UiKit.Muted });
            host.Controls.Add(new Label { Text = value, Location = new Point(x + 134, y), Size = new Size(250, 20), ForeColor = UiKit.Ink, AutoEllipsis = true });
            y += 22;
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
        var grid = new DataGridView { Location = new Point(0, y), Size = new Size(800, Math.Min(32 + rows.Count * 30, 200)) };
        UiKit.StyleGrid(grid);
        grid.DataSource = rows.Count > 0 && rows[0] is ProfilePromotion
            ? rows.Cast<ProfilePromotion>().ToList()
            : (object)rows.Cast<ProfileTournament>().ToList();
        pnlDevelopment.Controls.Add(grid);
        y += grid.Height + 8;
    }

    private void btnEdit_Click(object? sender, EventArgs e)
    {
        if (!AthleteEditForm.Open(this, _services, _athleteId)) return;
        _changed = true;
        Reload();
    }

    private void btnClose_Click(object? sender, EventArgs e) => Close();
}
