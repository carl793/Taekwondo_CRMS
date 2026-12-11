using Microsoft.EntityFrameworkCore;
using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA.DOMAIN.Common;
using NTA.DOMAIN.Licensing;
using NTA.DOMAIN.Services;
using NTA.INFRASTRUCTURE.data;

namespace NTA.APPLICATION.Services;

/// <summary>
/// Development &amp; Retention → Athlete Records: every athlete's complete record. Attendance and
/// payments are shown as recorded history (both are Basic features). Development tracking —
/// promotion tests and tournaments — appears only when the plan includes it; otherwise the
/// profile says it is not part of the plan. Editing goes through AthleteService (Manager+).
/// </summary>
public sealed class AthleteRecordService : ServiceBase
{
    public AthleteRecordService(CrmsDatabases databases, UserSession session) : base(databases, session) { }

    public List<AthleteRecordItem> List(AthleteRecordFilter filter)
    {
        if (!CanRead(Features.AthleteRecords)) return new();
        var lookups = LoadLookups();
        var today = AppClock.Today;
        using var db = Databases.Branch();

        var query = db.Athletes.AsNoTracking();
        if (Clean(filter.Search) is { } q)
            query = query.Where(a => (a.FirstName + " " + a.LastName).Contains(q)
                                     || (a.ContactNumber != null && a.ContactNumber.Contains(q))
                                     || (a.Email != null && a.Email.Contains(q)));
        if (filter.BeltRankId is { } belt) query = query.Where(a => a.BeltRankId == belt);
        if (filter.Specialization is { } spec) query = query.Where(a => a.Specialization == spec);

        var athletes = query.OrderBy(a => a.LastName).ThenBy(a => a.FirstName).ToList();
        var lastCheckIn = CanRead(Features.Attendance)
            ? db.AttendanceRecords.AsNoTracking()
                .Where(r => r.Status == AttendanceStatuses.Allowed || r.OverrideStatus == OverrideStatuses.Approved)
                .GroupBy(r => r.AthleteId)
                .Select(g => new { AthleteId = g.Key, Last = g.Max(r => r.CheckInDateTime) })
                .ToDictionary(x => x.AthleteId, x => (DateTime?)x.Last)
            : new Dictionary<Guid, DateTime?>();

        return athletes
            .Select(a => new { Athlete = a, Status = MembershipRules.EffectiveStatus(a.MembershipStatus, a.MembershipExpiryDate, today) })
            .Where(x => filter.MembershipStatus is null || x.Status == filter.MembershipStatus)
            .Select(x => new AthleteRecordItem
            {
                AthleteId = x.Athlete.AthleteId,
                Gender = x.Athlete.Gender,
                Athlete = x.Athlete.FullName,
                BeltRank = lookups.BeltRankName(x.Athlete.BeltRankId),
                Specialization = x.Athlete.Specialization,
                AgeCategory = lookups.AgeCategoryName(x.Athlete.AgeCategoryId),
                WeightCategory = lookups.WeightCategoryName(x.Athlete.WeightCategoryId),
                MembershipStatus = x.Status,
                ValidUntil = AppClock.FormatDate(x.Athlete.MembershipExpiryDate),
                LastCheckIn = lastCheckIn.TryGetValue(x.Athlete.AthleteId, out var last) ? AppClock.FormatDate(last) : "—",
                Category = Category(lookups.AgeCategoryName(x.Athlete.AgeCategoryId), lookups.WeightCategoryName(x.Athlete.WeightCategoryId))
            }).ToList();
    }

    /// <summary>"Teens · Fin"; one part when the other is not set; "—" when neither is.</summary>
    private static string Category(string age, string weight) =>
        string.Join(" · ", new[] { age, weight }.Where(p => p is { Length: > 0 } && p != "—")) is { Length: > 0 } both ? both : "—";

    public OperationResult<AthleteProfile> Profile(Guid athleteId)
    {
        if (!CanRead(Features.AthleteRecords))
            return OperationResult<AthleteProfile>.Fail("Athlete records are not included in this club's plan.");
        var lookups = LoadLookups();
        var today = AppClock.Today;
        using var db = Databases.Branch();

        var a = db.Athletes.AsNoTracking().FirstOrDefault(x => x.AthleteId == athleteId);
        if (a is null) return OperationResult<AthleteProfile>.Fail("Athlete not found.");
        var status = MembershipRules.EffectiveStatus(a.MembershipStatus, a.MembershipExpiryDate, today);

        // Attendance: recorded history (a Basic feature). "Attended" = allowed, or let in by an Admin override.
        int attended = 0, thisMonth = 0;
        string lastCheckIn = "—";
        var recent = new List<ProfileCheckIn>();
        if (CanRead(Features.Attendance))
        {
            var records = db.AttendanceRecords.AsNoTracking().Where(r => r.AthleteId == athleteId)
                .OrderByDescending(r => r.CheckInDateTime).ToList();
            var monthStart = AppClock.StartOfDayUtc(new DateOnly(today.Year, today.Month, 1));
            var entered = records.Where(r => r.LetIn).ToList();
            attended = entered.Count;
            thisMonth = entered.Count(r => r.CheckInDateTime >= monthStart);
            lastCheckIn = entered.Count > 0 ? AppClock.FormatDateTime(entered[0].CheckInDateTime) : "—";
            recent = records.Take(10).Select(r => new ProfileCheckIn
            {
                Date = AppClock.FormatDateTime(r.CheckInDateTime),
                Status = CheckInRules.DisplayStatus(r.Status, r.OverrideStatus),
                Note = r.Status != AttendanceStatuses.Denied ? ""
                    : Labels.DenialReason(r.DenialReason) + DashboardService.OverrideSuffix(r.OverrideStatus)
            }).ToList();
        }

        string? balance = null, lastPayment = null, paidToDate = null;
        if (CanRead(Features.Payments))
        {
            var unpaid = db.Charges.AsNoTracking()
                .Where(c => c.AthleteId == athleteId && c.Status == ChargeStatuses.Unpaid)
                .Select(c => new { c.Amount, c.DueDate }).ToList();
            var overdue = unpaid.Where(c => c.DueDate is { } due && due < today).Sum(c => c.Amount);
            balance = unpaid.Count == 0 ? "Nothing due"
                : AppClock.FormatMoney(unpaid.Sum(c => c.Amount)) + (overdue > 0 ? $" ({AppClock.FormatMoney(overdue)} overdue)" : "");
            var payment = db.Payments.AsNoTracking()
                .Where(p => !p.IsVoided && p.Charge!.AthleteId == athleteId)
                .OrderByDescending(p => p.PaymentDate).ThenByDescending(p => p.CreatedAt)
                .Select(p => new { p.PaymentDate, p.AmountDue, p.Charge!.ChargeType })
                .FirstOrDefault();
            lastPayment = payment is null ? "No payments yet"
                : $"{AppClock.FormatMoney(payment.AmountDue)} on {AppClock.FormatDate(payment.PaymentDate)} ({Labels.ChargeType(payment.ChargeType)})";
            var paid = db.Payments.AsNoTracking()
                .Where(p => !p.IsVoided && p.Charge!.AthleteId == athleteId)
                .Select(p => p.AmountDue).ToList();
            var givenBack = db.Refunds.AsNoTracking().Where(r => r.Payment!.Charge!.AthleteId == athleteId).Sum(r => (decimal?)r.Amount) ?? 0m;
            paidToDate = paid.Count == 0 ? "₱0.00"
                : $"{AppClock.FormatMoney(paid.Sum())} ({paid.Count} payment{(paid.Count == 1 ? "" : "s")})" +
                  (givenBack > 0 ? $", {AppClock.FormatMoney(givenBack)} refunded" : "");
        }

        // Promotion history: every recorded test result (failed attempts too), and promotions from
        // before test events existed. A pass that was taken back says so.
        List<ProfilePromotion>? promotions = null;
        string? progress = null;
        if (CanRead(Features.PromotionTests))
        {
            var belt = lookups.BeltRanks.FirstOrDefault(b => b.BeltRankId == a.BeltRankId);
            var next = AthleteRules.NextBelt(belt, lookups.BeltRanks);
            var sessions = SessionCounter.Count(a, SessionCounter.LetInDays(db, athleteId));
            progress = next is null ? "Top belt"
                : belt?.RequiredSessions is { } required
                    ? $"{AthleteRules.GetPromotionProgress(sessions, required)} sessions toward {next.Name}" + (sessions >= required ? " (ready to test)" : "")
                    : $"{sessions} session(s), no requirement set for {next.Name}";
            var tested = db.PromotionTestParticipants.AsNoTracking().Include(p => p.PromotionTest)
                .Where(p => p.AthleteId == athleteId && p.Result != PromotionResults.Withdrawn && p.PromotionTest!.Status != PromotionTestStatuses.Cancelled).ToList()
                .Select(p => (Date: p.PromotionTest!.EventDate, Row: new ProfilePromotion
                {
                    Date = AppClock.FormatDate(p.PromotionTest!.EventDate),
                    From = lookups.BeltRankName(p.FromBeltRankId),
                    To = lookups.BeltRankName(p.TargetBeltRankId),
                    Event = p.PromotionTest.Name,
                    Result = p.Result == PromotionResults.Pending ? "Registered" : p.Result,
                    Sessions = p.SessionsAtEnlist.ToString()
                }));
            var older = db.BeltPromotionRecords.AsNoTracking().Where(p => p.AthleteId == athleteId && p.PromotionTestId == null).ToList()
                .Select(p => (Date: p.PromotionDate, Row: new ProfilePromotion
                {
                    Date = AppClock.FormatDate(p.PromotionDate),
                    From = lookups.BeltRankName(p.FromBeltRankId),
                    To = lookups.BeltRankName(p.ToBeltRankId),
                    Result = p.IsReversed ? "Taken back" : PromotionResults.Passed
                }));
            promotions = tested.Concat(older).OrderByDescending(x => x.Date).Select(x => x.Row).ToList();
        }

        List<ProfileTournament>? tournaments = null;
        if (CanRead(Features.TournamentRosters))
            tournaments = db.TournamentRosters.AsNoTracking().Include(r => r.Tournament).Where(r => r.AthleteId == athleteId)
                .OrderByDescending(r => r.Tournament!.EventDate).ToList()
                .Select(r => new ProfileTournament
                {
                    Date = AppClock.FormatDate(r.Tournament?.EventDate),
                    Tournament = r.Tournament?.Name ?? "",
                    Division = r.DivisionText ?? "—",
                    Discipline = r.Discipline,
                    Status = r.Status == RosterStatuses.Withdrawn ? "Withdrawn" : EventRules.TournamentDisplay(r.Tournament!.Status, r.Tournament.EventDate, today)
                }).ToList();

        var guardian = string.Join(" · ", new[] { a.GuardianName, a.GuardianContactNumber }.Where(s => !string.IsNullOrWhiteSpace(s)));
        return OperationResult<AthleteProfile>.Ok(new AthleteProfile
        {
            AthleteId = a.AthleteId,
            FullName = a.FullName,
            CanEdit = Session.HasAtLeast(UserRoles.Manager) && Session.CanWrite(Features.Registration),
            PhotoUrl = a.PhotoUrl,
            PhotoPending = PhotoStore.IsPending(a.AthleteId),
            CanSetPhoto = Session.CanWrite(Features.Registration) && a.BranchId == Session.BranchId
                          && (a.PhotoUrl is null && !PhotoStore.IsPending(a.AthleteId) || Session.HasAtLeast(UserRoles.Manager)),
            CanRemovePhoto = Session.CanWrite(Features.Registration) && a.BranchId == Session.BranchId && Session.HasAtLeast(UserRoles.Manager)
                             && (a.PhotoUrl is not null || PhotoStore.IsPending(a.AthleteId)),
            CanReplaceQr = Session.CanWrite(Features.Registration) && a.BranchId == Session.BranchId && Session.HasAtLeast(UserRoles.Manager),
            Gender = a.Gender,
            Birthdate = AppClock.FormatDate(a.Birthdate),
            Age = AthleteRules.ComputeAge(a.Birthdate, today),
            Specialization = a.Specialization,
            Contact = a.ContactNumber ?? "—",
            Email = a.Email ?? "—",
            Address = a.Address ?? "—",
            EmergencyContact = a.EmergencyContact ?? "—",
            Guardian = guardian,
            EmailUpdates = a.EmailOptIn ? "Yes" : "No",
            BeltRank = lookups.BeltRankName(a.BeltRankId),
            AgeCategory = lookups.AgeCategoryName(a.AgeCategoryId),
            WeightCategory = lookups.WeightCategoryName(a.WeightCategoryId),
            Weight = a.WeightKg.ToString("0.#") + " kg",
            Plan = lookups.PlanName(a.MembershipPlanId),
            MembershipStatus = status,
            Enrolled = AppClock.FormatDate(a.EnrollmentDate),
            // A renewal paid ahead stacks: the latest paid period starts when the current one ends.
            MembershipPeriod = a.MembershipStartDate > today
                ? $"until {AppClock.FormatDate(a.MembershipExpiryDate)} (renewed ahead: the {lookups.PlanName(a.MembershipPlanId)} period starts {AppClock.FormatDate(a.MembershipStartDate)})"
                : $"{AppClock.FormatDate(a.MembershipStartDate)} – {AppClock.FormatDate(a.MembershipExpiryDate)}",
            SessionsAttended = attended,
            SessionsThisMonth = thisMonth,
            LastCheckIn = lastCheckIn,
            RecentCheckIns = recent,
            BalanceDue = balance,
            LastPayment = lastPayment,
            PaidToDate = paidToDate,
            Promotions = promotions,
            Tournaments = tournaments,
            PromotionProgress = progress,
            CanCorrectBelt = Session.IsAdmin && CanRead(Features.PromotionTests) && Session.CanWrite(Features.Registration),
            CanCancelMembership = Session.IsAdmin && Session.CanWrite(Features.Payments) && a.MembershipExpiryDate > today,
            CanCorrectDates = Session.IsAdmin && Session.CanWrite(Features.Registration) && a.MembershipExpiryDate is not null,
            MembershipStart = a.MembershipStartDate,
            BeltRankId = a.BeltRankId,
            PlanName = Session.Licence.Tier
        });
    }
}
