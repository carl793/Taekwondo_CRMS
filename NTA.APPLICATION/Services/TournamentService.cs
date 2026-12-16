using Microsoft.EntityFrameworkCore;
using NTA.APPLICATION.Common;
using NTA.APPLICATION.Lookups;
using NTA.APPLICATION.Models;
using NTA.DOMAIN.Common;
using NTA.DOMAIN.Entities.Branch;
using NTA.DOMAIN.Licensing;
using NTA.DOMAIN.Services;
using NTA.INFRASTRUCTURE.data;

namespace NTA.APPLICATION.Services;

/// <summary>
/// Development &amp; Retention → Tournament Rosters (Standard, Manager and up). The CRMS prepares
/// the club's official roster: enlist many athletes at once (one entry and one linked fee each),
/// derive every division from age on the event date, gender, weight and belt, then submit. The
/// submitted roster is a snapshot and can be exported; matchmaking belongs to the organizer.
/// </summary>
public sealed class TournamentService : ServiceBase
{
    private const string EntryIndex = "IX_TournamentRosters_TournamentId_AthleteId";
    private const decimal MaxFee = 1_000_000m;

    public TournamentService(CrmsDatabases databases, UserSession session) : base(databases, session) { }

    public bool CanView => CanReadAsManager(Features.TournamentRosters);
    public bool CanWrite => CanView && Session.CanWrite(Features.TournamentRosters);

    // ------------------------------------------------------------------ reading

    /// <param name="status">A displayed status (TournamentStatuses.Displayed), or null for all.</param>
    public List<TournamentItem> List(string? status = null)
    {
        if (!CanView) return new();
        var today = AppClock.Today;
        using var db = Databases.Branch();
        return db.TournamentEvents.AsNoTracking()
            .Select(e => new { e.TournamentId, e.Name, e.EventDate, e.Status, Listed = e.Roster.Count(r => r.Status == RosterStatuses.Listed) })
            .ToList()
            .Select(e => (Row: e, Display: EventRules.TournamentDisplay(e.Status, e.EventDate, today)))
            .Where(x => status is null || x.Display == status)
            .OrderByDescending(x => x.Row.EventDate >= today && x.Row.Status != TournamentStatuses.Cancelled)
            .ThenBy(x => x.Row.EventDate >= today ? x.Row.EventDate.DayNumber : -x.Row.EventDate.DayNumber)
            .Select(x => new TournamentItem
            {
                TournamentId = x.Row.TournamentId,
                StatusCode = x.Row.Status,
                Tournament = x.Row.Name,
                Date = AppClock.FormatDate(x.Row.EventDate),
                Entries = x.Row.Listed.ToString(),
                Status = x.Display
            }).ToList();
    }

    public OperationResult<TournamentDetail> Get(Guid tournamentId)
    {
        if (!CanView) return OperationResult<TournamentDetail>.Fail("Tournament rosters are for Managers and Admins, from the Standard plan.");
        var lookups = LoadLookups();
        var today = AppClock.Today;
        var localNow = AppClock.ToLocal(AppClock.UtcNow);
        using var db = Databases.Branch();
        var e = db.TournamentEvents.AsNoTracking().FirstOrDefault(x => x.TournamentId == tournamentId);
        if (e is null) return OperationResult<TournamentDetail>.Fail("Tournament not found.");
        var entries = LoadEntries(db, tournamentId, tracking: false);
        var refunded = EventFees.Refunded(db, ChargeIds(entries));
        var cancelled = e.Status == TournamentStatuses.Cancelled;
        var left = MembershipLedger.Cancelled(db, lookups, entries.Select(r => r.AthleteId).ToList());
        var refundable = EventRules.IsRefundable(cancelled, e.EventDate, e.StartTime, localNow);

        var rows = entries.Select(r =>
        {
            var active = !cancelled && r.Status == RosterStatuses.Listed;
            var state = EventRules.FeeState(r.FeeCharge, r.FeeChargeId is { } id && refunded.Contains(id), active, today);
            return (Entry: r, Division: DivisionOf(r, e, lookups), Line: new EventFees.Line(r.FeeCharge, active, state, !active && refundable && state == EventFeeStates.Paid));
        }).ToList();

        return OperationResult<TournamentDetail>.Ok(new TournamentDetail
        {
            Form = ToForm(e),
            Status = e.Status,
            DisplayStatus = EventRules.TournamentDisplay(e.Status, e.EventDate, today),
            When = EventFees.When(e.EventDate, e.StartTime),
            CreatedBy = lookups.UserName(e.CreatedBy),
            Outcome = e.Status switch
            {
                TournamentStatuses.Submitted => $"Roster submitted by {lookups.UserName(e.SubmittedBy)} on {AppClock.FormatDateTime(e.SubmittedAt)}",
                TournamentStatuses.Cancelled => $"Cancelled by {lookups.UserName(e.CancelledBy)}: {e.CancelReason}",
                _ => ""
            },
            HasCommenced = EventRules.HasCommenced(e.EventDate, e.StartTime, localNow),
            DeadlinePassed = e.RegistrationDeadline < today,
            Money = EventFees.Summarize([.. rows.Select(r => r.Line), .. EventFees.Earlier(db, ChargeIds(entries), null, tournamentId, today)]),
            Entries = rows
                .OrderBy(r => r.Entry.Status == RosterStatuses.Withdrawn)
                .ThenBy(r => r.Entry.Athlete!.LastName).ThenBy(r => r.Entry.Athlete!.FirstName)
                .Select(r =>
                {
                    var (entry, division, line) = r;
                    var problems = new List<string>();
                    if (line.Active && e.Status == TournamentStatuses.Open)
                    {
                        problems.AddRange(division.Problems);
                        if (MembershipLedger.EventBlock(entry.Athlete!, left) is { } block) problems.Add(char.ToUpperInvariant(block[0]) + block[1..]);
                        if (EventRules.IsOwed(line.State) && entry.UnpaidAllowedBy is null) problems.Add("Fee unpaid");
                        if (entry.Athlete!.MembershipExpiryDate is { } end && end <= e.EventDate) problems.Add($"(membership expires {AppClock.FormatDate(end)})");
                    }
                    if (entry.UnpaidAllowedBy is { } by && EventRules.IsOwed(line.State)) problems.Add($"Unpaid allowed by {lookups.UserName(by)}: {entry.UnpaidReason}");
                    if (entry.Status == RosterStatuses.Withdrawn) problems.Add("Withdrawn");
                    return new RosterEntryRow
                    {
                        RosterId = entry.RosterId,
                        AthleteId = entry.AthleteId,
                        FeeChargeId = entry.FeeChargeId,
                        StatusCode = entry.Status,
                        IsActive = line.Active,
                        IsOwed = line.Active && EventRules.IsOwed(line.State),
                        UnpaidAllowed = entry.UnpaidAllowedBy is not null,
                        CanRefund = line.CanRefund,
                        Fee = entry.FeeCharge?.Amount ?? 0m,
                        Birthdate = entry.Athlete!.Birthdate,
                        WeightKg = entry.WeightKg ?? entry.Athlete.WeightKg,
                        Athlete = entry.Athlete.FullName,
                        Age = division.Age,
                        Gender = entry.Gender ?? entry.Athlete.Gender,
                        Belt = entry.BeltRankName ?? lookups.BeltRankName(entry.Athlete.BeltRankId),
                        Level = division.Level ?? "—",
                        Weight = $"{entry.WeightKg ?? entry.Athlete.WeightKg:0.##} kg",
                        WeightClass = division.WeightClass ?? "—",
                        Discipline = entry.Discipline,
                        Division = division.Text,
                        Payment = line.State + (line.Active && entry.UnpaidAllowedBy is not null && EventRules.IsOwed(line.State) ? " (allowed)" : ""),
                        Problems = string.Join(" · ", problems)
                    };
                }).ToList()
        });
    }

    /// <summary>Athletes for the picker: active members, with the division each would get on the event date.</summary>
    public List<AthletePickRow> Candidates(Guid? tournamentId, DateOnly eventDate)
    {
        if (!CanView) return new();
        var lookups = LoadLookups();
        var today = AppClock.Today;
        using var db = Databases.Branch();
        var listed = tournamentId is { } id
            ? db.TournamentRosters.AsNoTracking().Where(r => r.TournamentId == id && r.Status == RosterStatuses.Listed).Select(r => r.AthleteId).ToHashSet()
            : new HashSet<Guid>();
        return db.Athletes.AsNoTracking().OrderBy(a => a.LastName).ThenBy(a => a.FirstName).ToList()
            .Select(a => (Athlete: a, Status: MembershipRules.EffectiveStatus(a.MembershipStatus, a.MembershipExpiryDate, today)))
            .Where(x => x.Status == MembershipStatuses.Active)
            .Select(x =>
            {
                var a = x.Athlete;
                var d = Derive(a, a.Specialization, eventDate, lookups);
                var blocked = listed.Contains(a.AthleteId) ? "Already on this roster" : null;
                return new AthletePickRow
                {
                    AthleteId = a.AthleteId,
                    IsEligible = blocked is null && d.IsComplete,
                    Blocked = blocked,
                    BeltRankId = a.BeltRankId,
                    AgeCategory = d.AgeCategory,
                    Athlete = a.FullName,
                    Belt = lookups.BeltRankName(a.BeltRankId),
                    Gender = a.Gender,
                    Age = d.Age.ToString(),
                    Weight = $"{a.WeightKg:0.##} kg",
                    Discipline = a.Specialization,
                    Division = d.Text,
                    Membership = $"Active until {AppClock.FormatDate(a.MembershipExpiryDate)}",
                    Note = blocked ?? (d.IsComplete ? a.MembershipExpiryDate <= eventDate ? "Membership expires before the event" : "" : string.Join(" · ", d.Problems))
                };
            }).ToList();
    }

    public TournamentFormModel New() => new()
    {
        EventDate = AppClock.Today.AddDays(21),
        StartTime = new TimeOnly(8, 0),
        FeeAmount = LoadLookups().FeeFor(ChargeTypes.Tournament) ?? 0m
    };

    // ------------------------------------------------------------------ creating and enlisting

    /// <summary>Creates the tournament, with any athletes already picked, in one transaction.</summary>
    public BulkResult Create(TournamentFormModel m, IReadOnlyList<RosterPick> picks)
    {
        if (DenyManagerWrite(Features.TournamentRosters, "create a tournament") is { } denied) return BulkResult.Fail(denied.Errors);
        var errors = Validate(m, isNew: true);
        if (errors.Count > 0) return BulkResult.Fail(errors);
        var lookups = LoadLookups();
        BulkResult result = BulkResult.Fail("The tournament could not be saved. Please try again.");
        using var db = Databases.Branch();
        try
        {
            InTransaction(db, () =>
            {
                var e = new TournamentEvent { CreatedBy = Session.UserId, Status = TournamentStatuses.Open };
                Copy(m, e);
                db.TournamentEvents.Add(e);
                Audit(db, AuditActions.EventCreate, nameof(TournamentEvent), e.TournamentId,
                    $"Tournament \"{e.Name}\", {AppClock.FormatDate(e.EventDate)}, fee {AppClock.FormatMoney(e.FeeAmount)}");
                result = picks.Count == 0 ? BulkResult.Done("Tournament created.", e.TournamentId) : Enlist(db, e, picks, lookups);
                if (!result.Succeeded) return false;
                db.SaveChanges();
                return true;
            });
        }
        catch (DbUpdateException ex) when (IsDuplicate(ex, EntryIndex))
        {
            return BulkResult.Fail("One of these athletes was just added from another workstation. Refresh and try again.");
        }
        return result;
    }

    public BulkResult AddEntries(Guid tournamentId, IReadOnlyList<RosterPick> picks)
    {
        if (DenyManagerWrite(Features.TournamentRosters, "add athletes to a roster") is { } denied) return BulkResult.Fail(denied.Errors);
        if (picks.Count == 0) return BulkResult.Fail("Pick at least one athlete.");
        var lookups = LoadLookups();
        BulkResult result = BulkResult.Fail("The athletes could not be added. Please try again.");
        using var db = Databases.Branch();
        try
        {
            InTransaction(db, () =>
            {
                if (LockOpen(db, tournamentId, out var e) is { } problem) { result = BulkResult.Fail(problem); return false; }
                if (EventRules.HasCommenced(e!.EventDate, e.StartTime, AppClock.ToLocal(AppClock.UtcNow))) { result = BulkResult.Fail("The tournament has started, so the roster is closed."); return false; }
                result = Enlist(db, e, picks, lookups);
                if (!result.Succeeded) return false;
                db.SaveChanges();
                return true;
            });
        }
        catch (DbUpdateException ex) when (IsDuplicate(ex, EntryIndex))
        {
            return BulkResult.Fail("One of these athletes was just added from another workstation. Refresh and try again.");
        }
        return result;
    }

    /// <summary>Validates every pick (all-or-nothing) and adds the entries with their fees. Caller saves.</summary>
    private BulkResult Enlist(BranchDbContext db, TournamentEvent e, IReadOnlyList<RosterPick> picks, TenantLookups lookups)
    {
        var today = AppClock.Today;
        var ids = picks.Select(p => p.AthleteId).ToList();
        var athletes = db.Athletes.AsNoTracking().WhereIn(a => a.AthleteId, ids).ToDictionary(a => a.AthleteId);
        var existing = LoadEntries(db, e.TournamentId, tracking: true).ToDictionary(r => r.AthleteId);
        var refused = new List<(Guid, string, string)>();
        var accepted = new List<(Athlete Athlete, string Discipline)>();
        var seen = new HashSet<Guid>();
        foreach (var pick in picks)
        {
            if (!athletes.TryGetValue(pick.AthleteId, out var a)) { refused.Add((pick.AthleteId, "Athlete", "not found")); continue; }
            var status = MembershipRules.EffectiveStatus(a.MembershipStatus, a.MembershipExpiryDate, today);
            var discipline = pick.Discipline ?? a.Specialization;
            if (!seen.Add(pick.AthleteId)) refused.Add((pick.AthleteId, a.FullName, "picked twice"));
            else if (existing.TryGetValue(a.AthleteId, out var row) && row.Status == RosterStatuses.Listed) refused.Add((a.AthleteId, a.FullName, "already on this roster"));
            else if (status != MembershipStatuses.Active) refused.Add((a.AthleteId, a.FullName, $"membership {status.ToLowerInvariant()}: renew first"));
            else if (!Specializations.All.Contains(discipline)) refused.Add((a.AthleteId, a.FullName, "choose a discipline"));
            else accepted.Add((a, discipline));
        }
        if (refused.Count > 0) return BulkResult.Refuse(refused, "Nothing was saved. Please check these athletes:");

        var refunded = EventFees.Refunded(db, ChargeIds(existing.Values));
        var due = e.RegistrationDeadline is { } deadline && deadline <= e.EventDate ? deadline : e.EventDate;
        foreach (var (a, discipline) in accepted)
        {
            // A withdrawn athlete's row is reused; a fee already paid (and not given back) still counts.
            if (!existing.TryGetValue(a.AthleteId, out var r))
            {
                r = new TournamentRoster { TournamentId = e.TournamentId, AthleteId = a.AthleteId };
                db.TournamentRosters.Add(r);
            }
            var keepsFee = r.FeeCharge is { Status: ChargeStatuses.Paid } c && !refunded.Contains(c.ChargeId);
            if (!keepsFee) r.FeeChargeId = EventFees.Raise(db, a.AthleteId, ChargeTypes.Tournament, e.FeeAmount, due, e.Name, e.TournamentId)?.ChargeId;
            r.Discipline = discipline;
            r.Status = RosterStatuses.Listed;
            r.UnpaidAllowedBy = null;
            r.UnpaidReason = null;
            ClearSnapshot(r);
        }
        Audit(db, AuditActions.EventEnlist, nameof(TournamentEvent), e.TournamentId,
            $"\"{e.Name}\": {accepted.Count} athlete(s) listed: {string.Join(", ", accepted.Select(x => x.Athlete.FullName))}");
        var fees = e.FeeAmount > 0 ? $" One unpaid fee of {AppClock.FormatMoney(e.FeeAmount)} was raised per athlete." : "";
        return BulkResult.Done($"{accepted.Count} athlete(s) added to the roster.{fees}", e.TournamentId);
    }

    public OperationResult Update(TournamentFormModel m)
    {
        if (DenyManagerWrite(Features.TournamentRosters, "change a tournament") is { } denied) return denied;
        if (m.TournamentId is not { } id) return OperationResult.Fail("Tournament not found.");
        OperationResult result = OperationResult.Fail("The tournament could not be saved. Please try again.");
        using var db = Databases.Branch();
        InTransaction(db, () =>
        {
            if (LockOpen(db, id, out var e) is { } problem) { result = OperationResult.Fail(problem); return false; }
            var errors = Validate(m, isNew: m.EventDate != e!.EventDate);
            if (errors.Count > 0) { result = OperationResult.Fail(errors); return false; }
            var changes = new List<string>();
            void Change(string what, string before, string after) { if (before != after) changes.Add($"{what} {before} → {after}"); }
            Change("Name", e.Name, CleanRequired(m.Name));
            Change("When", EventFees.When(e.EventDate, e.StartTime), EventFees.When(m.EventDate, m.StartTime));
            Change("Venue", e.Venue ?? "—", Clean(m.Venue) ?? "—");
            Change("Organizer", e.Organizer ?? "—", Clean(m.Organizer) ?? "—");
            Change("Deadline", AppClock.FormatDate(e.RegistrationDeadline), AppClock.FormatDate(m.RegistrationDeadline));
            Change("Fee", AppClock.FormatMoney(e.FeeAmount), AppClock.FormatMoney(m.FeeAmount));

            var entries = LoadEntries(db, id, tracking: true).Where(r => r.Status == RosterStatuses.Listed).ToList();
            var due = m.RegistrationDeadline is { } deadline && deadline <= m.EventDate ? deadline : m.EventDate;
            if (m.FeeAmount != e.FeeAmount
                && EventFees.ChangeFee(db, entries.Select(r => (r.FeeCharge, r.AthleteId, (Action<Guid?>)(c => r.FeeChargeId = c))),
                    ChargeTypes.Tournament, m.FeeAmount, due, CleanRequired(m.Name), e.TournamentId, EventFees.Refunded(db, ChargeIds(entries))) is { } refusedFee)
            {
                result = OperationResult.Fail(refusedFee);
                return false;
            }
            Copy(m, e);
            foreach (var charge in entries.Select(r => r.FeeCharge).Where(c => c is { Status: ChargeStatuses.Unpaid }))
            {
                charge!.DueDate = due;
                charge.Description = EventFees.Describe(ChargeTypes.Tournament, e.Name);
            }
            if (changes.Count > 0) Audit(db, AuditActions.EventUpdate, nameof(TournamentEvent), id, $"\"{e.Name}\": {string.Join("; ", changes)}");
            db.SaveChanges();
            result = OperationResult.Ok();
            return true;
        });
        return result;
    }

    // ------------------------------------------------------------------ one entry

    public OperationResult SetDiscipline(Guid rosterId, string discipline)
    {
        if (DenyManagerWrite(Features.TournamentRosters, "change an entry") is { } denied) return denied;
        if (!Specializations.All.Contains(discipline)) return OperationResult.Fail("Choose Sparring, Poomsae or Both.");
        using var db = Databases.Branch();
        var r = db.TournamentRosters.Include(x => x.Tournament).FirstOrDefault(x => x.RosterId == rosterId);
        if (r is null) return OperationResult.Fail("Entry not found.");
        if (r.Tournament!.Status != TournamentStatuses.Open || r.Status != RosterStatuses.Listed) return OperationResult.Fail("Only a listed entry of an open roster can be changed.");
        r.Discipline = discipline;
        db.SaveChanges();
        return OperationResult.Ok();
    }

    /// <summary>
    /// Takes an athlete off the roster before the event starts and before it is submitted. An unpaid
    /// fee is cancelled; a paid one stays with the club unless an Admin refunds it.
    /// </summary>
    public OperationResult Withdraw(Guid rosterId, string reason, bool refund = false, string? refundMethod = null)
    {
        if (DenyManagerWrite(Features.TournamentRosters, "withdraw an athlete") is { } denied) return denied;
        if (refund && Deny(UserRoles.Admin, "refund a payment") is { } noRefund) return noRefund;
        if (Clean(reason) is not { } why) return OperationResult.Fail("A reason is required to withdraw an athlete.");
        if (InputRules.Reason(why) is { } badReason) return OperationResult.Fail(badReason);
        OperationResult result = OperationResult.Fail("The change could not be saved. Please try again.");
        using var db = Databases.Branch();
        InTransaction(db, () =>
        {
            var tournamentId = db.TournamentRosters.AsNoTracking().Where(r => r.RosterId == rosterId).Select(r => r.TournamentId).FirstOrDefault();
            if (LockOpen(db, tournamentId, out var e) is { } problem) { result = OperationResult.Fail(problem); return false; }
            if (EventRules.HasCommenced(e!.EventDate, e.StartTime, AppClock.ToLocal(AppClock.UtcNow))) { result = OperationResult.Fail("The tournament has started, so entries can't be withdrawn."); return false; }
            var entry = LoadEntries(db, tournamentId, tracking: true).First(r => r.RosterId == rosterId);
            if (entry.Status == RosterStatuses.Withdrawn) { result = OperationResult.Fail("This athlete is already withdrawn."); return false; }
            entry.Status = RosterStatuses.Withdrawn;
            var money = EventFees.VoidIfUnpaid(entry.FeeCharge) ? "unpaid fee cancelled" : entry.FeeCharge is { Status: ChargeStatuses.Paid } ? "fee stays paid" : "no fee";
            if (refund)
            {
                if (RefundService.Add(db, Session, entry.FeeChargeId, RefundKinds.EventWithdrawal, refundMethod, why, out var refundedText) is { } refundProblem)
                {
                    result = OperationResult.Fail(refundProblem);
                    return false;
                }
                money = refundedText;
            }
            Audit(db, AuditActions.EventWithdraw, nameof(TournamentRoster), rosterId, $"{entry.Athlete!.FullName} withdrawn from \"{e.Name}\" ({money}): {why}");
            db.SaveChanges();
            result = OperationResult.Ok();
            return true;
        });
        return result;
    }

    /// <summary>Admin: the athlete joins for free. The unpaid charge becomes Void and the entry shows Waived.</summary>
    public OperationResult Waive(Guid rosterId, string reason)
    {
        if (DenyManagerWrite(Features.TournamentRosters, "waive a fee") is { } denied) return denied;
        if (Deny(UserRoles.Admin, "waive a fee") is { } notAdmin) return notAdmin;
        if (Clean(reason) is not { } why) return OperationResult.Fail("A reason is required to waive a fee.");
        if (InputRules.Reason(why) is { } badReason) return OperationResult.Fail(badReason);
        using var db = Databases.Branch();
        var entry = db.TournamentRosters.Include(r => r.Athlete).Include(r => r.Tournament).Include(r => r.FeeCharge).FirstOrDefault(r => r.RosterId == rosterId);
        if (entry is null) return OperationResult.Fail("Entry not found.");
        if (entry.Tournament!.Status == TournamentStatuses.Cancelled || entry.Status != RosterStatuses.Listed) return OperationResult.Fail("Only a listed entry can have its fee waived.");
        if (!EventFees.VoidIfUnpaid(entry.FeeCharge)) return OperationResult.Fail("Only an unpaid fee can be waived.");
        Audit(db, AuditActions.FeeWaive, nameof(Charge), entry.FeeChargeId!.Value,
            $"{entry.Athlete!.FullName}, \"{entry.Tournament.Name}\", {AppClock.FormatMoney(entry.FeeCharge!.Amount)}: {why}");
        db.SaveChanges();
        return OperationResult.Ok();
    }

    /// <summary>Manager: these unpaid entries may be on the submitted roster (written reason, audited).</summary>
    public BulkResult AllowUnpaid(Guid tournamentId, IReadOnlyList<Guid> rosterIds, string reason)
    {
        if (DenyManagerWrite(Features.TournamentRosters, "allow an unpaid entry") is { } denied) return BulkResult.Fail(denied.Errors);
        if (Clean(reason) is not { } why) return BulkResult.Fail("A reason is required to list an unpaid athlete.");
        if (InputRules.Reason(why) is { } badReason) return BulkResult.Fail(badReason);
        if (why.Length > 500) return BulkResult.Fail("Reason: at most 500 characters.");
        using var db = Databases.Branch();
        var e = db.TournamentEvents.AsNoTracking().FirstOrDefault(x => x.TournamentId == tournamentId);
        if (e is not { Status: TournamentStatuses.Open }) return BulkResult.Fail("This roster is not open.");
        var entries = LoadEntries(db, tournamentId, tracking: true).Where(r => rosterIds.Contains(r.RosterId)).ToList();
        if (entries.Count == 0) return BulkResult.Fail("Pick at least one athlete.");
        var refused = entries.Where(r => r.Status != RosterStatuses.Listed || r.FeeCharge is not { Status: ChargeStatuses.Unpaid })
            .Select(r => (r.RosterId, r.Athlete!.FullName, "owes nothing")).ToList();
        if (refused.Count > 0) return BulkResult.Refuse(refused, "Nothing was saved:");
        foreach (var r in entries)
        {
            r.UnpaidAllowedBy = Session.UserId;
            r.UnpaidReason = why;
        }
        Audit(db, AuditActions.UnpaidAllowed, nameof(TournamentEvent), tournamentId,
            $"\"{e.Name}\": {string.Join(", ", entries.Select(r => r.Athlete!.FullName))} may be listed unpaid: {why}");
        db.SaveChanges();
        return BulkResult.Done($"{entries.Count} athlete(s) may be listed without payment.", tournamentId);
    }

    // ------------------------------------------------------------------ submitting

    /// <summary>
    /// Submits the official roster: every listed entry needs a complete division and a settled fee
    /// (or a Manager's reason). Writes the snapshot, so later birthdays, weigh-ins or promotions
    /// never change what was submitted, and locks editing.
    /// </summary>
    public BulkResult Submit(Guid tournamentId)
    {
        if (DenyManagerWrite(Features.TournamentRosters, "submit a roster") is { } denied) return BulkResult.Fail(denied.Errors);
        var lookups = LoadLookups();
        BulkResult outcome = BulkResult.Fail("The roster could not be submitted. Please try again.");
        using var db = Databases.Branch();
        InTransaction(db, () =>
        {
            if (LockOpen(db, tournamentId, out var e) is { } problem) { outcome = BulkResult.Fail(problem); return false; }
            if (e!.EventDate < AppClock.Today) { outcome = BulkResult.Fail("The event date has passed, so its roster can't be submitted."); return false; }
            var entries = LoadEntries(db, tournamentId, tracking: true).Where(r => r.Status == RosterStatuses.Listed).ToList();
            if (entries.Count == 0) { outcome = BulkResult.Fail("Add at least one athlete before submitting."); return false; }
            var refused = new List<(Guid, string, string)>();
            var divisions = new Dictionary<Guid, Division>();
            var left = MembershipLedger.Cancelled(db, lookups, entries.Select(r => r.AthleteId).ToList());
            foreach (var r in entries)
            {
                var d = Derive(r.Athlete!, r.Discipline, e.EventDate, lookups);
                divisions[r.RosterId] = d;
                var problems = d.Problems.ToList();
                if (MembershipLedger.EventBlock(r.Athlete!, left) is { } block) problems.Add(block);
                if (r.FeeCharge is { Status: ChargeStatuses.Unpaid } c && r.UnpaidAllowedBy is null) problems.Add($"fee of {AppClock.FormatMoney(c.Amount)} unpaid");
                if (problems.Count > 0) refused.Add((r.RosterId, r.Athlete!.FullName, string.Join("; ", problems)));
            }
            if (refused.Count > 0) { outcome = BulkResult.Refuse(refused, "The roster was not submitted. Please check these entries:"); return false; }
            foreach (var r in entries)
            {
                var (a, d) = (r.Athlete!, divisions[r.RosterId]);
                r.AgeAtEvent = d.Age;
                r.WeightKg = a.WeightKg;
                r.Gender = a.Gender;
                r.AgeCategoryName = d.AgeCategory;
                r.WeightCategoryName = d.WeightClass;
                r.BeltRankName = lookups.BeltRankName(a.BeltRankId);
                r.CompetitionLevel = d.Level;
                r.DivisionText = d.Text;
            }
            e.Status = TournamentStatuses.Submitted;
            e.SubmittedBy = Session.UserId;
            e.SubmittedAt = AppClock.UtcNow;
            Audit(db, AuditActions.RosterSubmit, nameof(TournamentEvent), tournamentId, $"\"{e.Name}\": {entries.Count} entr{(entries.Count == 1 ? "y" : "ies")} submitted");
            db.SaveChanges();
            outcome = BulkResult.Done($"Roster submitted with {entries.Count} entr{(entries.Count == 1 ? "y" : "ies")}. Export it for the organizer.", tournamentId);
            return true;
        });
        return outcome;
    }

    /// <summary>Admin: opens a submitted roster again (before the event starts); the snapshot is cleared and rewritten on the next submit.</summary>
    public OperationResult Reopen(Guid tournamentId, string reason)
    {
        if (DenyManagerWrite(Features.TournamentRosters, "reopen a roster") is { } denied) return denied;
        if (Deny(UserRoles.Admin, "reopen a submitted roster") is { } notAdmin) return notAdmin;
        if (Clean(reason) is not { } why) return OperationResult.Fail("A reason is required to reopen a roster.");
        if (InputRules.Reason(why) is { } badReason) return OperationResult.Fail(badReason);
        using var db = Databases.Branch();
        var e = db.TournamentEvents.FirstOrDefault(x => x.TournamentId == tournamentId);
        if (e is null) return OperationResult.Fail("Tournament not found.");
        if (e.Status != TournamentStatuses.Submitted) return OperationResult.Fail("Only a submitted roster can be reopened.");
        if (EventRules.HasCommenced(e.EventDate, e.StartTime, AppClock.ToLocal(AppClock.UtcNow))) return OperationResult.Fail("The tournament has started, so its roster can't be reopened.");
        foreach (var r in db.TournamentRosters.Where(r => r.TournamentId == tournamentId).ToList()) ClearSnapshot(r);
        e.Status = TournamentStatuses.Open;
        e.SubmittedBy = null;
        e.SubmittedAt = null;
        Audit(db, AuditActions.RosterReopen, nameof(TournamentEvent), tournamentId, $"\"{e.Name}\": {why}");
        db.SaveChanges();
        return OperationResult.Ok();
    }

    /// <summary>Cancels the tournament: unpaid fees are cancelled; paid ones are listed for an Admin to refund.</summary>
    public BulkResult Cancel(Guid tournamentId, string reason)
    {
        if (DenyManagerWrite(Features.TournamentRosters, "cancel a tournament") is { } denied) return BulkResult.Fail(denied.Errors);
        if (Clean(reason) is not { } why) return BulkResult.Fail("A reason is required to cancel a tournament.");
        if (InputRules.Reason(why) is { } badReason) return BulkResult.Fail(badReason);
        BulkResult outcome = BulkResult.Fail("The tournament could not be cancelled. Please try again.");
        using var db = Databases.Branch();
        InTransaction(db, () =>
        {
            Lock(db, tournamentId);
            var e = db.TournamentEvents.FirstOrDefault(x => x.TournamentId == tournamentId);
            if (e is null or { Status: TournamentStatuses.Cancelled }) { outcome = BulkResult.Fail(e is null ? "Tournament not found." : "This tournament was already cancelled."); return false; }
            if (EventFees.TooLateToCancel(e.EventDate, "tournament") is { } tooLate) { outcome = BulkResult.Fail(tooLate); return false; }
            if (EventRules.HasCommenced(e.EventDate, e.StartTime, AppClock.ToLocal(AppClock.UtcNow))
                && Deny(UserRoles.Admin, "cancel a tournament after its start time (it did not take place)") is { } late)
            {
                outcome = BulkResult.Fail(late.Errors);
                return false;
            }
            var entries = LoadEntries(db, tournamentId, tracking: true).Where(r => r.Status == RosterStatuses.Listed).ToList();
            var cancelledFees = entries.Count(r => EventFees.VoidIfUnpaid(r.FeeCharge));
            var paid = entries.Count(r => r.FeeCharge is { Status: ChargeStatuses.Paid });
            e.Status = TournamentStatuses.Cancelled;
            e.CancelledBy = Session.UserId;
            e.CancelReason = why.Length > 500 ? why[..500] : why;
            Audit(db, AuditActions.EventCancel, nameof(TournamentEvent), tournamentId,
                $"\"{e.Name}\" cancelled ({cancelledFees} unpaid fee(s) cancelled, {paid} paid): {why}");
            db.SaveChanges();
            outcome = BulkResult.Done($"Tournament cancelled. {cancelledFees} unpaid fee(s) cancelled." +
                                      (paid > 0 ? $" {paid} athlete(s) already paid: an Admin can refund them from this screen." : ""), tournamentId);
            return true;
        });
        return outcome;
    }

    /// <summary>
    /// The roster as printed. Official copies carry no phone numbers, addresses or payment status
    /// (many athletes are minors); <paramref name="internalCopy"/> adds the payment column for staff.
    /// </summary>
    public OperationResult<RosterDocument> Document(Guid tournamentId, bool internalCopy = false)
    {
        var detail = Get(tournamentId);
        if (!detail.Succeeded) return OperationResult<RosterDocument>.Fail(detail.Errors);
        var d = detail.Value!;
        var listed = d.Entries.Where(r => r.IsActive).OrderBy(r => r.Division).ThenBy(r => r.Athlete).ToList();
        if (listed.Count == 0) return OperationResult<RosterDocument>.Fail("This roster has no entries to export.");
        var number = 0;
        return OperationResult<RosterDocument>.Ok(new RosterDocument
        {
            Club = Session.CompanyName, Branch = Session.BranchName, Event = d.Form.Name, Date = d.When, Venue = d.Form.Venue ?? "", Organizer = d.Form.Organizer ?? "",
            PreparedBy = Session.FullName, PreparedOn = AppClock.FormatDateTime(AppClock.UtcNow),
            IsSubmitted = d.IsSubmitted, SubmittedText = d.Outcome, Internal = internalCopy,
            Rows = listed.Select(r => new RosterDocumentRow(++number, r.Athlete, r.Birthdate, r.Age, r.Gender, r.Belt, r.Level,
                r.WeightKg, r.Discipline == Specializations.Poomsae ? "" : r.WeightClass, r.Discipline, r.Division,
                internalCopy ? r.Payment : "")).ToList(),
            FileName = EventFees.SafeFileName($"{Session.CompanyName}-{d.Form.Name}-Roster-{d.Form.EventDate:yyyyMMdd}{(internalCopy ? "-INTERNAL" : "")}")
        });
    }

    // ------------------------------------------------------------------ helpers

    private static List<TournamentRoster> LoadEntries(BranchDbContext db, Guid tournamentId, bool tracking)
    {
        var query = db.TournamentRosters.Include(r => r.Athlete).Include(r => r.FeeCharge).Where(r => r.TournamentId == tournamentId);
        return (tracking ? query : query.AsNoTracking()).ToList();
    }

    private static List<Guid> ChargeIds(IEnumerable<TournamentRoster> entries) =>
        entries.Where(r => r.FeeChargeId is not null).Select(r => r.FeeChargeId!.Value).ToList();

    private static Division Derive(Athlete a, string discipline, DateOnly eventDate, TenantLookups lookups)
    {
        var belt = lookups.BeltRanks.FirstOrDefault(b => b.BeltRankId == a.BeltRankId);
        return DivisionRules.Derive(a.Birthdate, a.Gender, a.WeightKg, discipline, eventDate, belt?.Name, belt?.CompetitionLevel, lookups.AgeCategories, lookups.WeightCategories);
    }

    /// <summary>After submission: exactly what was submitted. Before: derived now.</summary>
    private static Division DivisionOf(TournamentRoster r, TournamentEvent e, TenantLookups lookups) =>
        r.DivisionText is { } text
            ? new Division(r.AgeAtEvent ?? 0, r.AgeCategoryName, r.WeightCategoryName, r.CompetitionLevel, text, [])
            : Derive(r.Athlete!, r.Discipline, e.EventDate, lookups);

    private static void ClearSnapshot(TournamentRoster r)
    {
        r.AgeAtEvent = null;
        r.WeightKg = null;
        r.Gender = r.AgeCategoryName = r.WeightCategoryName = r.BeltRankName = r.CompetitionLevel = r.DivisionText = null;
    }

    private static void Lock(BranchDbContext db, Guid tournamentId) =>
        db.Database.ExecuteSqlRaw("SELECT COUNT(*) FROM TournamentEvents WITH (UPDLOCK, HOLDLOCK) WHERE TournamentId = {0}", tournamentId);

    /// <summary>Locks the tournament row until commit and checks it is open. Returns the problem, if any.</summary>
    private static string? LockOpen(BranchDbContext db, Guid tournamentId, out TournamentEvent? e)
    {
        Lock(db, tournamentId);
        e = db.TournamentEvents.FirstOrDefault(x => x.TournamentId == tournamentId);
        return e switch
        {
            null => "Tournament not found.",
            { Status: TournamentStatuses.Submitted } => "This roster was already submitted, so it is locked. An Admin can reopen it.",
            { Status: TournamentStatuses.Cancelled } => "This tournament was cancelled.",
            _ => null
        };
    }

    private static List<string> Validate(TournamentFormModel m, bool isNew)
    {
        var errors = new List<string>();
        var name = CleanRequired(m.Name);
        errors.AddIf(InputRules.Title(name, "Name", 150));
        if (m.EventDate == default) errors.Add("Date is required.");
        else if (isNew && m.EventDate < AppClock.Today) errors.Add("The event date can't be in the past.");
        if (m.RegistrationDeadline > m.EventDate) errors.Add("Registration deadline: on or before the event date.");
        else if (isNew && m.RegistrationDeadline < AppClock.Today) errors.Add("Registration deadline can't be in the past.");
        if (m.FeeAmount < 0 || m.FeeAmount > MaxFee) errors.Add("Fee: ₱0 (free) to ₱1,000,000.");
        errors.AddIf(InputRules.Address(m.Venue, "Venue", 200));
        errors.AddIf(InputRules.Title(m.Organizer, "Organizer", 200, required: false));
        errors.AddIf(InputRules.Text(m.Notes, "Notes", 1000));
        return errors;
    }

    private static void Copy(TournamentFormModel m, TournamentEvent e)
    {
        e.Name = CleanRequired(m.Name);
        e.EventDate = m.EventDate;
        e.StartTime = m.StartTime;
        e.Venue = Clean(m.Venue);
        e.Organizer = Clean(m.Organizer);
        e.RegistrationDeadline = m.RegistrationDeadline;
        e.FeeAmount = Math.Round(m.FeeAmount, 2);
        e.Notes = Clean(m.Notes);
    }

    private static TournamentFormModel ToForm(TournamentEvent e) => new()
    {
        TournamentId = e.TournamentId, Name = e.Name, EventDate = e.EventDate, StartTime = e.StartTime, Venue = e.Venue, Organizer = e.Organizer,
        RegistrationDeadline = e.RegistrationDeadline, FeeAmount = e.FeeAmount, Notes = e.Notes
    };
}
