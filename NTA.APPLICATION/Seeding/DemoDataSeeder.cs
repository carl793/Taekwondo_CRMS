using NTA.APPLICATION.Common;
using NTA.APPLICATION.Lookups;
using NTA.APPLICATION.Models;
using NTA.APPLICATION.Services;
using NTA.DOMAIN.Common;
using NTA.DOMAIN.Entities.Branch;
using NTA.DOMAIN.Entities.Club;
using NTA.DOMAIN.Licensing;
using NTA.INFRASTRUCTURE.data;

namespace NTA.APPLICATION.Seeding;

/// <summary>
/// Demo data for presentations. Basic: the last 90 days of a small, realistic club (about 30 athletes).
/// Standard and up (Lab 2 revision, 2026-12-03): about a year, with members who stay or leave period by period,
/// typed retention actions that win some back, and two campaigns, so Retention Insights has real evidence.
/// Either way:
/// 200 transactions or more in total, recorded through the same services staff use, with the shared
/// clock pinned to each transaction's moment (so every rule, derived value and audit row is real).
/// Athletes train differently: dedicated ones reach the sessions for a belt test, others train now
/// and then, fade away, or disappear and come back. A club whose plan includes them also gets
/// promotion tests (completed, open, cancelled), tournaments (submitted, open), refunds, at-risk
/// flags with actions, inventory, and handled emails. A Basic club gets none of those.
/// Every address ends in @example.com, so no demo email can reach a real person.
/// Deterministic per club (seeded by the club code), runs only at the Main branch, only on an
/// empty database, and only when the demo staff accounts exist.
/// </summary>
public sealed class DemoDataSeeder
{
    public const int DefaultTransactions = 200;
    /// <summary>Basic: the last 90 days. Standard and up: about a year (the evidence in Retention Insights needs one).</summary>
    private int _days = 90;
    /// <summary>
    /// Standard and up (Lab 2 revision, 2026-12-03): members live through membership periods. Before each period a member
    /// decides to stay or leave; a leaver's attendance drifts down in the last weeks and they don't renew; stayers renew
    /// (mostly on time, some late) and now and then take a break. Typed retention actions and campaigns win some back.
    /// So the club's history has real leavers and stayers for the evidence to compare.
    /// </summary>
    private bool _lifecycle;

    private sealed class Life
    {
        public Habit Habit;
        public DateOnly Expiry;
        public bool Leaving;
        public DateOnly? DriftFrom;
        public DateOnly? BreakFrom, BreakTo;
    }

    private readonly Dictionary<Guid, Life> _lives = new();

    // Given names that are unmistakably male or female, so a demo athlete's gender always matches the name.
    private static readonly string[] FirstMale = ["Juan", "Miguel", "Paolo", "Rafael", "Gabriel", "Carlo", "Joshua", "Daniel", "Mark", "Kenneth", "Adrian", "Joaquin", "Enzo", "Lorenzo", "Jericho", "Antonio", "Ramon", "Emilio", "Vicente", "Nathaniel", "Dominic", "Francis", "Eduardo", "Marco", "Luis"];
    private static readonly string[] FirstFemale = ["Maria", "Angela", "Sofia", "Isabel", "Camille", "Beatriz", "Kristine", "Andrea", "Patricia", "Nicole", "Trisha", "Samantha", "Bianca", "Leah", "Mikaela", "Carmela", "Rosario", "Katrina", "Danica", "Hannah", "Julia", "Gabriela", "Angelica", "Theresa", "Monica"];
    private static readonly string[] LastNames = ["Santos", "Reyes", "Cruz", "Bautista", "Ocampo", "Garcia", "Mendoza", "Torres", "Villanueva", "Ramos", "Aquino", "Navarro", "Dela Cruz", "Castillo", "Fernandez", "Gonzales", "Lim", "Tan", "Flores", "Manalo", "Salazar", "Domingo", "Pascual", "Soriano"];
    private static readonly string[] Complaints = ["Class started 20 minutes late.", "The changing room was not cleaned.", "Coach was not attentive during sparring drills.", "Front desk took long to process my payment.", "Air-conditioning was off during the evening class."];
    private static readonly string[] Suggestions = ["Please add a Saturday morning poomsae class.", "Could we get a reminder text before belt tests?", "Add more kids' sparring gear sizes.", "Post the monthly schedule at the entrance."];
    private static readonly string[] Compliments = ["Coach was very patient with my son.", "Great improvement in my daughter's confidence.", "Front desk staff were very helpful.", "Loved the tournament preparation sessions."];

    /// <summary>How an athlete trains: the chance of coming on a class day (Mon–Sat).</summary>
    private enum Habit { Dedicated, Regular, Casual, Fading, Returning }

    /// <summary>Handed out in this order, so every club has some of each.</summary>
    private static readonly Habit[] HabitCycle =
        [Habit.Dedicated, Habit.Dedicated, Habit.Regular, Habit.Dedicated, Habit.Casual, Habit.Regular, Habit.Dedicated, Habit.Returning, Habit.Fading, Habit.Regular, Habit.Casual, Habit.Dedicated, Habit.Fading, Habit.Regular, Habit.Returning, Habit.Casual];

    private readonly CrmsDatabases _databases;
    private readonly Random _rng;
    private readonly DateTime _realNowUtc = DateTime.UtcNow;
    private readonly PriorityQueue<Action, (DateTime When, int Seq)> _queue = new();
    private int _seq;
    private int _transactions;
    private readonly Dictionary<string, int> _tally = new();

    private UserSession _admin = null!, _manager = null!;
    private List<UserSession> _desk = null!;
    private TenantLookups _lookups = null!;
    private readonly List<(Guid Id, DateTime RegisteredUtc, Habit Habit)> _athletes = new();

    private DemoDataSeeder(CrmsDatabases databases, string companyCode)
    {
        _databases = databases;
        _rng = new Random(companyCode.Aggregate(17, (h, c) => unchecked(h * 31 + c)));
    }

    public sealed record DemoReport(int Transactions, string Summary);

    /// <summary>True when the branch database has no day-to-day records yet.</summary>
    public static bool IsEmpty(CrmsDatabases databases)
    {
        using var db = databases.Branch();
        return !db.Leads.Any() && !db.Athletes.Any();
    }

    public static OperationResult<DemoReport> Seed(CrmsDatabases databases, BranchLicense licence, int target = DefaultTransactions)
    {
        // Lab 3: an additional branch gets demo data too (the 90-day model), recorded with the club's staff it downloaded.
        if (databases.Identity is null)
            return OperationResult<DemoReport>.Fail("Demo data needs an activated workstation.");
        if (!IsEmpty(databases))
            return OperationResult<DemoReport>.Fail("This branch already has records; demo data is only added to an empty database.");
        return new DemoDataSeeder(databases, licence.IsMainBranch ? licence.CompanyCode : licence.CompanyCode + "/" + licence.BranchName).Run(licence, target);
    }

    private OperationResult<DemoReport> Run(BranchLicense licence, int target)
    {
        using (var db = _databases.Branch())
        {
            var users = db.Users.Where(u => u.IsActive).ToList();
            UserSession S(User u) => new(u.UserId, u.FullName, u.Role, licence.BranchId, licence.BranchName,
                licence.IsMainBranch, licence.CompanyName, licence.ToSnapshot());
            var admin = users.FirstOrDefault(u => u.Role == UserRoles.Admin);
            var manager = users.FirstOrDefault(u => u.Role == UserRoles.Manager);
            var desk = users.Where(u => u.Role == UserRoles.DeskStaff).ToList();
            if (admin is null || manager is null || desk.Count == 0)
                return OperationResult<DemoReport>.Fail("Demo data needs the demo staff accounts (Seed:DevUserPassword) — an Admin, a Manager and Desk Staff.");
            _admin = S(admin);
            _manager = S(manager);
            _desk = desk.Select(S).ToList();
        }
        // The demo uses Basic data-collection features, and they must be writable right now.
        string[] needed = [Features.Leads, Features.TrialBookings, Features.Registration, Features.Attendance, Features.Payments, Features.Feedback];
        if (needed.FirstOrDefault(f => !_admin.CanWrite(f)) is { } blocked)
            return OperationResult<DemoReport>.Fail(
                $"{Features.Find(blocked)?.Name} can't record new data under the current licence ({Labels.LicenceStatus(_admin.LicenceStatus)}).");
        _lookups = new LeadService(_databases, _admin).LoadLookups();

        _lifecycle = _manager.CanWrite(Features.RetentionActions) && licence.IsMainBranch;   // a year of club life at Main only
        if (_lifecycle) _days = 380;
        var start = _realNowUtc.Date.AddDays(-_days);
        if (_lifecycle) ScheduleYear(start);
        else ScheduleQuarter(start);

        if (_manager.CanWrite(Features.Inventory)) Inventory(_lifecycle ? _realNowUtc.Date.AddDays(-90) : start);
        if (_manager.CanWrite(Features.PromotionTests)) PromotionTests();
        if (_manager.CanWrite(Features.TournamentRosters)) Tournaments();
        Schedule(Ago(12, 11), CancelOneMembership);

        while (_queue.TryDequeue(out var action, out var key))
        {
            if (key.When > _realNowUtc) continue;   // never record the future
            using (DOMAIN.Common.Clock.Freeze(key.When)) action();
        }

        // Top up with check-ins over the last days if the club is still short of the target.
        var guard = 0;
        while (_transactions < target && guard++ < 500)
            using (DOMAIN.Common.Clock.Freeze(LocalTime(_realNowUtc.Date.AddDays(-_rng.Next(1, 6)), 16, 20)))
                if (RegisteredBefore(Now().AddHours(-12)) is { } athlete) CheckIn(athlete);

        var summary = string.Join(", ", _tally.Select(kv => $"{kv.Value} {kv.Key}"));
        return _transactions >= target
            ? OperationResult<DemoReport>.Ok(new DemoReport(_transactions, summary))
            : OperationResult<DemoReport>.Fail($"Only {_transactions} of {target} demo transactions could be recorded ({summary}).");
    }

    /// <summary>Basic: the original 90-day demo (unchanged).</summary>
    private void ScheduleQuarter(DateTime start)
    {
        // 40 leads, 24 of them with a trial booking (spread over the period).
        var withTrial = Enumerable.Range(0, 40).OrderBy(_ => _rng.Next()).Take(24).ToHashSet();
        for (var i = 0; i < 40; i++)
        {
            var bookTrial = withTrial.Contains(i);
            Schedule(LocalTime(start.AddDays(1 + i * (_days - 6) / 40.0), 9, 19), () => NewLead(bookTrial));
        }
        // 16 walk-in registrations: 9 in the first two weeks (so some reach a belt test), the rest over time.
        for (var i = 0; i < 16; i++)
            Schedule(LocalTime(start.AddDays(i < 9 ? i * 1.6 : 16 + (i - 9) * (_days - 22) / 7.0), 9, 18), () => Register(null));
        // 6 walk-in sessions and 14 feedback entries, later in the period (athletes exist by then).
        for (var i = 0; i < 6; i++)
            Schedule(LocalTime(start.AddDays(30 + _rng.Next(_days - 32)), 9, 18), WalkIn);
        for (var i = 0; i < 14; i++)
            Schedule(LocalTime(start.AddDays(20 + i * (_days - 22) / 14.0), 10, 20), Feedback);
        // Staff sign in every few days: due emails are drafted, at-risk athletes flagged, and both are handled.
        for (var day = 12; day < _days; day += 3)
            Schedule(LocalTime(start.AddDays(day), 8, 9), StaffSignsIn);
    }

    /// <summary>Standard and up: about a year of club life (see <see cref="_lifecycle"/>).</summary>
    private void ScheduleYear(DateTime start)
    {
        // 130 leads, 70 of them with a trial booking.
        var withTrial = Enumerable.Range(0, 130).OrderBy(_ => _rng.Next()).Take(70).ToHashSet();
        for (var i = 0; i < 130; i++)
        {
            var bookTrial = withTrial.Contains(i);
            Schedule(LocalTime(start.AddDays(1 + i * (_days - 6) / 130.0), 9, 19), () => NewLead(bookTrial));
        }
        // 26 walk-in registrations: 12 in the first three weeks, the rest over the year.
        for (var i = 0; i < 26; i++)
            Schedule(LocalTime(start.AddDays(i < 12 ? i * 1.7 : 22 + (i - 12) * (_days - 30) / 14.0), 9, 18), () => Register(null));
        for (var i = 0; i < 14; i++)
            Schedule(LocalTime(start.AddDays(30 + _rng.Next(_days - 32)), 9, 18), WalkIn);
        for (var i = 0; i < 30; i++)
            Schedule(LocalTime(start.AddDays(20 + i * (_days - 22) / 30.0), 10, 20), Feedback);
        for (var day = 12; day < _days; day += 3)
            Schedule(LocalTime(start.AddDays(day), 8, 9), StaffSignsIn);
        // Two campaigns started from opportunities: one long finished (its results kept), one still measuring.
        Schedule(Ago(75, 10), () => SeedCampaign(finished: true));
        Schedule(Ago(9, 10), () => SeedCampaign(finished: false));
    }

    // ------------------------------------------------------------------ leads and athletes

    private void NewLead(bool bookTrial)
    {
        var staff = Pick(_desk);
        var service = new LeadService(_databases, staff);
        var (first, last, _) = Person();
        var reasons = _lookups.InquiryReasonOptions();
        var reason = reasons[_rng.Next(reasons.Count - 1)];   // skip "Other" (needs notes)
        var model = new LeadFormModel
        {
            FirstName = first,
            LastName = last,
            ContactNumber = Phone(),
            Email = _rng.NextDouble() < 0.7 ? Address(first, last) : null,
            Source = Pick(LeadSources.All),
            InquiryReasonId = (Guid)reason.Value!,
            InterestNotes = _rng.NextDouble() < 0.4 ? "Interested in the kids' sparring program." : null,
            AssignedTo = Pick(_desk).UserId,
            Status = bookTrial ? LeadStatuses.Contacted : Pick([LeadStatuses.New, LeadStatuses.New, LeadStatuses.FollowUp, LeadStatuses.Lost]),
            ScheduleTrial = bookTrial,
            TrialScheduledAt = bookTrial ? AppClock.ToLocal(Now()).Date.AddDays(_rng.Next(2, 6)).AddHours(17) : null
        };
        var saved = service.Save(model);
        if (!saved.Succeeded) return;
        Count("leads");
        if (!bookTrial) return;
        Count("trial bookings");

        var trialAtLocal = model.TrialScheduledAt!.Value;
        var outcome = _rng.NextDouble();
        if (outcome < 0.08)
            Schedule(AppClock.ToUtc(trialAtLocal.AddDays(-1).Date.AddHours(11)), () => TrialOutcome(saved.Value, "cancel", model.Source));
        else
            Schedule(AppClock.ToUtc(trialAtLocal.AddHours(2)), () => TrialOutcome(saved.Value, outcome < 0.78 ? "attended" : "noshow", model.Source));
    }

    /// <summary>In the year-long demo, leads from Telegram rarely join (a weak source for Retention Insights to find).</summary>
    private const string WeakSource = LeadSources.Telegram;

    private void TrialOutcome(Guid leadId, string outcome, string source)
    {
        var lead = new LeadService(_databases, _manager).Get(leadId);
        if (lead.Value?.ActiveTrial is not { } trial) return;
        var trials = new TrialService(_databases, Pick(_desk));
        var result = outcome switch
        {
            "attended" => trials.MarkAttended(trial.TrialId),
            "noshow" => trials.MarkNoShow(trial.TrialId),
            _ => trials.Cancel(trial.TrialId)
        };
        if (result.Succeeded && outcome == "attended" && _rng.NextDouble() < (_lifecycle && source == WeakSource ? 0.12 : 0.65))
            Schedule(Now().AddDays(_rng.Next(1, 3)).AddHours(-2), () => Register(leadId));
    }

    private void Register(Guid? fromLeadId)
    {
        var staff = Pick(_desk);
        var today = AppClock.Today;
        AthleteFormModel model;
        if (fromLeadId is { } leadId)
        {
            var draft = new LeadService(_databases, staff).GetConversionDraft(leadId, _lookups);
            if (!draft.Succeeded) return;
            model = draft.Value!;
        }
        else
        {
            var (first, last, _) = Person();
            model = new AthleteService(_databases, staff).NewAthlete(_lookups);
            model.FirstName = first;
            model.LastName = last;
            model.ContactNumber = Phone();
        }

        // Gender follows the first name, always.
        var male = FirstMale.Contains(model.FirstName);
        var age = _rng.NextDouble() < 0.55 ? _rng.Next(6, 18) : _rng.Next(18, 42);
        model.Gender = male ? Genders.Male : Genders.Female;
        if (string.IsNullOrEmpty(model.Email) && _rng.NextDouble() < 0.7) model.Email = Address(model.FirstName, model.LastName);
        model.EmailOptIn = !string.IsNullOrEmpty(model.Email);   // demo: everyone with an address agrees to email updates
        model.Birthdate = today.AddYears(-age).AddDays(-_rng.Next(0, 360));
        model.WeightKg = age < 12 ? _rng.Next(20, 42) : age < 18 ? _rng.Next(38, 66) : male ? _rng.Next(54, 88) : _rng.Next(46, 72);
        model.Specialization = Pick(Specializations.All);
        model.EmergencyContact = $"{Pick(FirstFemale)} {model.LastName} {Phone()}";
        if (age < 18)
        {
            model.GuardianName ??= $"{Pick(_rng.NextDouble() < 0.5 ? FirstFemale : FirstMale)} {model.LastName}";
            model.GuardianContactNumber = Phone();
        }
        var habit = HabitCycle[_athletes.Count % HabitCycle.Length];
        // A few already train elsewhere and arrive with a belt.
        if (_rng.NextDouble() < 0.35)
            model.BeltRankId = (Guid)_lookups.BeltRankOptions()[_rng.Next(1, Math.Min(5, _lookups.BeltRankOptions().Count))].Value!;
        var plans = _lookups.MembershipPlanOptions();
        var r = _rng.NextDouble();
        var longer = habit == Habit.Dedicated ? 0.35 : 0.6;   // dedicated members buy longer plans
        model.MembershipPlanId = (Guid)plans[r < longer ? 0 : r < 0.85 ? Math.Min(1, plans.Count - 1) : _rng.Next(plans.Count)].Value!;
        var promos = _lookups.PromoOptions(today);
        model.PromoId = promos.Count > 0 && _rng.NextDouble() < 0.3 ? (Guid)Pick(promos).Value! : null;
        model.EnrollmentDate = today;
        model.MembershipStartDate = today;
        model.PaymentDate = today;
        model.PaymentMethod = _rng.NextDouble() < 0.85 ? PaymentMethods.Cash : PaymentMethods.Other;
        var due = AthleteService.Derive(model, _lookups).AmountDue ?? 0;
        model.AmountTendered = Tender(due);

        var result = fromLeadId is null
            ? new AthleteService(_databases, staff).Register(model)
            : new LeadService(_databases, staff).ConvertToAthlete(model);
        if (!result.Succeeded) return;
        Count(fromLeadId is null ? "walk-in registrations" : "lead conversions");
        _athletes.Add((result.Value, Now(), habit));
        if (_lifecycle)
        {
            StartLife(result.Value, habit);
            return;
        }
        ScheduleRenewal(result.Value, habit);
        ScheduleTraining(result.Value, habit);
    }

    /// <summary>The athlete's check-ins from the next day until now, by habit.</summary>
    private void ScheduleTraining(Guid athleteId, Habit habit)
    {
        var first = AppClock.ToLocal(Now()).Date.AddDays(1);
        var last = AppClock.ToLocal(_realNowUtc).Date;
        var chance = habit switch { Habit.Dedicated => 0.72, Habit.Regular => 0.44, Habit.Casual => 0.2, Habit.Fading => 0.5, _ => 0.46 };
        // Fading athletes stop some time ago; returning ones disappear for about two weeks and come back.
        var stops = habit == Habit.Fading ? last.AddDays(-_rng.Next(9, 26)) : DateTime.MaxValue;
        var awayFrom = habit == Habit.Returning ? last.AddDays(-_rng.Next(24, 34)) : DateTime.MaxValue;
        var awayTo = habit == Habit.Returning ? awayFrom.AddDays(_rng.Next(11, 16)) : DateTime.MaxValue;
        for (var day = first; day <= last; day = day.AddDays(1))
        {
            if (day.DayOfWeek == DayOfWeek.Sunday || day >= stops || (day >= awayFrom && day < awayTo)) continue;
            if (_rng.NextDouble() < chance) Schedule(LocalTime(day, 16, 20), () => CheckIn(athleteId));
        }
    }

    private void ScheduleRenewal(Guid athleteId, Habit habit)
    {
        var context = new PaymentService(_databases, _admin).GetContext(athleteId);
        if (context.Value?.MembershipExpiry is not { } expiry) return;
        var renewOn = AppClock.StartOfDayUtc(expiry.AddDays(-_rng.Next(0, 4))).AddHours(_rng.Next(9, 13));   // 9am-noon local
        // Most members renew; some lapse (their later check-ins are denied — realistic for the demo).
        var loyalty = habit switch { Habit.Dedicated => 1.0, Habit.Regular => 0.9, Habit.Returning => 0.9, Habit.Casual => 0.65, _ => 0.35 };
        if (renewOn <= _realNowUtc && _rng.NextDouble() < loyalty)
            Schedule(renewOn < Now() ? Now().AddHours(1) : renewOn, () => Renew(athleteId, habit));
    }

    private void Renew(Guid athleteId, Habit habit)
    {
        var payments = new PaymentService(_databases, Pick(_desk));
        var context = payments.GetContext(athleteId).Value;
        var price = context?.ChargeTypes.FirstOrDefault(t => t.ChargeType == ChargeTypes.Membership)?.Price;
        if (price is null) return;
        var result = payments.RecordPayment(new PaymentFormModel
        {
            AthleteId = athleteId,
            NewChargeType = ChargeTypes.Membership,
            NewChargeAmount = price,
            PaymentMethod = PaymentMethods.Cash,
            AmountTendered = Tender(price.Value),
            PaymentDate = AppClock.Today
        });
        if (!result.Succeeded) return;
        Count("membership renewals");
        if (_lifecycle) NewPeriod(athleteId);
        else ScheduleRenewal(athleteId, habit);
    }

    private void WalkIn()
    {
        if (RegisteredBefore(Now()) is not { } athlete) return;
        var payments = new PaymentService(_databases, Pick(_desk));
        if (payments.GetContext(athlete).Value?.FeeAmounts.TryGetValue(ChargeTypes.WalkIn, out var amount) != true) return;
        var result = payments.RecordPayment(new PaymentFormModel
        {
            AthleteId = athlete,
            NewChargeType = ChargeTypes.WalkIn,
            NewChargeAmount = amount,
            PaymentMethod = PaymentMethods.Cash,
            AmountTendered = Tender(amount),
            PaymentDate = AppClock.Today
        });
        if (result.Succeeded) Count("walk-in sessions");
    }

    private void Feedback()
    {
        var service = new FeedbackService(_databases, Pick(_desk));
        var subjects = service.SubjectStaffOptions();
        if (subjects.Count == 0) return;
        var r = _rng.NextDouble();
        var (type, text) = r < 0.5 ? (FeedbackTypes.Complaint, Pick(Complaints))
            : r < 0.8 ? (FeedbackTypes.Suggestion, Pick(Suggestions))
            : (FeedbackTypes.Compliment, Pick(Compliments));
        var result = service.Log(new FeedbackFormModel
        {
            Type = type,
            SubjectStaffId = (Guid)Pick(subjects).Value!,
            AthleteId = _rng.NextDouble() < 0.7 ? RegisteredBefore(Now()) : null,
            Description = text
        });
        if (!result.Succeeded) return;
        Count("feedback entries");
        if (_rng.NextDouble() < 0.55)
            Schedule(Now().AddDays(_rng.Next(1, 5)), () =>
            {
                var admin = new FeedbackService(_databases, _admin);
                if (type == FeedbackTypes.Complaint) admin.MarkUnderReview(result.Value, "Talking to the staff member and the family this week.");
                if (_rng.NextDouble() < 0.7)
                    admin.Resolve(result.Value, type == FeedbackTypes.Suggestion && _rng.NextDouble() < 0.3 ? FeedbackStatuses.Dismissed : FeedbackStatuses.Resolved,
                        type == FeedbackTypes.Complaint ? "Talked with the staff involved; schedule adjusted." : "Acknowledged and shared with the team.");
            });
    }

    private void CheckIn(Guid athleteId)
    {
        var service = new AttendanceService(_databases, Pick(_desk));
        var preview = service.Preview(athleteId).Value;
        if (preview is null || preview.CheckedInToday is not null) return;
        // A lapsed athlete turns up and is denied once in a while, not every day.
        if (!preview.WillBeAllowed && _rng.NextDouble() < 0.8) return;
        var result = service.CheckIn(athleteId);
        if (!result.Succeeded) return;
        Count("check-ins");
        if (result.Value!.IsAllowed || _rng.NextDouble() > 0.35) return;
        if (!service.RequestOverride(result.Value.AttendanceId, "Will renew after class").Succeeded) return;
        var approve = _rng.NextDouble() < 0.6;
        new AttendanceService(_databases, _admin).ReviewOverride(result.Value.AttendanceId, approve, approve ? "Allowed today only" : "Must renew first");
        Count("override requests");
    }

    /// <summary>One member moves away: the membership is cancelled with a refund for the unused days.</summary>
    private void CancelOneMembership()
    {
        var refunds = new RefundService(_databases, _admin);
        foreach (var (id, _, _) in _athletes.Where(a => a.Habit is Habit.Casual or Habit.Fading).Reverse())
        {
            var preview = refunds.PreviewMembership(id);
            if (!preview.Succeeded || preview.Value!.MaximumRefund < 100) continue;
            var model = new CancelMembershipModel { AthleteId = id, Reason = "Family is moving to another city", RefundMethod = PaymentMethods.Cash };
            foreach (var p in preview.Value.Periods.Where(p => p.MaximumRefund > 0)) model.Refunds[p.ChargeId] = Math.Floor(p.MaximumRefund);
            if (!refunds.CancelMembership(model).Succeeded) continue;
            Count("membership cancellations");
            return;
        }
    }

    // ------------------------------------------------------------------ signing in: emails and at-risk

    private void StaffSignsIn()
    {
        new EmailAutomationService(_databases, _manager).GenerateDue();
        var queue = new EmailQueueService(_databases, Pick(_desk));
        var recent = _realNowUtc.AddDays(-5);
        foreach (var draft in queue.List(new EmailFilter { Status = EmailStatuses.DraftPendingReview }))
        {
            // The last few days stay waiting for review; older drafts were handled by staff.
            if (Now() > recent) break;
            var r = _rng.NextDouble();
            var email = queue.Get(draft.EmailId).Value!;
            if (r < 0.1 || email.Problem is not null) { queue.Discard(draft.EmailId); continue; }
            if (!queue.Approve(draft.EmailId, email.Subject, email.Body).Succeeded) continue;
            queue.MarkSent(draft.EmailId);
            Count("emails handled");
        }

        var retention = new RetentionService(_databases, _manager);
        if (!retention.CanWrite) return;
        Count("athletes flagged", retention.Refresh().Opened);
        new CampaignService(_databases, _manager).Refresh();   // a campaign whose measuring window is over ends
        foreach (var flag in retention.List(new RetentionFilter { Status = RetentionFlagStatuses.Open }))
        {
            if (Now() > recent || _rng.NextDouble() < 0.45) continue;
            if (_rng.NextDouble() < 0.12) { if (retention.Dismiss(flag.FlagId, "Moved away, confirmed by the family").Succeeded) Count("retention actions"); continue; }
            // A typed action; some kinds win more athletes back than others (what Retention Insights → What works shows).
            var (type, notes, wins) = PickAction();
            if (!retention.LogAction(flag.FlagId, type, notes).Succeeded) continue;
            Count("retention actions");
            if (_rng.NextDouble() < wins) Rescue(flag.AthleteId);
        }
    }

    private (string Type, string Notes, double Wins) PickAction()
    {
        var r = _rng.NextDouble();
        return r switch
        {
            < 0.30 => (RetentionActionTypes.Call, Pick(["Called the family; coming back next week.", "Called; exams this month, will return after.", "Phoned the athlete, no answer; left a voicemail."]), 0.45),
            < 0.55 => (RetentionActionTypes.Message, Pick(["Sent a message, waiting for an answer.", "Messaged on Facebook about the new class times."]), 0.25),
            < 0.70 => (RetentionActionTypes.InPerson, Pick(["Spoke to the parent after class about exams.", "Talked with the athlete at the front desk."]), 0.5),
            < 0.80 => (RetentionActionTypes.Email, "Sent a personal email from the coach.", 0.2),
            < 0.90 => (RetentionActionTypes.PromoOffer, "Offered the early-renewal discount.", 0.4),
            _ => (RetentionActionTypes.ScheduleChange, Pick(["Offered a weekend schedule.", "Moved to the earlier evening class."]), 0.35)
        };
    }

    // ------------------------------------------------------------------ the year-long life of a member (Standard and up)

    private static readonly double[] Churn = [0.04, 0.10, 0.22, 0.4, 0.14];   // by Habit: Dedicated, Regular, Casual, Fading, Returning

    private double Chance(Habit habit) => habit switch { Habit.Dedicated => 0.72, Habit.Regular => 0.44, Habit.Casual => 0.24, Habit.Fading => 0.5, _ => 0.46 };

    private DateTime At(DateOnly day, int fromHour, int toHour) => LocalTime(day.ToDateTime(TimeOnly.MinValue), fromHour, toHour);

    /// <summary>A new member: their first period, then one training-day event per class day until today (decided on the day).</summary>
    private void StartLife(Guid athleteId, Habit habit)
    {
        _lives[athleteId] = new Life { Habit = habit };
        NewPeriod(athleteId);
        var first = AppClock.Today.AddDays(1);
        var last = DateOnly.FromDateTime(AppClock.ToLocal(_realNowUtc));
        for (var day = first; day <= last; day = day.AddDays(1))
        {
            if (day.DayOfWeek == DayOfWeek.Sunday) continue;
            var d = day;
            Schedule(At(day, 16, 20), () => TrainingDay(athleteId, d));
        }
    }

    /// <summary>At the start of each period: stay or leave? A leaver drifts away and doesn't renew; a stayer renews, now and then after a break.</summary>
    private void NewPeriod(Guid athleteId)
    {
        if (!_lives.TryGetValue(athleteId, out var life)) return;
        if (new PaymentService(_databases, _admin).GetContext(athleteId).Value?.MembershipExpiry is not { } expiry) return;
        var today = AppClock.Today;
        life.Expiry = expiry;
        life.Leaving = _rng.NextDouble() < Churn[(int)life.Habit];
        life.DriftFrom = life.Leaving ? expiry.AddDays(-_rng.Next(14, 36)) : null;
        life.BreakFrom = life.BreakTo = null;
        var length = expiry.DayNumber - today.DayNumber;
        if (!life.Leaving && length > 24 && _rng.NextDouble() < 0.3)
        {
            var from = today.AddDays(_rng.Next(3, length - 16));
            life.BreakFrom = from;
            life.BreakTo = from.AddDays(_rng.Next(6, 13));
        }
        if (!life.Leaving) ScheduleRenewalAt(athleteId, expiry);
        else if (_rng.NextDouble() < 0.15) Schedule(At(expiry.AddDays(_rng.Next(10, 61)), 9, 13), () => Comeback(athleteId));   // back on their own
    }

    /// <summary>Most renew a few days early; some a little late; a few much later.</summary>
    private void ScheduleRenewalAt(Guid athleteId, DateOnly expiry)
    {
        var r = _rng.NextDouble();
        var day = r < 0.72 ? expiry.AddDays(-(int)Math.Floor(Math.Pow(_rng.NextDouble(), 2) * 12))
            : r < 0.92 ? expiry.AddDays(_rng.Next(1, 8))
            : expiry.AddDays(_rng.Next(8, 23));
        if (day < AppClock.Today) day = AppClock.Today;
        Schedule(At(day, 9, 13), () =>
        {
            if (_lives.TryGetValue(athleteId, out var life) && life.Expiry == expiry) Renew(athleteId, life.Habit);
        });
    }

    private void TrainingDay(Guid athleteId, DateOnly day)
    {
        var life = _lives[athleteId];
        if (day > life.Expiry) return;   // the membership is over (a renewal moves it on)
        if (life.BreakFrom is { } from && day >= from && day <= life.BreakTo) return;
        var p = Chance(life.Habit);
        if ((day.Month == 12 && day.Day >= 15) || (day.Month == 1 && day.Day <= 20)) p *= 0.55;   // the holidays are quiet
        if (life.Leaving && life.DriftFrom is { } drift && day >= drift)
        {
            var span = Math.Max(1, life.Expiry.DayNumber - drift.DayNumber);
            p *= Math.Max(0.03, 1 - 1.5 * (day.DayNumber - drift.DayNumber) / span);
        }
        if (_rng.NextDouble() < p) CheckIn(athleteId);
    }

    /// <summary>Won back (by a retention action or a campaign): stays this period, or renews again if it already ran out.</summary>
    private void Rescue(Guid athleteId)
    {
        if (!_lives.TryGetValue(athleteId, out var life)) return;
        if (AppClock.Today <= life.Expiry)
        {
            if (!life.Leaving && life.BreakFrom is null) return;
            var wasLeaving = life.Leaving;
            life.Leaving = false;
            life.DriftFrom = null;
            life.BreakFrom = life.BreakTo = null;
            if (wasLeaving) ScheduleRenewalAt(athleteId, life.Expiry);
        }
        else Schedule(Now().AddDays(_rng.Next(1, 8)), () => Comeback(athleteId));
    }

    private void Comeback(Guid athleteId)
    {
        if (!_lives.TryGetValue(athleteId, out var life) || life.Expiry >= AppClock.Today) return;
        Renew(athleteId, life.Habit);
    }

    /// <summary>A campaign from the opportunity the data shows; the people contacted respond more than the ones held back.</summary>
    private void SeedCampaign(bool finished)
    {
        var campaigns = new CampaignService(_databases, _manager);
        if (!campaigns.CanWrite) return;
        var preferred = finished ? OpportunityCodes.WinBack : OpportunityCodes.RenewalRisk;
        var o = new RetentionInsightsService(_databases, _manager).Opportunities()
            .Where(x => x.Audience == EmailRecipientTypes.Athlete && x.Code != OpportunityCodes.SeasonalDip)
            .OrderBy(x => x.Code == preferred ? 0 : 1).FirstOrDefault();
        if (o is null) return;
        var today = AppClock.Today;
        var created = campaigns.Create(new CampaignModel
        {
            Name = o.SuggestedName, Goal = o.Goal, Basis = o.Basis, OpportunityCode = o.Code, Audience = o.Audience,
            Subject = o.SuggestedSubject, Body = o.SuggestedBody, StartDate = today, EndDate = today.AddDays(14), MeasureDays = 30,
            HoldOut = o.TargetIds.Count >= CampaignService.MinForHoldOut, TargetIds = o.TargetIds
        });
        if (!created.Succeeded || !campaigns.Start(created.Value).Succeeded) return;
        Count("campaigns");
        foreach (var t in campaigns.Detail(created.Value).Value?.Targets ?? [])
            if (_rng.NextDouble() < (t.Group == "Held back" ? 0.1 : 0.45)) Rescue(t.RecipientId);
    }

    // ------------------------------------------------------------------ promotion tests (Standard)

    private void PromotionTests()
    {
        // A completed test three weeks ago: created, collected, one refund, mixed results.
        Guid? done = null;
        Schedule(Ago(34, 10), () =>
        {
            var service = new PromotionTestService(_databases, _manager);
            var picks = service.Candidates(null, false).Take(8).Select(c => new PromotionPick(c.AthleteId)).ToList();
            if (service.Candidates(null, true).FirstOrDefault(c => c is { IsEligible: false, Blocked: null }) is { } extra) picks.Add(new PromotionPick(extra.AthleteId, "Assessed by the coach: ready in technique"));
            if (picks.Count < 2) return;
            var date = AppClock.Today.AddDays(13);
            var result = service.Create(new PromotionTestFormModel { Name = $"{date:MMMM} promotion test", EventDate = date, StartTime = new TimeOnly(9, 0), Venue = "Main gym", FeeAmount = Fee(ChargeTypes.PromotionTest), PaymentDueDate = date.AddDays(-2) }, picks);
            if (!result.Succeeded) return;
            done = result.Id;
            Count("tests", 1);
            Count("test entries", picks.Count);
        });
        Schedule(Ago(30, 17), () => Collect(done, all: false));
        Schedule(Ago(26, 12), () => WithdrawAndRefund(done));
        Schedule(Ago(22, 18), () => Collect(done, all: false));
        Schedule(Ago(21, 18), () =>
        {
            if (done is not { } id) return;
            var service = new PromotionTestService(_databases, _manager);
            var people = service.Get(id).Value!.Participants.Where(p => p.IsActive).ToList();
            var results = people.Select((p, i) => new TestResultInput(p.ParticipantId,
                i == 1 ? PromotionResults.Failed : i == 3 ? PromotionResults.Absent : PromotionResults.Passed, null, p.IsOwed ? "Pays on the next class, agreed with the parent" : null)).ToList();
            if (service.RecordResults(id, results).Succeeded) Count("test results", results.Count);
        });

        // A test that was cancelled, with its payment given back.
        Guid? cancelled = null;
        Schedule(Ago(16, 10), () =>
        {
            var service = new PromotionTestService(_databases, _manager);
            var picks = service.Candidates(null, true).Where(c => c.Blocked is null).Take(3).Select(c => new PromotionPick(c.AthleteId, c.IsEligible ? null : "Make-up test")).ToList();
            if (picks.Count < 2) return;
            var result = service.Create(new PromotionTestFormModel { Name = "Make-up test", EventDate = AppClock.Today.AddDays(6), StartTime = new TimeOnly(14, 0), Venue = "Main gym", FeeAmount = Fee(ChargeTypes.PromotionTest) }, picks);
            if (!result.Succeeded) return;
            cancelled = result.Id;
            Count("tests", 1);
            Count("test entries", picks.Count);
        });
        Schedule(Ago(14, 18), () => Collect(cancelled, all: false, atMost: 1));
        Schedule(Ago(12, 9), () =>
        {
            if (cancelled is not { } id || !new PromotionTestService(_databases, _manager).Cancel(id, "Gym closed for repairs").Succeeded) return;
            var paid = new PromotionTestService(_databases, _admin).Get(id).Value!.Participants.Where(p => p.CanRefund).Select(p => p.FeeChargeId!.Value).ToList();
            if (paid.Count > 0 && new RefundService(_databases, _admin).RefundCancelledEvent(paid, PaymentMethods.Cash, "Test cancelled").Succeeded) Count("refunds", paid.Count);
        });

        // An open test coming up: about half of those who are ready, so some are left to demo enlisting.
        Guid? open = null;
        Schedule(Ago(3, 11), () =>
        {
            var service = new PromotionTestService(_databases, _manager);
            var ready = service.Candidates(null, false);
            var picks = ready.Take(Math.Max(2, (ready.Count + 1) / 2)).Select(c => new PromotionPick(c.AthleteId)).ToList();
            if (picks.Count == 0) return;
            var date = AppClock.Today.AddDays(12);
            var result = service.Create(new PromotionTestFormModel { Name = $"{date:MMMM} promotion test", EventDate = date, StartTime = new TimeOnly(9, 0), Venue = "Main gym", FeeAmount = Fee(ChargeTypes.PromotionTest), PaymentDueDate = date.AddDays(-1) }, picks);
            if (!result.Succeeded) return;
            open = result.Id;
            Count("tests", 1);
            Count("test entries", picks.Count);
        });
        Schedule(Ago(1, 17), () => Collect(open, all: false, atMost: 2));
    }

    private void Collect(Guid? testId, bool all, int atMost = int.MaxValue)
    {
        if (testId is not { } id) return;
        var owed = new PromotionTestService(_databases, _manager).Get(id).Value?.Participants.Where(p => p.IsOwed).ToList() ?? [];
        CollectFees(owed.Take(all ? owed.Count : Math.Min(atMost, Math.Max(1, owed.Count - 1))).Select(p => p.FeeChargeId!.Value).ToList());
    }

    private void CollectFees(List<Guid> chargeIds)
    {
        if (chargeIds.Count == 0) return;
        var payments = new PaymentService(_databases, Pick(_desk));
        var total = payments.FeesToCollect(chargeIds).Sum(f => f.AmountValue);
        if (payments.CollectFees(new CollectFeesModel { ChargeIds = chargeIds, PaymentMethod = PaymentMethods.Cash, PaymentDate = AppClock.Today, AmountTendered = Tender(total) }).Succeeded)
            Count("event payments", chargeIds.Count);
    }

    private void WithdrawAndRefund(Guid? testId)
    {
        if (testId is not { } id) return;
        var service = new PromotionTestService(_databases, _admin);
        if (service.Get(id).Value!.Participants.LastOrDefault(p => p.IsActive && p.Payment == EventFeeStates.Paid) is not { } p) return;
        if (service.Withdraw(p.ParticipantId, "Sprained ankle", refund: true, refundMethod: PaymentMethods.Cash).Succeeded) Count("refunds", 1);
    }

    // ------------------------------------------------------------------ tournaments (Standard)

    private void Tournaments()
    {
        Guid? past = null, next = null;
        Schedule(Ago(40, 14), () => past = NewTournament("Regional Friendship Cup", 25, 8));
        Schedule(Ago(32, 17), () => CollectRoster(past, int.MaxValue));
        Schedule(Ago(18, 10), () =>
        {
            if (past is not { } id) return;
            var service = new TournamentService(_databases, _manager);
            var owed = service.Get(id).Value!.Entries.Where(e => e.IsOwed).Select(e => e.RosterId).ToList();
            if (owed.Count > 0) service.AllowUnpaid(id, owed, "School pays after the event");
            if (service.Submit(id).Succeeded) Count("rosters submitted", 1);
        });
        Schedule(Ago(5, 15), () => next = NewTournament("City Taekwondo Open", 23, 6));
        Schedule(Ago(2, 17), () => CollectRoster(next, 3));
    }

    private Guid? NewTournament(string name, int daysAhead, int entries)
    {
        var service = new TournamentService(_databases, _manager);
        var date = AppClock.Today.AddDays(daysAhead);
        var picks = service.Candidates(null, date).Where(c => c.IsEligible).OrderBy(_ => _rng.Next()).Take(entries).Select(c => new RosterPick(c.AthleteId)).ToList();
        if (picks.Count < 2) return null;
        var result = service.Create(new TournamentFormModel
        {
            Name = name, EventDate = date, StartTime = new TimeOnly(8, 0), Venue = "City Gymnasium", Organizer = "Regional Taekwondo Association",
            RegistrationDeadline = date.AddDays(-7), FeeAmount = Fee(ChargeTypes.Tournament)
        }, picks);
        if (!result.Succeeded) return null;
        Count("tournaments", 1);
        Count("roster entries", picks.Count);
        return result.Id;
    }

    private void CollectRoster(Guid? tournamentId, int atMost)
    {
        if (tournamentId is not { } id) return;
        var owed = new TournamentService(_databases, _manager).Get(id).Value?.Entries.Where(e => e.IsOwed).ToList() ?? [];
        CollectFees(owed.Take(Math.Min(atMost, Math.Max(1, owed.Count - 1))).Select(e => e.FeeChargeId!.Value).ToList());
    }

    // ------------------------------------------------------------------ inventory (Standard)

    private void Inventory(DateTime start)
    {
        (string Name, string Category, int Threshold, int Opening)[] items =
        [
            ("Sparring gloves (pair)", "Sparring gear", 6, 20), ("Head guard", "Sparring gear", 5, 12), ("Body protector", "Sparring gear", 5, 14), ("Shin guards (pair)", "Sparring gear", 6, 16),
            ("Kicking paddle", "Training", 4, 10), ("Training mat", "Training", 8, 24), ("White belt", "Belts", 10, 30), ("Yellow belt", "Belts", 8, 18), ("Dobok (uniform), size 3", "Uniforms", 5, 12)
        ];
        foreach (var item in items)
            Schedule(LocalTime(start.AddDays(3), 9, 12), () =>
            {
                var saved = new InventoryService(_databases, _manager).Save(new InventoryItemModel { Name = item.Name, Category = item.Category, ReorderThreshold = item.Threshold, OpeningStock = item.Opening });
                if (!saved.Succeeded) return;
                Count("inventory items", 1);
                for (var i = 0; i < 3; i++)
                    Schedule(LocalTime(start.AddDays(20 + i * 22 + _rng.Next(10)), 9, 18), () =>
                    {
                        var service = new InventoryService(_databases, _manager);
                        var type = Pick([EquipmentMovementTypes.Discard, EquipmentMovementTypes.Discard, EquipmentMovementTypes.Adjustment, EquipmentMovementTypes.In]);
                        var quantity = type == EquipmentMovementTypes.In ? _rng.Next(2, 7) : type == EquipmentMovementTypes.Adjustment ? -_rng.Next(1, 3) : _rng.Next(2, 6);
                        if (service.Move(new StockMovementModel
                            {
                                ItemId = saved.Value, MovementType = type, Quantity = quantity, MovementDate = AppClock.Today,
                                Reason = type switch { EquipmentMovementTypes.Discard => Pick(["Torn", "Given to a new member", "Worn out"]), EquipmentMovementTypes.Adjustment => "Counted fewer on the shelf", _ => null }
                            }).Succeeded) Count("stock movements", 1);
                    });
            });
    }

    // ------------------------------------------------------------------ helpers

    private void Schedule(DateTime whenUtc, Action action) => _queue.Enqueue(action, (whenUtc, _seq++));

    private void Count(string kind, int n = 1)
    {
        if (n <= 0) return;
        _transactions += n;
        _tally[kind] = _tally.GetValueOrDefault(kind) + n;
    }

    private static DateTime Now() => DOMAIN.Common.Clock.UtcNow;

    private decimal Fee(string chargeType) => _lookups.FeeFor(chargeType) ?? 0m;

    /// <summary>The given local hour, some days before today.</summary>
    private DateTime Ago(int days, int hour) => AppClock.ToUtc(AppClock.ToLocal(_realNowUtc).Date.AddDays(-days).AddHours(hour));

    /// <summary>UTC instant on the given (local) day at a random hour in [fromHour, toHour).</summary>
    private DateTime LocalTime(DateTime day, int fromHour, int toHour) =>
        AppClock.ToUtc(DateTime.SpecifyKind(day.Date, DateTimeKind.Local).AddHours(_rng.Next(fromHour, toHour)).AddMinutes(_rng.Next(0, 60)));

    private Guid? RegisteredBefore(DateTime utc)
    {
        var eligible = _athletes.Where(a => a.RegisteredUtc < utc).ToList();
        return eligible.Count == 0 ? null : eligible[_rng.Next(eligible.Count)].Id;
    }

    private readonly HashSet<string> _usedNames = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>A demo person; every full name is used once (no two different "Juan Dela Cruz").</summary>
    private (string First, string Last, bool Male) Person()
    {
        for (var attempt = 0; ; attempt++)
        {
            var male = _rng.NextDouble() < 0.5;
            var first = Pick(male ? FirstMale : FirstFemale);
            var last = Pick(LastNames);
            if (_usedNames.Add($"{first} {last}") || attempt > 200) return (first, last, male);
        }
    }

    /// <summary>@example.com is reserved for examples: nothing sent there can reach a person.</summary>
    private static string Address(string first, string last) => $"{first}.{last}".ToLowerInvariant().Replace(" ", "") + "@example.com";

    private string Phone() => "09" + _rng.Next(10, 99) + _rng.Next(1000000, 9999999);

    /// <summary>Cash handed over: the amount due, or rounded up to the next ₱100 / ₱500 (change computed by the service).</summary>
    private decimal Tender(decimal due) => _rng.Next(3) switch
    {
        0 => due,
        1 => Math.Ceiling(due / 100m) * 100m,
        _ => Math.Ceiling(due / 500m) * 500m
    };

    private T Pick<T>(IReadOnlyList<T> items) => items[_rng.Next(items.Count)];
}
