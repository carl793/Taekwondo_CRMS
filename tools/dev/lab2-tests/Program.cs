// Lab 2 (Standard tier) service tests on THROWAWAY databases (NTA_T_L2_*) on LocalDB, or on the server
// named in NTA_TEST_SERVER. Needs no admin rights and never touches tenant data. Everything goes
// through the services, with the shared clock frozen to move through time. The email part starts the
// real NTA.API (built in Debug) on port 5098 in FILE mode: no test ever uses SMTP.
using System.Diagnostics;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using NTA.APPLICATION.Cloud;
using NTA.APPLICATION.Common;
using NTA.APPLICATION.Licensing;
using NTA.APPLICATION.Models;
using NTA.APPLICATION.Provider;
using NTA.APPLICATION.Seeding;
using NTA.APPLICATION.Services;
using NTA.APPLICATION.Sync;
using NTA.DOMAIN.Common;
using NTA.DOMAIN.Entities.Branch;
using NTA.DOMAIN.Entities.Club;
using NTA.DOMAIN.Licensing;
using NTA.DOMAIN.Services;
using NTA.INFRASTRUCTURE.data;

var Server = Environment.GetEnvironmentVariable("NTA_TEST_SERVER") is { Length: > 0 } testServer ? testServer : @"(localdb)\MSSQLLocalDB";
string Cs(string db) => $"Server={Server};Database={db};Integrated Security=true;TrustServerCertificate=true;Connect Timeout=90;Command Timeout=300";
string[] names = ["NTA_T_L2_Main", "NTA_T_L2_Old", "NTA_T_L2_MasterLocal", "NTA_T_L2_MasterCloud", "NTA_T_L2_Cloud", "NTA_T_L2_Branch", "NTA_T_L2_Insights", "NTA_T_L2_QA"];
void Drop()
{
    using var c = new SqlConnection(Cs("master"));
    c.Open();
    foreach (var d in names)
        new SqlCommand($"IF DB_ID('{d}') IS NOT NULL BEGIN ALTER DATABASE [{d}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{d}]; END", c).ExecuteNonQuery();
}
int pass = 0, fail = 0;
void Check(bool ok, string what)
{
    if (ok) pass++; else fail++;
    Console.WriteLine($"  [{(ok ? "PASS" : "FAIL")}] {what}");
}
void Section(string s) => Console.WriteLine(s);

Drop();
Process? api = null;
var mailFolder = Path.Combine(Path.GetTempPath(), "nta-l2-mail-" + Guid.NewGuid().ToString("N")[..8]);
try
{
    // ------------------------------------------------------------------ set-up
    var dbs = new CrmsDatabases(Cs("NTA_T_L2_Main"));
    dbs.Migrate();
    var branch = Guid.NewGuid();
    dbs.UseIdentity(new BranchIdentity(branch, true));
    ClubCatalogSeeder.Seed(dbs, "Main Branch", "Probe#1234");
    Guid adminId, managerId, deskId;
    using (var db = dbs.Branch())
    {
        adminId = db.Users.First(u => u.Role == UserRoles.Admin).UserId;
        managerId = db.Users.First(u => u.Role == UserRoles.Manager).UserId;
        deskId = db.Users.First(u => u.Role == UserRoles.DeskStaff).UserId;
    }
    LicenceSnapshot Snap(string t, DateOnly? end = null) => new(t, end, false, Features.DefaultCodesFor(t).ToHashSet(), Features.DefaultCodesFor("Basic").ToHashSet());
    UserSession As(Guid id, string role, string tier = "Standard", DateOnly? end = null) => new(id, role + " User", role, branch, "Main Branch", true, "Probe Club", Snap(tier, end));
    var admin = As(adminId, UserRoles.Admin);
    var manager = As(managerId, UserRoles.Manager);
    var desk = As(deskId, UserRoles.DeskStaff);
    var basicAdmin = As(adminId, UserRoles.Admin, "Basic");
    var lapsedAdmin = As(adminId, UserRoles.Admin, "Standard", Clock.Today.AddDays(-60));
    var today = Clock.Today;
    var lk = new AthleteService(dbs, admin).LoadLookups();
    var monthly = (Guid)lk.MembershipPlanOptions()[0].Value!;
    DateTime At(DateOnly d, int hour = 17) => AppClock.ToUtc(d.ToDateTime(new TimeOnly(hour, 0)));

    Guid Register(string first, string last, int age = 20, string gender = "Male", decimal kg = 60, string spec = "Sparring", DateOnly? on = null, string? email = null, int months = 12)
    {
        using var _ = Clock.Freeze(At(on ?? today.AddDays(-60), 9));
        var svc = new AthleteService(dbs, admin);
        var m = svc.NewAthlete(svc.LoadLookups());
        m.FirstName = first; m.LastName = last; m.Birthdate = AppClock.Today.AddYears(-age).AddDays(-40); m.Gender = gender; m.WeightKg = kg; m.Specialization = spec;
        m.EmergencyContact = "Mom 0917 123 4567"; m.GuardianName = age < 18 ? "Mrs " + last : null; m.GuardianContactNumber = age < 18 ? "0917 123 4567" : null;
        m.Email = email; m.EmailOptIn = email is not null;
        m.MembershipPlanId = (Guid)svc.LoadLookups().MembershipPlanOptions()[months == 12 ? 3 : months == 3 ? 1 : 0].Value!;
        m.PaymentMethod = PaymentMethods.Cash; m.PaymentDate = AppClock.Today; m.AmountTendered = AthleteService.Derive(m, svc.LoadLookups()).AmountDue;
        var r = svc.Register(m);
        if (!r.Succeeded) throw new Exception(r.ErrorText);
        return r.Value;
    }
    void Train(Guid id, int sessions, DateOnly? last = null)
    {
        var end = last ?? today.AddDays(-1);
        for (var i = sessions - 1; i >= 0; i--)
            using (Clock.Freeze(At(end.AddDays(-i))))
            {
                var r = new AttendanceService(dbs, desk).CheckIn(id);
                if (!r.Succeeded || !r.Value!.IsAllowed) throw new Exception("check-in: " + r.ErrorText + r.Value?.DenialReason);
            }
    }
    Athlete Get(Guid id) { using var db = dbs.Branch(); return db.Athletes.AsNoTracking().Single(a => a.AthleteId == id); }
    BeltRank Belt(string name) { using var db = dbs.Branch(); return db.BeltRanks.AsNoTracking().Single(b => b.Name == name); }

    // ------------------------------------------------------------------ rules
    Section("1. Pure rules");
    var noon = today.ToDateTime(new TimeOnly(12, 0));
    Check(!EventRules.HasCommenced(today.AddDays(1), null, noon) && EventRules.HasCommenced(today.AddDays(-1), null, noon), "tomorrow's event has not started, yesterday's has");
    Check(EventRules.HasCommenced(today, null, noon) && !EventRules.HasCommenced(today, new TimeOnly(13, 0), noon) && EventRules.HasCommenced(today, new TimeOnly(12, 0), noon), "today's event starts at its start time (or with the day)");
    Check(EventRules.IsRefundable(true, today.AddDays(-5), null, noon), "a cancelled event stays refundable after its date");
    Check(RefundRules.MembershipMaximum(1200, today.AddDays(5), today.AddDays(35), today) == 1200, "a period not started: full refund");
    Check(RefundRules.MembershipMaximum(1200, today.AddDays(-10), today.AddDays(20), today) == 760m, "a running period: unused days only (19 of 30, today counts as used)");
    Check(RefundRules.MembershipMaximum(1200, today.AddDays(-30), today, today) == 0 && RefundRules.MembershipMaximum(1200, today.AddDays(-29), today.AddDays(1), today) == 0, "a finished period, and a last day: nothing");
    var gapBelts = new List<BeltRank> { new() { Name = "A", SortOrder = 1 }, new() { Name = "C", SortOrder = 7 }, new() { Name = "B", SortOrder = 4 } };
    Check(AthleteRules.NextBelt(gapBelts[0], gapBelts)!.Name == "B" && AthleteRules.NextBelt(gapBelts[1], gapBelts) is null, "next belt = smallest higher order, across gaps; none above the top");
    var division = DivisionRules.Derive(new DateOnly(today.Year - 20, 1, 1), "Female", 53m, "Sparring", today, "Brown", "Advanced", lk_Ages(), lk_Weights());
    Check(division.Text == "Adults Women's Advanced - Bantam" && division.IsComplete, "division text: " + division.Text);
    var eve = new DateOnly(today.Year - 18, today.Month, today.Day).AddDays(1);
    Check(DivisionRules.Derive(eve, "Male", 53m, "Sparring", today, "White", "Novice", lk_Ages(), lk_Weights()).Text.StartsWith("Teens Boys'")
          && DivisionRules.Derive(eve, "Male", 53m, "Sparring", today.AddDays(1), "White", "Novice", lk_Ages(), lk_Weights()).Text.StartsWith("Adults Men's"), "age is taken on the event date: a birthday in between changes the class");
    Check(DivisionRules.Derive(new DateOnly(today.Year - 20, 1, 1), "Male", 53m, "Poomsae", today, "Blue", "Intermediate", lk_Ages(), lk_Weights()).Text == "Adults Men's Intermediate", "a Poomsae-only entry has no weight class");
    var incomplete = DivisionRules.Derive(new DateOnly(today.Year - 2, 1, 1), "Male", 53m, "Sparring", today, "White", null, lk_Ages(), []);
    Check(incomplete.Problems.Count == 3, "missing age class, level and weight class are all listed: " + string.Join("; ", incomplete.Problems));
    List<AgeCategory> lk_Ages() { using var db = dbs.Branch(); return db.AgeCategories.AsNoTracking().ToList(); }
    List<WeightCategory> lk_Weights() { using var db = dbs.Branch(); return db.WeightCategories.AsNoTracking().ToList(); }
    Check(StockRules.Signed("Discard", 3) == -3 && StockRules.Signed("In", 3) == 3 && StockRules.Signed("Correction", -2) == -2, "stock movement signs");

    // ------------------------------------------------------------------ catalog additions
    Section("2. Catalog: competition levels, gendered weight classes, at-risk rules");
    Check(Belt("White").CompetitionLevel == "Novice" && Belt("Blue").CompetitionLevel == "Intermediate" && Belt("Black").CompetitionLevel == "Advanced", "seeded belts have their levels");
    var catalog = new CatalogService(dbs, admin);
    var red = catalog.Get(CatalogKinds.BeltRanks, Belt("Red").BeltRankId).Value!;
    red.Code = null;
    Check(catalog.Save(red).Succeeded && Belt("Red").CompetitionLevel is null, "a level can be cleared");
    red.Code = "Expert";
    Check(!catalog.Save(red).Succeeded, "an unknown level is refused");
    red.Code = CompetitionLevels.Advanced;
    Check(catalog.Save(red).Succeeded, "and set again");
    var fly = catalog.Get(CatalogKinds.WeightCategories, catalog.List(CatalogKinds.WeightCategories).Single(w => w.Name == "Fly").Id).Value!;
    fly.Code = Genders.Male;
    Check(catalog.Save(fly).Succeeded, "a weight class can be for men only");
    var flyWomen = catalog.Save(new CatalogItemModel { Kind = CatalogKinds.WeightCategories, Name = "Fly", Amount = 46, Amount2 = 50, Code = Genders.Female });
    Check(flyWomen.Succeeded, "the same name and range may exist for women " + flyWomen.ErrorText);
    Check(!catalog.Save(new CatalogItemModel { Kind = CatalogKinds.WeightCategories, Name = "Any", Amount = 47, Amount2 = 48 }).Succeeded, "a shared class may not overlap a gendered one");
    Check(!catalog.Save(new CatalogItemModel { Kind = CatalogKinds.WeightCategories, Name = "Fly", Amount = 900, Amount2 = 901, Code = Genders.Female }).Succeeded, "the same name twice for one gender is refused");
    Check(catalog.Kinds.Contains(CatalogKinds.RiskRules) && !new CatalogService(dbs, basicAdmin).Kinds.Contains(CatalogKinds.RiskRules), "at-risk rules are listed from Standard only");
    var rules = catalog.List(CatalogKinds.RiskRules);
    Check(rules.Count == 5 && rules.Count(r => r.IsActive) == 3 && rules[0].Detail1.StartsWith("No check-in for 7 days") && rules[3].Detail1.Contains("below 50%") && !rules[3].IsActive && rules[4].Detail1.Contains("90 days"),
          "4 rules + the stop limit (90 days); absence, not-renewed and the limit on by default, the attendance drop (Lab 2 revision) off: " + string.Join(" | ", rules.Select(r => r.Detail1)));
    var absenceRule = catalog.Get(CatalogKinds.RiskRules, rules[0].Id).Value!;
    absenceRule.Number1 = 200;
    Check(!catalog.Save(absenceRule).Succeeded, "more than 180 days refused");
    absenceRule.Number1 = 10;
    Check(catalog.Save(absenceRule).Succeeded && catalog.List(CatalogKinds.RiskRules)[0].Detail1.Contains("10 days"), "the trigger value can be edited");
    absenceRule.Number1 = 7;
    catalog.Save(absenceRule);
    Check(!new CatalogService(dbs, basicAdmin).Save(absenceRule).Succeeded && !catalog.Save(new CatalogItemModel { Kind = CatalogKinds.RiskRules, Name = "X", Number1 = 3 }).Succeeded, "Basic can't edit them; rules can't be added");
    Check(new CatalogService(dbs, basicAdmin).List(CatalogKinds.BeltRanks)[0].Detail1 == "#1 in order", "Basic: belts show no level or sessions");
    var basicRed = new CatalogService(dbs, basicAdmin).Get(CatalogKinds.BeltRanks, Belt("Red").BeltRankId).Value!;
    basicRed.Code = null; basicRed.Number2 = null;
    Check(new CatalogService(dbs, basicAdmin).Save(basicRed).Succeeded && Belt("Red") is { CompetitionLevel: "Advanced", RequiredSessions: 40 }, "a Basic edit keeps the level and sessions it can't see");

    // ------------------------------------------------------------------ athletes
    Section("3. Athletes and sessions");
    var eligible = new List<Guid>();
    for (var i = 0; i < 12; i++)
    {
        var id = Register($"Ready{(char)('A' + i)}", "Athlete", 20, i % 2 == 0 ? "Male" : "Female", 52 + i, email: i < 6 ? $"ready{i}@example.com" : null);
        Train(id, i == 0 ? 26 : 20);
        eligible.Add(id);
    }
    var almost = Register("Almost", "There");
    Train(almost, 12);
    var fresh = Register("Fresh", "Start");
    var expired = Register("Expired", "Member", on: today.AddDays(-40), months: 1);
    var kid = Register("Kid", "Minor", 9, "Female", 28, email: "kid@example.com");
    var tests = new PromotionTestService(dbs, manager);
    var candidates = tests.Candidates(null, false);
    Check(candidates.Count == 12 && candidates.All(c => c.IsEligible && c.NextBelt == "Yellow"), $"{candidates.Count} athletes have enough sessions");
    Check(candidates.Single(c => c.AthleteId == eligible[0]).Sessions == "20/20", "display is capped: 26 sessions show 20/20");
    var everyone = tests.Candidates(null, true);
    Check(everyone.Single(c => c.AthleteId == expired).Blocked!.Contains("renew") && everyone.Single(c => c.AthleteId == almost).Note.Contains("needs a reason"), "everyone else: blocked, or needs a reason");
    Check(new PromotionTestService(dbs, desk).Candidates(null, true).Count == 0 && !new PromotionTestService(dbs, desk).CanView, "Desk Staff see nothing");
    Check(new PromotionTestService(dbs, basicAdmin).List().Count == 0, "Basic sees nothing");
    using (var db = dbs.Branch())
    {
        // A let-in by approved override counts; a denied entry doesn't; two on one day count once.
        db.AttendanceRecords.Add(new AttendanceRecord { AthleteId = fresh, CheckInDateTime = At(today.AddDays(-3)), Status = "Denied", DenialReason = "ExpiredMembership", RecordedBy = deskId, OverrideStatus = "Approved", OverrideBy = adminId, OverrideReason = "ok" });
        db.AttendanceRecords.Add(new AttendanceRecord { AthleteId = fresh, CheckInDateTime = At(today.AddDays(-2)), Status = "Denied", DenialReason = "ExpiredMembership", RecordedBy = deskId });
        db.AttendanceRecords.Add(new AttendanceRecord { AthleteId = fresh, CheckInDateTime = At(today.AddDays(-3), 19), Status = "Allowed", RecordedBy = deskId });
        db.SaveChanges();
    }
    Check(everyoneAgain(fresh).StartsWith("1/"), "sessions: let in by override counts once a day, denied doesn't (" + everyoneAgain(fresh) + ")");
    string everyoneAgain(Guid id) => tests.Candidates(null, true).Single(c => c.AthleteId == id).Sessions;

    // ------------------------------------------------------------------ promotion tests
    Section("4. Promotion tests: enlist many");
    PromotionTestFormModel TestForm(string name, DateOnly date, decimal fee = 850) => new() { Name = name, EventDate = date, StartTime = new TimeOnly(9, 0), Venue = "Club gym", FeeAmount = fee };
    int Rows(Func<BranchDbContext, int> q) { using var db = dbs.Branch(); return q(db); }
    var noReason = tests.Create(TestForm("Bad", today.AddDays(7)), [.. eligible.Select(id => new PromotionPick(id)), new PromotionPick(almost)]);
    Check(!noReason.Succeeded && noReason.Problems.ContainsKey(almost) && Rows(d => d.PromotionTestEvents.Count()) == 0 && Rows(d => d.Charges.Count(c => c.ChargeType == "PromotionTest")) == 0,
        "one athlete without enough sessions and no reason: nothing saved, named: " + noReason.Problems.GetValueOrDefault(almost));
    Check(!tests.Create(TestForm("Bad", today.AddDays(7)), [new PromotionPick(expired, "please")]).Succeeded, "an expired membership can't be enlisted, even with a reason");
    Check(!tests.Create(TestForm("Past", today.AddDays(-1)), [new PromotionPick(eligible[0])]).Succeeded, "a date in the past is refused");
    Check(!new PromotionTestService(dbs, desk).Create(TestForm("Desk", today.AddDays(7)), [new PromotionPick(eligible[0])]).Succeeded
          && !new PromotionTestService(dbs, basicAdmin).Create(TestForm("Basic", today.AddDays(7)), [new PromotionPick(eligible[0])]).Succeeded
          && !new PromotionTestService(dbs, lapsedAdmin).Create(TestForm("Lapsed", today.AddDays(7)), [new PromotionPick(eligible[0])]).Succeeded, "Desk Staff, Basic and a lapsed club can't create tests");
    var created = tests.Create(TestForm("November test", today.AddDays(7)), eligible.Select(id => new PromotionPick(id)).ToList());
    Check(created.Succeeded && Rows(d => d.PromotionTestParticipants.Count()) == 12 && Rows(d => d.Charges.Count(c => c.ChargeType == "PromotionTest" && c.Status == "Unpaid" && c.Amount == 850 && c.Description == "Promotion test: November test")) == 12,
        "12 athletes in one save: 12 participants and 12 linked unpaid fees. " + created.Message + created.ErrorText);
    var testId = created.Id;
    Check(!tests.AddParticipants(testId, [new PromotionPick(eligible[3])]).Succeeded, "the same athlete can't be added twice");
    Check(!tests.Create(TestForm("Other", today.AddDays(9)), [new PromotionPick(eligible[3])]).Succeeded, "nor be in two open tests");
    var withReason = tests.AddParticipants(testId, [new PromotionPick(almost, "Trained abroad, coach vouches")]);
    Check(withReason.Succeeded && tests.Get(testId).Value!.Participants.Single(p => p.AthleteId == almost).Note.Contains("Exception"), "a Manager adds one more with a reason " + withReason.ErrorText);
    Check(new PromotionTestService(dbs, lapsedAdmin).Get(testId).Succeeded && new PromotionTestService(dbs, lapsedAdmin).CanView && !new PromotionTestService(dbs, lapsedAdmin).CanWrite, "a lapsed Standard club sees it read-only");
    Check(tests.Candidates(null, false).Count == 0, "enlisted athletes are no longer offered");
    var belt = catalog.Get(CatalogKinds.BeltRanks, Belt("Yellow").BeltRankId).Value!;
    belt.Number1 = 50;
    Check(!catalog.Save(belt).Succeeded, "the catalog can't move a belt an open test uses");

    Section("5. Event fees: one charge per entry is the only payment truth");
    var payments = new PaymentService(dbs, desk);
    var p0 = tests.Get(testId).Value!.Participants.First(p => p.AthleteId == eligible[0]);
    Check(p0.Payment == "Unpaid" && p0.IsOwed, "before paying: Unpaid");
    var rowInPayments = payments.List(new ChargeFilter()).Single(c => c.ChargeId == p0.FeeChargeId);
    Check(rowInPayments.Description == "Promotion test: November test" && rowInPayments.IsOpen, "Payments shows the fee with the event's name");
    var pay = payments.RecordPayment(new PaymentFormModel { AthleteId = eligible[0], ExistingChargeId = p0.FeeChargeId, PaymentMethod = "Cash", AmountTendered = 1000, PaymentDate = today });
    Check(pay.Succeeded && tests.Get(testId).Value!.Participants.First(p => p.AthleteId == eligible[0]).Payment == "Paid", "paid in Payments: the event shows Paid by itself");
    var paidRow = new PaymentService(dbs, admin).List(new ChargeFilter()).Single(c => c.ChargeId == p0.FeeChargeId);
    Check(new PaymentService(dbs, admin).VoidPayment(paidRow.PaymentId!.Value, "typo").Succeeded && tests.Get(testId).Value!.Participants.First(p => p.AthleteId == eligible[0]).Payment == "Unpaid", "payment voided: Unpaid again");
    Check(!new PaymentService(dbs, admin).VoidCharge(p0.FeeChargeId!.Value, "Entered by mistake").Succeeded, "a fee of an active entry can't be voided in Payments");
    Check(!payments.ChargeableTypes().Contains("PromotionTest") && !payments.RecordPayment(new PaymentFormModel { AthleteId = fresh, NewChargeType = "Tournament", NewChargeAmount = 500, PaymentMethod = "Cash", AmountTendered = 500, PaymentDate = today }).Succeeded,
        "event fees can't be raised by hand any more");
    var five = tests.Get(testId).Value!.Participants.Where(p => p.IsOwed).Take(5).ToList();
    var ids5 = five.Select(p => p.FeeChargeId!.Value).ToList();
    Check(!payments.CollectFees(new CollectFeesModel { ChargeIds = ids5, PaymentMethod = "Cash", PaymentDate = today, AmountTendered = 4249 }).Succeeded && Rows(d => d.Payments.Count(p => p.BatchId != null)) == 0, "bulk collect: short by a peso, nothing saved");
    var revenueBefore = new RevenueService(dbs, admin).Get(new RevenueFilter()).Collected;
    var batch = payments.CollectFees(new CollectFeesModel { ChargeIds = ids5, PaymentMethod = "Cash", PaymentDate = today, AmountTendered = 5000 });
    using (var db = dbs.Branch())
    {
        var made = db.Payments.Where(p => p.BatchId == batch.Value!.BatchId).ToList();
        Check(batch.Succeeded && made.Count == 5 && made.All(p => p.AmountTendered - p.ChangeGiven == p.AmountDue) && made.Sum(p => p.ChangeGiven) == 750 && batch.Value!.Change == 750,
            "bulk collect 5 with change: 5 payments, tendered − change = due on each " + batch.ErrorText);
        Check(db.AuditLogs.Count(a => a.ActionType == "PaymentRecord" && a.Details!.Contains("collected together")) == 5, "one audit entry per payment");
    }
    Check(new RevenueService(dbs, admin).Get(new RevenueFilter()).Collected == revenueBefore + 4250, "revenue rises by exactly the total");
    // two desks collect overlapping lists at the same moment
    var owed = tests.Get(testId).Value!.Participants.Where(p => p.IsOwed).Select(p => p.FeeChargeId!.Value).Take(4).ToList();
    var gate = new ManualResetEventSlim();
    var runs = new[] { owed.Take(3).ToList(), owed.Skip(1).ToList() }.Select(list => Task.Run(() =>
    {
        gate.Wait();
        return new PaymentService(dbs, desk).CollectFees(new CollectFeesModel { ChargeIds = list, PaymentMethod = "Cash", PaymentDate = today, AmountTendered = 850 * list.Count });
    })).ToArray();
    gate.Set(); Task.WaitAll(runs);
    Check(runs.Count(r => r.Result.Succeeded) == 1 && Rows(d => d.Payments.Count(p => !p.IsVoided && owed.Contains(p.ChargeId))) == 3, "two desks, overlapping fees: one succeeds, the other saves nothing: " + runs.First(r => !r.Result.Succeeded).Result.Errors.Last());

    Section("6. Event fees never block the class");
    var overdueTest = Register("Overdue", "Fee", on: today.AddDays(-50));
    Train(overdueTest, 3, today.AddDays(-2));
    using (var db = dbs.Branch()) { db.Charges.Add(new Charge { AthleteId = overdueTest, ChargeType = "Tournament", Amount = 1500, Status = "Unpaid", DueDate = today.AddDays(-3) }); db.SaveChanges(); }
    Check(new AttendanceService(dbs, desk).Preview(overdueTest).Value!.WillBeAllowed, "an overdue event fee does not deny check-in");
    Check(payments.List(new ChargeFilter { Status = "Overdue" }).Any(c => c.AthleteId == overdueTest), "it still shows as overdue in Payments");
    using (var db = dbs.Branch()) { db.Charges.Add(new Charge { AthleteId = overdueTest, ChargeType = "WalkIn", Amount = 250, Status = "Unpaid", DueDate = today.AddDays(-3) }); db.SaveChanges(); }
    Check(!new AttendanceService(dbs, desk).Preview(overdueTest).Value!.WillBeAllowed, "an overdue walk-in charge still denies it");

    Section("7. Withdraw, waive, refund, change the fee");
    var refunds = new RefundService(dbs, admin);
    var withdrawnPaid = five[0];
    Check(!refunds.RefundEventFee(withdrawnPaid.FeeChargeId!.Value, "Cash", "moved").Succeeded, "no refund while the athlete is still entered");
    Check(!new PromotionTestService(dbs, manager).Withdraw(withdrawnPaid.ParticipantId, "moved away", refund: true).Succeeded, "a Manager can't refund");
    Check(tests.Withdraw(withdrawnPaid.ParticipantId, "moved away").Succeeded && tests.Get(testId).Value!.Participants.Single(p => p.ParticipantId == withdrawnPaid.ParticipantId) is { Payment: "Paid", CanRefund: true, Result: "Withdrawn" }, "withdrawn: the paid fee stays until an Admin refunds it");
    var collectedBefore = new RevenueService(dbs, admin).Get(new RevenueFilter { From = today, To = today });
    Check(!new RefundService(dbs, manager).RefundEventFee(withdrawnPaid.FeeChargeId!.Value, "Cash", "Entered by mistake").Succeeded && !refunds.RefundEventFee(withdrawnPaid.FeeChargeId!.Value, "Cash", " ").Succeeded, "refund: Admin only, reason required");
    Check(new PaymentService(dbs, admin).List(new ChargeFilter()).Single(c => c.ChargeId == withdrawnPaid.FeeChargeId).CanRefund && refunds.RefundEventFee(withdrawnPaid.FeeChargeId!.Value, "Cash", "moved away").Succeeded, "refunded");
    var after = new RevenueService(dbs, admin).Get(new RevenueFilter { From = today, To = today });
    Check(after.Collected == collectedBefore.Collected && after.Refunded == 850 && after.Net == after.Collected - 850, "collected is unchanged, refunded and net show it");
    Check(tests.Get(testId).Value!.Participants.Single(p => p.ParticipantId == withdrawnPaid.ParticipantId).Payment == "Refunded" && payments.List(new ChargeFilter { Status = "Refunded" }).Count == 1, "shown as Refunded on the event and in Payments");
    Check(!refunds.RefundEventFee(withdrawnPaid.FeeChargeId!.Value, "Cash", "again").Succeeded && !new PaymentService(dbs, admin).VoidPayment(new PaymentService(dbs, admin).List(new ChargeFilter()).Single(c => c.ChargeId == withdrawnPaid.FeeChargeId).PaymentId!.Value, "x").Succeeded, "can't be refunded twice, nor voided after");
    var ledger = new RevenueService(dbs, admin).Get(new RevenueFilter { View = RevenueViews.Transactions });
    Check(ledger.Transactions.Count(t => t.IsRefund && t.Amount.StartsWith("−") && t.Notes.Contains("moved away")) == 1, "Transactions lists the refund on its own row");
    var byEvent = new RevenueService(dbs, admin).Get(new RevenueFilter { View = RevenueViews.ByEvent });
    Check(byEvent.Breakdown.Any(b => b.Group == "November test" && b.RefundedValue == 850) && byEvent.Breakdown.Last() is { IsTotal: true } tot && tot.CollectedValue == byEvent.Collected, "Revenue by event: " + string.Join(" | ", byEvent.Breakdown.Select(b => b.Group + " " + b.Collected)));
    Check(new RevenueService(dbs, admin).Get(new RevenueFilter()).Breakdown.Count(b => b.Group == "Promotion Test") == 1, "by charge type: one Promotion Test row, not one per event");
    Check(tests.AddParticipants(testId, [new PromotionPick(withdrawnPaid.AthleteId)]).Succeeded && Rows(d => d.PromotionTestParticipants.Count(p => p.AthleteId == withdrawnPaid.AthleteId)) == 1
          && tests.Get(testId).Value!.Participants.Single(p => p.AthleteId == withdrawnPaid.AthleteId).Payment == "Unpaid", "added again after a refund: the same row, with a new unpaid fee");
    var keepPaid = five[1];
    tests.Withdraw(keepPaid.ParticipantId, "unsure");
    Check(tests.AddParticipants(testId, [new PromotionPick(keepPaid.AthleteId)]).Succeeded && tests.Get(testId).Value!.Participants.Single(p => p.AthleteId == keepPaid.AthleteId).Payment == "Paid", "withdrawn without a refund and added again: the fee already paid still counts");
    var unpaidEntry = tests.Get(testId).Value!.Participants.First(p => p.IsOwed && p.AthleteId != withdrawnPaid.AthleteId);
    Check(tests.Withdraw(unpaidEntry.ParticipantId, "sick").Succeeded && Rows(d => d.Charges.Count(c => c.ChargeId == unpaidEntry.FeeChargeId && c.Status == "Void")) == 1 && tests.Get(testId).Value!.Participants.Single(p => p.ParticipantId == unpaidEntry.ParticipantId).Payment == "Fee cancelled", "withdrawing an unpaid athlete cancels the fee");
    tests.AddParticipants(testId, [new PromotionPick(unpaidEntry.AthleteId, unpaidEntry.AthleteId == almost ? "again" : null)]);
    var waive = tests.Get(testId).Value!.Participants.Single(p => p.AthleteId == unpaidEntry.AthleteId);
    Check(!tests.Waive(waive.ParticipantId, "scholar").Succeeded && new PromotionTestService(dbs, admin).Waive(waive.ParticipantId, "scholar").Succeeded && tests.Get(testId).Value!.Participants.Single(p => p.ParticipantId == waive.ParticipantId).Payment == "Waived", "waive: Admin only, shows Waived");
    var form = tests.Get(testId).Value!.Form;
    form.FeeAmount = 900;
    Check(!tests.Update(form).Succeeded, "the fee can't change once someone has paid");
    form.FeeAmount = 850; form.EventDate = today.AddDays(8);
    Check(tests.Update(form).Succeeded && Rows(d => d.Charges.Count(c => c.ChargeType == "PromotionTest" && c.Status == "Unpaid" && c.DueDate == today.AddDays(8))) > 0, "a new date moves the unpaid fees' due date");
    var feeTest = tests.Create(TestForm("Free test", today.AddDays(20), 0), [new PromotionPick(Trained("Free", "One"))]);
    Check(feeTest.Succeeded && tests.Get(feeTest.Id).Value!.Participants[0].Payment == "No fee", "a free test raises no charge");
    var freeForm = tests.Get(feeTest.Id).Value!.Form;
    freeForm.FeeAmount = 500;
    Check(tests.Update(freeForm).Succeeded && tests.Get(feeTest.Id).Value!.Participants[0].Payment == "Unpaid", "giving it a fee charges its participants");
    freeForm.FeeAmount = 0;
    Check(tests.Update(freeForm).Succeeded && tests.Get(feeTest.Id).Value!.Participants[0].Payment == "No fee", "and back to free cancels them");
    Guid Trained(string first, string last) { var id = Register(first, last); Train(id, 20); return id; }

    Section("8. Cancelling a test");
    var cancelMe = tests.Create(TestForm("Cancel me", today.AddDays(3)), [new PromotionPick(Trained("Can", "Cel")), new PromotionPick(Trained("Pay", "Er"))]);
    var payer = tests.Get(cancelMe.Id).Value!.Participants.Single(p => p.Athlete == "Pay Er");
    payments.RecordPayment(new PaymentFormModel { AthleteId = payer.AthleteId, ExistingChargeId = payer.FeeChargeId, PaymentMethod = "Cash", AmountTendered = 850, PaymentDate = today });
    var cancelled = tests.Cancel(cancelMe.Id, "Typhoon");
    Check(cancelled.Succeeded && cancelled.Message.Contains("1 unpaid") && tests.Get(cancelMe.Id).Value!.Money.Refundable == 1, "cancelled: the unpaid fee is cancelled, the paid one can be refunded: " + cancelled.Message);
    using (Clock.Freeze(At(today.AddDays(10))))
        Check(refunds.RefundCancelledEvent([payer.FeeChargeId!.Value], "Cash", "Typhoon").Succeeded, "a cancelled event is refundable even after its date");
    Check(Rows(d => d.Refunds.Count(r => r.Kind == "EventCancelled")) == 1, "recorded as an event-cancelled refund");
    Check(tests.Candidates(null, false).Any(c => c.Athlete == "Can Cel"), "its athletes are eligible again");

    Section("9. Results: one form for everyone");
    var detail = tests.Get(testId).Value!;
    Check(!tests.RecordResults(testId, detail.Participants.Select(p => new TestResultInput(p.ParticipantId, "Passed")).ToList()).Succeeded, "not before the test date");
    using (Clock.Freeze(At(today.AddDays(8), 18)))
    {
        Check(!tests.Withdraw(detail.Participants.First(p => p.IsActive).ParticipantId, "late").Succeeded, "no withdrawing once it has started");
        Check(!refunds.RefundEventFee(detail.Participants.First(p => p.Payment == "Paid" && p.IsActive).FeeChargeId!.Value, "Cash", "late").Succeeded, "no refund once it has started");
        var activeP = detail.Participants.Where(p => p.IsActive).ToList();
        var missing = tests.RecordResults(testId, activeP.Skip(1).Select(p => new TestResultInput(p.ParticipantId, "Passed", UnpaidReason: "ok")).ToList());
        Check(!missing.Succeeded && missing.Problems.ContainsKey(activeP[0].ParticipantId), "every participant needs a result");
        var unpaidP = activeP.First(p => p.IsOwed);
        var unpaid = tests.RecordResults(testId, activeP.Select(p => new TestResultInput(p.ParticipantId, "Passed", UnpaidReason: p.ParticipantId == unpaidP.ParticipantId ? null : "ok")).ToList());
        Check(!unpaid.Succeeded && unpaid.Problems.ContainsKey(unpaidP.ParticipantId) && unpaid.Problems.Count == 1, "an unpaid athlete needs a Manager's reason: " + unpaid.Problems.Values.FirstOrDefault());
        Check(tests.AllowUnpaid(testId, [unpaidP.ParticipantId], "Pays on Friday").Succeeded && !new PromotionTestService(dbs, desk).AllowUnpaid(testId, [unpaidP.ParticipantId], "x").Succeeded, "a Manager allows it with a reason (Desk Staff can't)");
        // one athlete's belt changes meanwhile
        var moved = activeP.First(p => p.AthleteId == eligible[7]);
        Check(!new AthleteService(dbs, admin).CorrectBelt(eligible[7], Belt("Orange").BeltRankId, "typo at registration").Succeeded, "a belt can't be corrected while the athlete is entered with it");
        using (var db = dbs.Branch()) { db.Athletes.Single(a => a.AthleteId == eligible[7]).BeltRankId = Belt("Orange").BeltRankId; db.SaveChanges(); }
        var changed = tests.RecordResults(testId, activeP.Select(p => new TestResultInput(p.ParticipantId, "Passed", UnpaidReason: "ok")).ToList());
        Check(!changed.Succeeded && changed.Problems.ContainsKey(moved.ParticipantId) && changed.Problems.Count == 1, "a belt changed in between: refused, named");
        using (var db = dbs.Branch()) { db.Athletes.Single(a => a.AthleteId == eligible[7]).BeltRankId = Belt("White").BeltRankId; db.SaveChanges(); }

        var results = activeP.Select((p, i) => new TestResultInput(p.ParticipantId, p.AthleteId == eligible[1] ? "Failed" : p.AthleteId == eligible[2] ? "Absent" : "Passed", UnpaidReason: "ok")).ToList();
        var gate2 = new ManualResetEventSlim();
        var two = Enumerable.Range(0, 2).Select(_ => Task.Run(() => { using (Clock.Freeze(At(today.AddDays(8), 18))) { gate2.Wait(); return new PromotionTestService(dbs, manager).RecordResults(testId, results); } })).ToArray();
        gate2.Set(); Task.WaitAll(two);
        Check(two.Count(t => t.Result.Succeeded) == 1, "two Managers finalize at once: exactly one succeeds. " + two.First(t => t.Result.Succeeded).Result.Message + " / " + two.First(t => !t.Result.Succeeded).Result.ErrorText);
        var passedCount = results.Count(r => r.Result == "Passed");
        Check(Rows(d => d.BeltPromotionRecords.Count(r => r.PromotionTestId == testId)) == passedCount, $"{passedCount} promotion records, one per pass");
    }
    var a0 = Get(eligible[0]);
    Check(a0.BeltRankId == Belt("Yellow").BeltRankId && a0.LastPromotionDate == today.AddDays(8), "passed: White → Yellow, promotion date = the test date");
    var a1 = Get(eligible[1]);
    Check(a1.BeltRankId == Belt("White").BeltRankId && a1.LastPromotionDate is null, "failed: belt unchanged");
    using (Clock.Freeze(At(today.AddDays(9))))
    {
        var again = tests.Candidates(null, true);
        Check(again.Single(c => c.AthleteId == eligible[1]) is { IsEligible: true, Sessions: "20/20" } && again.Single(c => c.AthleteId == eligible[2]).IsEligible, "failed and absent athletes keep their sessions and are eligible again");
        Check(again.Single(c => c.AthleteId == eligible[0]).Sessions == "0/25" && again.Single(c => c.AthleteId == eligible[0]).NextBelt == "Orange", "promoted athletes restart at 0/25 toward Orange");
        var prof = new AthleteRecordService(dbs, admin).Profile(eligible[1]).Value!;
        Check(prof.Promotions!.Any(p => p.Result == "Failed" && p.Event == "November test") && prof.PromotionProgress!.Contains("ready to test"), "the profile shows the failed attempt and the progress: " + prof.PromotionProgress);
        Check(new AthleteRecordService(dbs, basicAdmin).Profile(eligible[1]).Value! is { Promotions: null, PromotionProgress: null }, "Basic profile: none of it");
        Check(tests.Get(testId).Value!.Outcome.StartsWith("Results recorded by"), "the test is completed");
        Check(!tests.AddParticipants(testId, [new PromotionPick(fresh, "Entered by mistake")]).Succeeded && !tests.Cancel(testId, "Entered by mistake").Succeeded, "a completed test is closed");
        Check(Rows(d => d.EmailLogs.Count(e => e.TemplateType == EmailTemplateTypes.PromotionPassed)) == 4, "congratulation emails drafted for the 4 reachable athletes who passed");
        Check(Rows(d => d.EmailLogs.Count(e => e.TemplateType == EmailTemplateTypes.PromotionFailed)) == 1, "one 'not passed' email drafted");
    }

    Section("10. Corrections");
    var testsAdmin = new PromotionTestService(dbs, admin);
    var e0 = testsAdmin.Get(testId).Value!.Participants.Single(p => p.AthleteId == eligible[0]);
    var e1 = testsAdmin.Get(testId).Value!.Participants.Single(p => p.AthleteId == eligible[1]);
    Check(!tests.CorrectResult(e0.ParticipantId, "Failed", "Entered by mistake").Succeeded && !testsAdmin.CorrectResult(e0.ParticipantId, "Failed", "").Succeeded, "Admin only, with a reason");
    Check(testsAdmin.CorrectResult(e0.ParticipantId, "Failed", "Wrong sheet").Succeeded && Get(eligible[0]) is { LastPromotionDate: null } back && back.BeltRankId == Belt("White").BeltRankId && Rows(d => d.BeltPromotionRecords.Count(r => r.IsReversed)) == 1,
        "Passed → Failed: belt and promotion date restored, the record kept as reversed");
    Check(testsAdmin.CorrectResult(e1.ParticipantId, "Passed", "Wrong sheet").Succeeded && Get(eligible[1]).BeltRankId == Belt("Yellow").BeltRankId, "Failed → Passed: promotion applied");
    using (var db = dbs.Branch()) { db.Athletes.Single(a => a.AthleteId == eligible[1]).BeltRankId = Belt("Orange").BeltRankId; db.SaveChanges(); }
    Check(!testsAdmin.CorrectResult(e1.ParticipantId, "Failed", "Entered by mistake").Succeeded, "refused when the belt has moved on since");
    using (var db = dbs.Branch()) { db.Athletes.Single(a => a.AthleteId == eligible[1]).BeltRankId = Belt("Yellow").BeltRankId; db.SaveChanges(); }

    Section("11. Belts follow tests");
    var editSvc = new AthleteService(dbs, manager);
    var edit = editSvc.Get(fresh).Value!;
    edit.BeltRankId = Belt("Black").BeltRankId;
    Check(editSvc.Update(edit).Succeeded && Get(fresh).BeltRankId == Belt("White").BeltRankId, "Standard: the edit form can't change a belt");
    Check(!editSvc.CorrectBelt(fresh, Belt("Yellow").BeltRankId, "x").Succeeded && new AthleteService(dbs, admin).CorrectBelt(fresh, Belt("Yellow").BeltRankId, "Entered wrongly").Succeeded && Get(fresh).BeltRankId == Belt("Yellow").BeltRankId, "an Admin corrects it with a reason");
    Check(Rows(d => d.AuditLogs.Count(a => a.ActionType == "BeltCorrect" && a.Details!.Contains("White → Yellow"))) == 1, "audited");
    var basicEdit = new AthleteService(dbs, As(managerId, UserRoles.Manager, "Basic"));
    var be = basicEdit.Get(fresh).Value!;
    be.BeltRankId = Belt("White").BeltRankId;
    Check(basicEdit.Update(be).Succeeded && Get(fresh).BeltRankId == Belt("White").BeltRankId && Rows(d => d.AuditLogs.Count(a => a.ActionType == "Update" && a.Details!.Contains("belt Yellow → White"))) == 1, "Basic: belts stay editable, and the change is in the audit log");
    // a gap in the belt order
    var orange = catalog.Get(CatalogKinds.BeltRanks, Belt("Orange").BeltRankId).Value!;
    orange.Number1 = 33;   // White 1, Yellow 2, Green 4, Blue 5, Brown 6, Red 7, Black 8, Orange 33
    catalog.Save(orange);
    Check(tests.Candidates(null, true).Single(c => c.AthleteId == eligible[3]) is { NextBelt: "Green" }, "with a gap in the order the next belt after Yellow is Green, not '3'");
    orange.Number1 = 3;
    catalog.Save(orange);

    // ------------------------------------------------------------------ tournaments
    Section("12. Tournament rosters");
    var tour = new TournamentService(dbs, manager);
    TournamentFormModel TourForm(string name, DateOnly date, decimal fee = 1500) => new() { Name = name, EventDate = date, StartTime = new TimeOnly(8, 0), Venue = "City Gym", Organizer = "PTA Region XI", RegistrationDeadline = date.AddDays(-3), FeeAmount = fee };
    var pool = eligible.Take(6).ToList();
    Check(!new TournamentService(dbs, desk).Create(TourForm("D", today.AddDays(14)), []).Succeeded && !new TournamentService(dbs, basicAdmin).Create(TourForm("B", today.AddDays(14)), []).Succeeded, "Desk Staff and Basic can't create tournaments");
    var badPick = tour.Create(TourForm("Davao Open", today.AddDays(14)), [.. pool.Select(id => new RosterPick(id)), new RosterPick(expired)]);
    Check(!badPick.Succeeded && badPick.Problems.ContainsKey(expired) && Rows(d => d.TournamentEvents.Count()) == 0, "one inactive member: nothing saved, named");
    var t1 = tour.Create(TourForm("Davao Open", today.AddDays(14)), pool.Select(id => new RosterPick(id)).ToList());
    Check(t1.Succeeded && Rows(d => d.TournamentRosters.Count()) == 6 && Rows(d => d.Charges.Count(c => c.ChargeType == "Tournament" && c.Description == "Tournament: Davao Open" && c.Status == "Unpaid")) == 6, "6 entries and 6 linked fees in one save " + t1.ErrorText);
    Check(!tour.AddEntries(t1.Id, [new RosterPick(pool[0])]).Succeeded, "one entry per athlete");
    var td = tour.Get(t1.Id).Value!;
    Check(td.Entries.All(e => e.Division.Contains(" - ") && e.IsOwed), "divisions derived: " + td.Entries[0].Division);
    var blocked = tour.Submit(t1.Id);
    Check(!blocked.Succeeded && blocked.Problems.Count == 6, "unpaid entries block submission");
    payments.CollectFees(new CollectFeesModel { ChargeIds = td.Entries.Take(5).Select(e => e.FeeChargeId!.Value).ToList(), PaymentMethod = "Other", PaymentDate = today, AmountTendered = 7500 });
    Check(tour.AllowUnpaid(t1.Id, [td.Entries[5].RosterId], "School pays after").Succeeded, "a Manager allows one unpaid entry with a reason");
    using (var db = dbs.Branch()) { db.BeltRanks.Single(b => b.Name == "White").CompetitionLevel = null; db.SaveChanges(); }
    Check(!tour.Submit(t1.Id).Succeeded, "a belt without a level blocks submission");
    using (var db = dbs.Branch()) { db.BeltRanks.Single(b => b.Name == "White").CompetitionLevel = "Novice"; db.SaveChanges(); }
    var draftDoc = tour.Document(t1.Id).Value!;
    Check(!draftDoc.IsSubmitted && draftDoc.Rows.Count == 6 && draftDoc.Rows.All(r => r.Payment == ""), "before submission the document is a draft, without payment status");
    var submitted = tour.Submit(t1.Id);
    Check(submitted.Succeeded, "submitted " + submitted.ErrorText);
    var before = tour.Document(t1.Id).Value!.Rows.Select(r => r.Division + r.Age + r.WeightKg + r.Belt).ToList();
    using (var db = dbs.Branch())
    {
        foreach (var a in db.Athletes.Where(a => pool.Contains(a.AthleteId)).ToList()) { a.WeightKg = 90; a.BeltRankId = Belt("Brown").BeltRankId; a.Birthdate = a.Birthdate.AddYears(-25); }
        db.SaveChanges();
    }
    Check(tour.Document(t1.Id).Value!.Rows.Select(r => r.Division + r.Age + r.WeightKg + r.Belt).SequenceEqual(before), "weight, belt and age changed afterwards: the submitted roster does not");
    Check(!tour.AddEntries(t1.Id, [new RosterPick(almost)]).Succeeded && !tour.Withdraw(td.Entries[0].RosterId, "Entered by mistake").Succeeded && !tour.Update(tour.Get(t1.Id).Value!.Form).Succeeded, "a submitted roster is locked");
    Check(!tour.Reopen(t1.Id, "Entered by mistake").Succeeded && !new TournamentService(dbs, admin).Reopen(t1.Id, "").Succeeded, "reopening: Admin with a reason");
    Check(new TournamentService(dbs, admin).Reopen(t1.Id, "Late entry").Succeeded && tour.Get(t1.Id).Value!.Entries[0].Division.Contains("Heavy"), "reopened: the snapshot is cleared and derived again");
    var tAdmin = new TournamentService(dbs, admin);
    var paidEntry = tour.Get(t1.Id).Value!.Entries.First(e => e.Payment == "Paid");
    Check(tAdmin.Withdraw(paidEntry.RosterId, "Injured", refund: true, refundMethod: "Cash").Succeeded && tour.Get(t1.Id).Value!.Entries.Single(e => e.RosterId == paidEntry.RosterId).Payment == "Refunded", "Admin withdraws and refunds in one step");
    Check(tour.Submit(t1.Id).Succeeded && tour.Document(t1.Id).Value!.Rows.Count == 5, "submitted again without the withdrawn athlete");
    var internalDoc = tour.Document(t1.Id, internalCopy: true).Value!;
    Check(internalDoc.Internal && internalDoc.Rows.Any(r => r.Payment == "Paid") && internalDoc.FileName.EndsWith("-INTERNAL") && internalDoc.FileName.StartsWith("Probe_Club-Davao_Open-Roster-"), "an internal copy shows payments: " + internalDoc.FileName);
    var official = tour.Document(t1.Id).Value!;
    var pdf = NTA.DOCUMENTS.RosterExport.ToPdf(official);
    using (var doc = PdfSharp.Pdf.IO.PdfReader.Open(new MemoryStream(pdf), PdfSharp.Pdf.IO.PdfDocumentOpenMode.Import))
        Check(doc.PageCount >= 1 && doc.Pages[0].Width.Point > doc.Pages[0].Height.Point, $"roster PDF opens: {doc.PageCount} landscape page(s), {pdf.Length / 1024} KB");
    using (var book = new ClosedXML.Excel.XLWorkbook(new MemoryStream(NTA.DOCUMENTS.RosterExport.ToXlsx(official))))
    {
        var text = string.Join("|", book.Worksheet(1).CellsUsed().Select(c => c.GetFormattedString()));
        Check(official.Rows.All(r => text.Contains(r.Athlete) && text.Contains(r.Division)) && !text.Contains("Paid") && !text.Contains("0917"), "roster Excel: every entry and division, no payments, no phone numbers");
        Check(book.Worksheet(1).CellsUsed().Any(c => c.Value.IsDateTime) && book.Worksheet(1).CellsUsed().Any(c => c.Value.IsNumber), "with real dates and numbers");
    }
    using (var book = new ClosedXML.Excel.XLWorkbook(new MemoryStream(NTA.DOCUMENTS.RosterExport.ToXlsx(internalDoc))))
        Check(string.Join("|", book.Worksheet(1).CellsUsed().Select(c => c.GetFormattedString())).Contains("INTERNAL"), "the internal copy says so");
    var listDoc = tests.ListDocument(testId).Value!;
    Check(NTA.DOCUMENTS.TestListExport.ToPdf(listDoc).Length > 5000 && NTA.DOCUMENTS.TestListExport.ToXlsx(listDoc).Length > 4000 && listDoc.Rows.Count > 10, "promotion test list exports (PDF, Excel)");
    var profT = new AthleteRecordService(dbs, admin).Profile(pool[1]).Value!;
    Check(profT.Tournaments!.Any(t => t.Tournament == "Davao Open" && t.Division.Contains(" - ")), "the athlete's tournament history shows it");
    using (Clock.Freeze(At(today.AddDays(14), 10)))
    {
        Check(!tAdmin.Reopen(t1.Id, "late").Succeeded, "not once the tournament has started");
        Check(!tour.Cancel(t1.Id, "late").Succeeded, "a Manager can't cancel after it started");
    }
    using (Clock.Freeze(At(today.AddDays(15)))) Check(tour.List().Single(x => x.TournamentId == t1.Id).Status == "Completed", "after its date a submitted roster reads Completed");

    // ------------------------------------------------------------------ memberships
    Section("13. Cancelling a membership");
    var canceller = Register("Plan", "Canceller", on: today.AddDays(-10), months: 1);
    Check(!new RefundService(dbs, manager).PreviewMembership(canceller).Succeeded, "Admin only");
    var preview = refunds.PreviewMembership(canceller).Value!;
    var a10 = Get(canceller);
    var total = a10.MembershipExpiryDate!.Value.DayNumber - today.AddDays(-10).DayNumber;
    var expectedMax = Math.Round(1200m * (total - 11) / total, 2, MidpointRounding.ToZero);
    Check(preview.Periods.Count == 1 && preview.MaximumRefund == expectedMax && !preview.HasFuturePeriod, $"10 days into a month: up to ₱{preview.MaximumRefund} back");
    Check(!refunds.CancelMembership(new CancelMembershipModel { AthleteId = canceller, Reason = "moving", RefundMethod = "Cash", Refunds = { [preview.Periods[0].ChargeId] = expectedMax + 1 } }).Succeeded, "not more than the maximum");
    Check(!refunds.CancelMembership(new CancelMembershipModel { AthleteId = canceller, Reason = "" }).Succeeded, "reason required");
    payments.RecordPayment(new PaymentFormModel { AthleteId = canceller, NewChargeType = "Membership", MembershipPlanId = monthly, NewChargeAmount = 1200, PaymentMethod = "Cash", AmountTendered = 1200, PaymentDate = today });
    var stacked = Get(canceller).MembershipExpiryDate;
    var preview2 = refunds.PreviewMembership(canceller).Value!;
    Check(preview2.Periods.Count == 2 && preview2.HasFuturePeriod && preview2.Periods[1] is { IsFuture: true, MaximumRefund: 1200 }, "a renewal paid ahead is refundable in full");
    Check(refunds.CancelMembership(new CancelMembershipModel { AthleteId = canceller, FutureOnly = true, Reason = "changed mind", RefundMethod = "Cash", Refunds = { [preview2.Periods[1].ChargeId] = 1200 } }).Succeeded
          && Get(canceller).MembershipExpiryDate == a10.MembershipExpiryDate, $"only the renewal cancelled: expiry back from {stacked} to {Get(canceller).MembershipExpiryDate}");
    Check(refunds.CancelMembership(new CancelMembershipModel { AthleteId = canceller, Reason = "moving", RefundMethod = "Cash", Refunds = { [preview.Periods[0].ChargeId] = 500 } }).Succeeded
          && Get(canceller).MembershipExpiryDate == today && !new AttendanceService(dbs, desk).Preview(canceller).Value!.WillBeAllowed, "cancelled: the membership ends today and check-in is denied");
    Check(Rows(d => d.Refunds.Count(r => r.Kind == "MembershipCancelled" && r.Payment!.Charge!.AthleteId == canceller)) == 2, "two refunds recorded");
    Check(!refunds.PreviewMembership(canceller).Succeeded, "nothing left to cancel");
    var rejoin = payments.RecordPayment(new PaymentFormModel { AthleteId = canceller, NewChargeType = "Membership", MembershipPlanId = monthly, NewChargeAmount = 1200, PaymentMethod = "Cash", AmountTendered = 1200, PaymentDate = today });
    Check(rejoin.Succeeded && rejoin.Value!.MembershipExtendedTo == today.AddMonths(1), "re-joining later starts a fresh period");

    // ------------------------------------------------------------------ retention
    Section("14. At-risk & retention");
    var retention = new RetentionService(dbs, manager);
    var absent = Register("Absent", "Athlete", on: today.AddDays(-40), email: "absent@example.com");
    Train(absent, 3, today.AddDays(-9));
    var lapsed = Register("Lapsed", "Athlete", on: today.AddDays(-45), months: 1, email: "lapsed@example.com");
    Train(lapsed, 2, today.AddDays(-20));
    var run1 = retention.Refresh();
    var live = retention.List(new RetentionFilter());
    Check(live.Any(f => f.AthleteId == absent && f.Reason.StartsWith("No check-in since")) && live.Any(f => f.AthleteId == lapsed && f.Reason.Contains("not renewed")), $"{run1.Opened} flagged: absent 9 days, and lapsed over 7 days without renewal");
    Check(retention.Refresh() == new RetentionRun(0, 0), "running again flags nobody twice");
    var gate3 = new ManualResetEventSlim();
    var late = Register("Race", "Flag", on: today.AddDays(-30));
    var races = Enumerable.Range(0, 6).Select(_ => Task.Run(() => { gate3.Wait(); new RetentionService(dbs, manager).Refresh(); })).ToArray();
    gate3.Set(); Task.WaitAll(races);
    Check(Rows(d => d.RetentionFlags.Count(f => f.AthleteId == late)) == 1, "six PCs signing in together: one flag");
    Check(Rows(d => d.EmailLogs.Count(e => e.TemplateType == EmailTemplateTypes.AtRiskCheckIn && e.RecipientId == absent)) == 1, "one at-risk email drafted for the absence");
    var autoDrafts = new EmailAutomationService(dbs, admin);
    autoDrafts.GenerateDue();
    Check(Rows(d => d.EmailLogs.Count(e => e.TemplateType == EmailTemplateTypes.AbsenceFollowUp && e.RecipientId == absent)) == 0, "and the absence email doesn't write about the same absence again");
    var flag = live.Single(f => f.AthleteId == absent);
    Check(!retention.LogAction(flag.FlagId, " ").Succeeded && !new RetentionService(dbs, desk).LogAction(flag.FlagId, "called").Succeeded, "an action needs notes and a Manager");
    Check(retention.LogAction(flag.FlagId, "Called the mother, back next week").Succeeded && retention.LogAction(flag.FlagId, "Second call").Succeeded && retention.List(new RetentionFilter()).Single(f => f.FlagId == flag.FlagId) is { Status: "Action taken" } acted && acted.Details.Contains("Second call") && acted.Details.Contains("Called the mother"), "actions are kept, newest first");
    using (Clock.Freeze(At(today))) new AttendanceService(dbs, desk).CheckIn(absent);
    var run2 = retention.Refresh();
    Check(run2.Resolved >= 1 && retention.List(new RetentionFilter { Status = RetentionViews.All }).Single(f => f.FlagId == flag.FlagId).Status.Contains("Came back"), "a check-in closes the flag by itself: came back");
    payments.RecordPayment(new PaymentFormModel { AthleteId = lapsed, NewChargeType = "Membership", MembershipPlanId = monthly, NewChargeAmount = 1200, PaymentMethod = "Cash", AmountTendered = 1200, PaymentDate = today });
    retention.Refresh();
    Check(retention.List(new RetentionFilter { Status = RetentionViews.All }).Any(f => f.AthleteId == lapsed && f.Status.Contains("Renewed")), "a renewal closes the lapse flag: renewed");
    Check(retention.List(new RetentionFilter()).Any(f => f.AthleteId == lapsed && f.Reason.StartsWith("No check-in")), "but still absent: flagged again for the absence");
    var lateFlag = retention.List(new RetentionFilter()).Single(f => f.AthleteId == late);
    Check(!retention.Dismiss(lateFlag.FlagId, "").Succeeded && retention.Dismiss(lateFlag.FlagId, "Moved to Manila").Succeeded, "dismissing needs a reason");
    retention.Refresh();
    Check(retention.List(new RetentionFilter()).All(f => f.AthleteId != late), "a dismissed absence is not flagged again");
    using (Clock.Freeze(At(today.AddDays(1)))) new AttendanceService(dbs, desk).CheckIn(late);
    using (Clock.Freeze(At(today.AddDays(12)))) { retention.Refresh(); Check(retention.List(new RetentionFilter()).Any(f => f.AthleteId == late), "a NEW absence is"); }
    Check(new RetentionService(dbs, basicAdmin).Refresh() == new RetentionRun(0, 0) && new RetentionService(dbs, basicAdmin).List(new RetentionFilter()).Count == 0 && new RetentionService(dbs, desk).List(new RetentionFilter()).Count == 0, "Basic and Desk Staff: nothing");
    var rule0 = catalog.List(CatalogKinds.RiskRules)[0];
    catalog.SetActive(CatalogKinds.RiskRules, rule0.Id, false);
    var offFlags = retention.List(new RetentionFilter()).Count(f => f.Reason.StartsWith("No check-in"));
    retention.Refresh();
    Check(offFlags > 0 && retention.List(new RetentionFilter()).All(f => !f.Reason.StartsWith("No check-in")) && retention.List(new RetentionFilter { Status = RetentionViews.All }).Any(f => f.Status.Contains("No longer matches")), "a rule switched off closes its flags, not counted as recovered");
    catalog.SetActive(CatalogKinds.RiskRules, rule0.Id, true);

    // ------------------------------------------------------------------ inventory
    Section("15. Inventory");
    var inv = new InventoryService(dbs, manager);
    var gloves = inv.Save(new InventoryItemModel { Name = "Sparring gloves", Category = "Gear", ReorderThreshold = 5, OpeningStock = 8 });
    Check(gloves.Succeeded && inv.List(new InventoryFilter()).Single().StockValue == 8 && inv.Movements(gloves.Value).Count == 1, "item with an opening stock movement");
    Check(!inv.Save(new InventoryItemModel { Name = "sparring GLOVES" }).Succeeded && !new InventoryService(dbs, desk).Save(new InventoryItemModel { Name = "X" }).Succeeded && !new InventoryService(dbs, basicAdmin).Save(new InventoryItemModel { Name = "X" }).Succeeded, "duplicate name, Desk Staff and Basic refused");
    StockMovementModel Mv(string type, int q, string? why = "counted") => new() { ItemId = gloves.Value, MovementType = type, Quantity = q, Reason = why, MovementDate = today };
    Check(!inv.Move(Mv("Discard", 2, null)).Succeeded && !inv.Move(Mv("Discard", -2)).Succeeded && !inv.Move(Mv("Correction", 0)).Succeeded, "a reason is required; signs and zero are checked");
    Check(inv.Move(Mv("Discard", 3)).Value == 5 && inv.List(new InventoryFilter { LowOnly = true }).Count == 1 && inv.LowStockCount() == 1, "down to the reorder level: low stock");
    Check(!inv.Move(Mv("Discard", 6)).Succeeded, "stock can't go negative");
    var gate4 = new ManualResetEventSlim();
    var takes = Enumerable.Range(0, 4).Select(_ => Task.Run(() => { gate4.Wait(); return new InventoryService(dbs, manager).Move(Mv("Discard", 3)); })).ToArray();
    gate4.Set(); Task.WaitAll(takes);
    Check(takes.Count(x => x.Result.Succeeded) == 1 && inv.List(new InventoryFilter()).Single().StockValue == 2, "four PCs take 3 of the last 5: one succeeds");
    Check(inv.Move(Mv("In", 20, null)).Value == 22 && inv.Move(Mv("Correction", -2)).Value == 20 && inv.LowStockCount() == 0, "stock in, correction");
    Check(inv.Movements(gloves.Value)[0].StockAfter == "20", "the movement list shows the running stock");
    Check(inv.SetActive(gloves.Value, false).Succeeded && inv.List(new InventoryFilter()).Count == 0 && !inv.Move(Mv("In", 1)).Succeeded, "switched off: hidden and no movements");
    inv.SetActive(gloves.Value, true);

    // ------------------------------------------------------------------ dashboard + reports
    Section("16. Dashboard and reports");
    var dash = new DashboardService(dbs, manager).Get();
    Check(dash.AtRisk is not null && dash.PromotionEligible is not null && dash.LowStock is not null && dash.NextEvent is not null && dash.CollectedThisMonth is null, $"Manager cards: at risk {dash.AtRisk!.Value}, eligible {dash.PromotionEligible!.Value}, next event {dash.NextEvent!.Display} {dash.NextEvent.Note}");
    var deskDash = new DashboardService(dbs, desk).Get();
    Check(deskDash.AtRisk is null && deskDash.NextEvent is null && new DashboardService(dbs, basicAdmin).Get() is { AtRisk: null, LowStock: null, PromotionEligible: null }, "Desk Staff and Basic see none of them");
    var reports = new ReportService(dbs, admin);
    Check(!new ReportService(dbs, manager).Get(new ReportFilter { From = today.AddMonths(-1), To = today }).Succeeded && !new ReportService(dbs, basicAdmin).Get(new ReportFilter { From = today, To = today }).Succeeded, "Reports: Admin only, not in Basic");
    foreach (var (f, t) in new[] { (today.AddMonths(-6), today), (today, today), (today.AddDays(-20), today.AddDays(-5)) })
    {
        var rep = reports.Get(new ReportFilter { From = f, To = t }).Value!;
        var rev = new RevenueService(dbs, admin).Get(new RevenueFilter { From = f, To = t });
        Check(rep.Collected == rev.Collected && rep.Refunded == rev.Refunded && Math.Abs((decimal)rep.Charts[0].Series.Sum(s => s.Values.Sum()) - rev.Collected) < 0.01m, $"{f:MMM d}–{t:MMM d}: report money = Revenue ({rev.Collected}, refunded {rev.Refunded}) and the graph adds up to it");
    }
    var report = reports.Get(new ReportFilter { From = today.AddMonths(-6), To = today.AddDays(10) }).Value!;
    Check(report.Charts.Count == 6 && report.Aging.Count == 4, "six graphs and the aging table");
    Check(report.Aging.Sum(a => a.Amount) == report.Kpis.Single(k => k.Name == "Outstanding now").Number, "the aging table adds up to the outstanding balance");
    Check(report.Charts[1].Kind == ReportChartKind.Heatmap && report.Charts[1].Series.Count == 7
          && report.Charts[1].Series.Sum(s => s.Values.Where(v => !double.IsNaN(v)).Sum()) == (double)report.Kpis.Single(k => k.Name == "Let-ins").Number,
          "the attendance heat map (7 weekdays by week) adds up to the let-ins");
    Check(report.Charts.Select(c => c.Kind).Distinct().Count() == 6, "the six graphs are six different forms: " + string.Join(", ", report.Charts.Select(c => c.Kind)));
    var passKpi = report.Kpis.Single(k => k.Name == "Promotion pass rate");
    Check(passKpi.Value != "—" && report.Charts[5].Series[0].Values.Sum() > 0, "promotion pass rate " + passKpi.Value + " (" + passKpi.Note + ")");
    Check(!reports.Get(new ReportFilter { From = today, To = today.AddDays(-1) }).Succeeded, "a reversed range is refused");
    // QA round: a report is exported only as a locked PDF snapshot with a reference number (no Excel to edit afterwards).
    var reference16 = ReportService.NewReference(AppClock.UtcNow);
    Check(System.Text.RegularExpressions.Regex.IsMatch(reference16, @"^RPT-\d{8}-\d{4}-[A-HJ-NP-Z2-9]{4}$") && typeof(NTA.DOCUMENTS.ReportExport).GetMethod("ToXlsx") is null,
          "report reference " + reference16 + "; the report has no Excel export");
    var reportPdf = NTA.DOCUMENTS.ReportExport.ToPdf(report, reference16);
    using (var doc = PdfSharp.Pdf.IO.PdfReader.Open(new MemoryStream(reportPdf), PdfSharp.Pdf.IO.PdfDocumentOpenMode.Import))
        Check(doc.PageCount >= 2 && doc.Info.Keywords == reference16, $"report PDF opens with no password: {doc.PageCount} pages with the graphs, reference {doc.Info.Keywords}");
    string? locked16 = null;
    try { using var _ = PdfSharp.Pdf.IO.PdfReader.Open(new MemoryStream(reportPdf), PdfSharp.Pdf.IO.PdfDocumentOpenMode.Modify); }
    catch (Exception ex) { locked16 = ex.Message; }
    Check(locked16 is not null, "report PDF is locked: changing it needs the owner password, which nobody is given (" + locked16 + ")");
    Check(reports.RecordExport(report, reference16).Succeeded && Rows(d => d.AuditLogs.Count(a => a.ActionType == AuditActions.ReportExport && a.Details!.StartsWith(reference16 + ":"))) == 1,
          "the export is kept in the audit log under its reference");
    foreach (var chart in report.Charts.Where(c => !c.IsEmpty))
    {
        var image = NTA.DOCUMENTS.ChartRenderer.Render(chart, 500, 240);
        if (image.Png.Length < 2000 || image.Hits.Count != chart.Labels.Length) Check(false, $"graph '{chart.Title}': {image.Png.Length} bytes, {image.Hits.Count} hover areas for {chart.Labels.Length} labels");
    }
    Console.WriteLine("   " + string.Join(" | ", report.Kpis.Select(k => $"{k.Name} {k.Value}")));

    // ------------------------------------------------------------------ feedback
    Section("17. Feedback under review");
    var fb = new FeedbackService(dbs, desk);
    var entry = fb.Log(new FeedbackFormModel { Type = FeedbackTypes.Complaint, SubjectStaffId = managerId, Description = "Late class" });
    var fbAdmin = new FeedbackService(dbs, admin);
    Check(!fbAdmin.MarkUnderReview(entry.Value, " ").Succeeded && !fb.MarkUnderReview(entry.Value, "x").Succeeded && fbAdmin.MarkUnderReview(entry.Value, "Talking to the coach").Succeeded, "Admin with a note");
    Check(fbAdmin.Resolve(entry.Value, "Resolved", "Apologised").Succeeded && fbAdmin.List(new FeedbackFilter()).Single() is { } fi && fi.ReviewSummary.Contains("Talking to the coach") && fi.ResolutionSummary.Contains("Apologised"), "who, when and why stay after it is closed");

    // ------------------------------------------------------------------ automatic emails
    Section("18. Automatic emails");
    var cfg = new ConfigurationService(dbs, admin);
    var cfgBasic = new ConfigurationService(dbs, basicAdmin);
    Check(cfgBasic.List().Count == 4 && cfgBasic.AvailableKinds().Count == 4, "Basic: the same 4 built-in emails as before");
    Check(cfgBasic.CreatableKinds().All(k => k.ForLeads) && cfgBasic.CreatableKinds().Count == 2 && cfgBasic.New().TriggerKind == RiskRuleTypes.TrialReminderLeadDays, "Basic adds emails for leads only");
    var basicNew = cfgBasic.New(); basicNew.Name = "Two days before"; basicNew.Days = 2;
    Check(cfgBasic.Save(basicNew).Succeeded, "a Basic club adds a lead email");
    var basicAthlete = cfgBasic.New(); basicAthlete.Name = "Renew now"; basicAthlete.TriggerKind = RiskRuleTypes.MembershipExpiringDays; basicAthlete.Days = 1; basicAthlete.Subject = "x"; basicAthlete.Body = "y";
    Check(!cfgBasic.Save(basicAthlete).Succeeded && cfgBasic.List().Count == 5, "but not an athlete email");
    Check(cfg.List().Count == 16 && cfg.List().Select(e => e.Trigger).All(t => t.Length > 0), $"Standard: {cfg.List().Count} automatic emails, every one with a trigger");
    Check(cfg.Save(new AutomaticEmailFormModel { Name = "Renew tomorrow", TriggerKind = RiskRuleTypes.MembershipExpiringDays, Days = 1, Subject = "Tomorrow, {Recipient}", Body = "Hi {FirstName}" }).Succeeded, "Standard adds athlete emails, with {Recipient}");
    foreach (var k in EmailTemplates.Kinds)
        if (ConfigurationService.ValidateWording(k, k.DefaultSubject, k.DefaultBody).Count > 0) Check(false, "default wording of " + k.Code + ": " + string.Join(";", ConfigurationService.ValidateWording(k, k.DefaultSubject, k.DefaultBody)));
    Check(EmailTemplates.Kinds.All(k => !Preview(k).Contains('{')), "every default text fills all its placeholders in the preview");
    string Preview(EmailTriggerKind k) { var (s, b) = cfg.Preview(k.Code, k.DefaultSubject, k.DefaultBody); return s + b; }
    Check(Rows(d => d.EmailLogs.Count(e => e.TemplateType == EmailTemplateTypes.Welcome && e.RecipientId == kid)) == 1 && Body(EmailTemplateTypes.Welcome, kid).StartsWith("Hi Mrs Minor,"), "welcome email, addressed to a minor's guardian");
    string Body(string type, Guid who) { using var db = dbs.Branch(); return db.EmailLogs.Where(e => e.TemplateType == type && e.RecipientId == who).Select(e => e.Body!).First(); }
    Check(Rows(d => d.EmailLogs.Count(e => e.RecipientId == fresh)) == 0, "no email for an athlete without an address");
    // renewed ahead + a long trigger: one draft (was one per sign-in)
    var ahead = Register("Renewed", "Ahead", on: today.AddDays(-20), months: 1, email: "ahead@example.com");
    payments.RecordPayment(new PaymentFormModel { AthleteId = ahead, NewChargeType = "Membership", MembershipPlanId = monthly, NewChargeAmount = 1200, PaymentMethod = "Cash", AmountTendered = 1200, PaymentDate = today });
    var renewal = cfg.Get(EmailTemplateTypes.MembershipRenewal).Value!;
    renewal.Days = 60;
    cfg.Save(renewal);
    for (var i = 0; i < 3; i++) autoDrafts.GenerateDue();
    Check(Rows(d => d.EmailLogs.Count(e => e.TemplateType == EmailTemplateTypes.MembershipRenewal && e.RecipientId == ahead)) == 1, "renewed ahead, 3 sign-ins: 1 reminder");
    using (var db = dbs.Branch()) db.Database.ExecuteSqlRaw("DELETE FROM EmailLogs WHERE TemplateType = 'MembershipRenewal'");
    var gate5 = new ManualResetEventSlim();
    var pcs = Enumerable.Range(0, 6).Select(_ => Task.Run(() => { gate5.Wait(); new EmailAutomationService(dbs, admin).GenerateDue(); })).ToArray();
    gate5.Set(); Task.WaitAll(pcs);
    Check(Rows(d => d.EmailLogs.Count(e => e.TemplateType == EmailTemplateTypes.MembershipRenewal && e.RecipientId == ahead)) == 1, "six PCs signing in together: 1 reminder");
    var mailId = Guid.Empty;
    using (var db = dbs.Branch()) mailId = db.EmailLogs.Single(e => e.TemplateType == EmailTemplateTypes.MembershipRenewal && e.RecipientId == ahead).EmailId;
    var mailQueue = new EmailQueueService(dbs, desk);
    Check(mailQueue.Discard(mailId).Succeeded && autoDrafts.GenerateDue() == 0, "a discarded draft is not drafted again");
    var runMail = autoDrafts.Run();
    Check(runMail.NoAddress > 0, $"{runMail.NoAddress} due emails have no address: counted, not drafted");
    var dueCharge = Guid.Empty;
    using (var db = dbs.Branch()) { var c = new Charge { AthleteId = ahead, ChargeType = "WalkIn", Amount = 250, Status = "Unpaid", DueDate = today.AddDays(2) }; db.Charges.Add(c); db.SaveChanges(); dueCharge = c.ChargeId; }
    autoDrafts.GenerateDue(); autoDrafts.GenerateDue();
    Check(Rows(d => d.EmailLogs.Count(e => e.TemplateType == EmailTemplateTypes.PaymentDue && e.SourceKey == $"due:{dueCharge:N}")) == 1, "payment due in 2 days: one reminder");
    var leads = new LeadService(dbs, admin);
    Guid lead;
    using (Clock.Freeze(At(today.AddDays(-8))))
        lead = leads.Save(new LeadFormModel { FirstName = "Quiet", LastName = "Lead", Email = "quiet@example.com", Source = "Facebook", InquiryReasonId = (Guid)lk.InquiryReasonOptions()[0].Value!, AssignedTo = deskId }).Value;
    autoDrafts.GenerateDue();
    Check(Rows(d => d.EmailLogs.Count(e => e.TemplateType == EmailTemplateTypes.LeadFollowUp && e.RecipientId == lead)) == 1, "a lead untouched for 5+ days: one follow-up");
    Guid basicCharge;
    using (var db = dbs.Branch()) { var c = new Charge { AthleteId = ahead, ChargeType = "WalkIn", Amount = 250, Status = "Unpaid", DueDate = today.AddDays(1) }; db.Charges.Add(c); db.SaveChanges(); basicCharge = c.ChargeId; }
    new EmailAutomationService(dbs, basicAdmin).GenerateDue();
    Check(Rows(d => d.EmailLogs.Count(e => e.SourceKey == $"due:{basicCharge:N}")) == 0, "a Basic club does not draft Standard emails");
    autoDrafts.GenerateDue();
    Check(Rows(d => d.EmailLogs.Count(e => e.SourceKey == $"due:{basicCharge:N}")) == 1, "a Standard club does, for the same charge");

    // ------------------------------------------------------------------ sending through the API
    Section("19. Sending through NTA.API (file mode)");
    var config = new Dictionary<string, string> { ["MasterLocal"] = Cs("NTA_T_L2_MasterLocal"), ["MasterCloud"] = Cs("NTA_T_L2_MasterCloud"), ["CloudT"] = Cs("NTA_T_L2_Cloud") };
    var master = new MasterDatabases(k => config.GetValueOrDefault(k));
    master.MigrateLocal();
    MasterSeeder.Seed(master);
    var provAuth = new ProviderAuthService(master);
    provAuth.CreateFirstAdmin("owner@nta.dev", "Gym#Key2468", "Gym#Key2468");
    var provider = provAuth.Login("owner@nta.dev", "Gym#Key2468").Value!;
    var tenants = new TenantAdminService(master, provider);
    var tenant = tenants.Create(new NewTenantModel { Code = "tenant-l", Name = "Lab Club", ContactEmail = "club@example.com", Tier = "Standard", PaidUntil = today.AddMonths(1), MainBranchName = "Main Branch", CloudCredentialKey = "CloudT" });
    var mainBranchId = tenants.Get(tenant.Value).Value!.Branches.Single(b => b.IsMain).BranchId;
    var key = tenants.IssueKey(mainBranchId).Value!.Key;
    tenants.ApplyCloudSchema(tenant.Value);
    new MasterSyncService(master).PushToCloud();
    const string Api = "http://localhost:5098";
    async Task StartApi(params (string, string)[] settings)
    {
        try { api?.Kill(true); api?.WaitForExit(5000); } catch { }
        var psi = new ProcessStartInfo("dotnet", $@"bin\Debug\net10.0\NTA.API.dll --urls {Api}") { WorkingDirectory = @"C:\Users\63960\source\repos\NTA.API", UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
        psi.Environment["ConnectionStrings__MasterCloud"] = config["MasterCloud"];
        psi.Environment["ConnectionStrings__CloudT"] = config["CloudT"];
        psi.Environment["ASPNETCORE_ENVIRONMENT"] = "Production";   // never reads User Secrets
        foreach (var (k, v) in settings) psi.Environment[k.StartsWith("Photos__") ? k : "Email__" + k] = v;
        api = Process.Start(psi)!;
        api.OutputDataReceived += (_, _) => { }; api.ErrorDataReceived += (_, e) => { if (!string.IsNullOrEmpty(e.Data)) Console.WriteLine("   API ERR: " + e.Data); };
        api.BeginOutputReadLine(); api.BeginErrorReadLine();
        using var http = new HttpClient();
        for (var i = 0; i < 60; i++) { try { if ((await http.GetAsync(Api)).IsSuccessStatusCode) return; } catch { } await Task.Delay(500); }
    }
    var cloud = new CloudApi(Api);
    var bdb = new CrmsDatabases(Cs("NTA_T_L2_Branch"));
    bdb.Migrate();
    var lic = new LicenceService(bdb, cloud, new FakeProtector());
    await StartApi();
    var act = await lic.ActivateAsync(key, "Probe#1234");
    Check(act.Succeeded, "branch activated " + act.ErrorText);
    var bl = lic.LoadLocal()!;
    Guid bAdminId; using (var db = bdb.Branch()) bAdminId = db.Users.First(u => u.Role == UserRoles.Admin).UserId;
    var bAdmin = new UserSession(bAdminId, "Admin", UserRoles.Admin, bl.BranchId, bl.BranchName, true, bl.CompanyName, bl.ToSnapshot());
    var bsvc = new AthleteService(bdb, bAdmin);
    Guid RegisterB(string first, string? email)
    {
        var m = bsvc.NewAthlete(bsvc.LoadLookups());
        m.FirstName = first; m.LastName = "Reyes"; m.Birthdate = new DateOnly(2000, 1, 1); m.Gender = "Female"; m.WeightKg = 50; m.Specialization = "Both"; m.EmergencyContact = "Mom 0917 123 4567"; m.Email = email; m.EmailOptIn = email is not null;
        m.MembershipPlanId = (Guid)bsvc.LoadLookups().MembershipPlanOptions()[0].Value!; m.PaymentMethod = "Cash"; m.PaymentDate = today; m.AmountTendered = 1200;
        return bsvc.Register(m).Value;
    }
    var mailA = RegisterB("Anna", "anna@example.com");
    var mailB = RegisterB("Bea", "bea@example.com");
    var mailC = RegisterB("Cara", "cara@example.com");
    Guid MailOf(Guid athlete) { using var db = bdb.Branch(); return db.EmailLogs.Single(e => e.RecipientId == athlete && e.TemplateType == EmailTemplateTypes.Welcome).EmailId; }
    EmailLog Mail(Guid id) { using var db = bdb.Branch(); return db.EmailLogs.AsNoTracking().Single(e => e.EmailId == id); }
    var q = new EmailQueueService(bdb, bAdmin);
    var sender = new EmailSendingService(bdb, bAdmin, cloud, lic);
    var mA = MailOf(mailA);
    Check((await sender.SendAsync(mA)).Outcome == EmailSendOutcome.Blocked, "a draft can't be sent before it is approved");
    var injected = q.Approve(mA, "Welcome\r\nBcc: x@evil.test", "Hello Anna");
    Check(!injected.Succeeded && injected.ErrorText.Contains("line breaks"), "a line break in the subject (a hidden Bcc) is refused at approval: " + injected.ErrorText);
    Check(q.Approve(mA, "Welcome", "Hello Anna").Succeeded, "approved");
    var disabled = await sender.SendAsync(mA);
    Check(disabled.Outcome == EmailSendOutcome.NotSent && Mail(mA).Status == "Approved", "Disabled (the default): nothing is sent, it stays approved. " + disabled.Message);
    await StartApi(("Mode", "Smtp"), ("Smtp__User", "nobody@example.com"), ("Smtp__Password", "x"), ("Smtp__Host", "127.0.0.1"), ("Smtp__Port", "1"));
    var closed = await sender.SendAsync(mA);
    Check(closed.Outcome == EmailSendOutcome.NotSent && closed.Message.Contains("RedirectAllTo"), "Smtp without a redirect fails closed: " + closed.Message);
    await StartApi(("Mode", "File"), ("FileFolder", mailFolder), ("DailyCapPerClub", "3"));
    var sent = await sender.SendAsync(mA);
    Check(sent.Outcome == EmailSendOutcome.Sent && Mail(mA) is { Status: "Sent", ToAddress: "anna@example.com", SendAttempts: 3 } && Directory.GetFiles(mailFolder).Length == 1, "File mode: sent, one file. " + sent.Message);
    var eml = File.ReadAllText(Directory.GetFiles(mailFolder)[0]);
    Check(eml.Contains("Lab Club") && eml.Contains("Reply-To: Lab Club <club@example.com>") && eml.Contains("anna@example.com") && !eml.Split("\r\n\r\n")[0].Contains("\nBcc:"), "From shows the club, replies go to the club, and a line break in the subject can't add a header");
    using (var db = bdb.Branch()) { var e = db.EmailLogs.Single(x => x.EmailId == mA); e.Status = "Sending"; db.SaveChanges(); }
    var repeat = await sender.SendAsync(mA);
    Check(repeat.Outcome == EmailSendOutcome.Sent && repeat.Message.Contains("already sent") && Directory.GetFiles(mailFolder).Length == 1, "a repeat after a lost answer: 'already sent', no second file");
    var mB = MailOf(mailB);
    q.Approve(mB, "Hi", "Hello Bea");
    using (var db = bdb.Branch()) { db.Athletes.Single(a => a.AthleteId == mailB).EmailOptIn = false; db.SaveChanges(); }
    Check((await sender.SendAsync(mB)).Outcome == EmailSendOutcome.Blocked && Mail(mB).Status == "Approved", "an athlete who opted out since is refused at send time");
    using (var db = bdb.Branch()) { db.Athletes.Single(a => a.AthleteId == mailB).EmailOptIn = true; db.SaveChanges(); }
    var mC = MailOf(mailC);
    q.Approve(mC, "Hi", "Hello Cara");
    using (var db = bdb.Branch())
    {
        db.EmailLogs.Add(new EmailLog { RecipientType = "Athlete", RecipientId = mailC, TemplateType = EmailTemplateTypes.MembershipRenewal, Status = "Approved", Subject = "s", Body = "b", SourceKey = $"expiring:{today.AddDays(-400):yyyyMMdd}" });
        db.SaveChanges();
    }
    var all = await sender.SendAllApprovedAsync();
    Check(all is { Sent: 2, Skipped: 1 } && Directory.GetFiles(mailFolder).Length == 3, "Send all approved: 2 sent, 1 left to check (no longer applies). " + all.Message);
    Guid stale; using (var db = bdb.Branch()) stale = db.EmailLogs.Single(e => e.SourceKey!.StartsWith("expiring:")).EmailId;
    Check((await sender.SendAsync(stale)).Outcome == EmailSendOutcome.NeedsConfirmation && q.Get(stale).Value!.Warning is not null, "a reason that no longer holds asks first: " + q.Get(stale).Value!.Warning);
    var capped = await sender.SendAsync(stale, confirmed: true);
    Check(capped.Outcome == EmailSendOutcome.Failed && capped.Message.Contains("limit of 3") && Mail(stale) is { Status: "Failed" } failedMail && failedMail.LastError!.Contains("limit"), "the daily cap: failed with the reason, can be retried");
    Check(q.List(new EmailFilter { Status = "Failed" }).Single().Note.Contains("limit") && q.Get(stale).Value! is { CanSend: true, CanDiscard: true }, "shown with the reason");
    using (var db = bdb.Branch()) Check(new[] { "EmailApprove", "EmailSend", "EmailFail" }.All(a => db.AuditLogs.Any(x => x.ActionType == a)), "approve, send and fail are audited");
    using (var mdb = new SqlConnection(Cs("NTA_T_L2_MasterCloud")))
    {
        mdb.Open();
        var details = (string)new SqlCommand("SELECT STRING_AGG(Details, ' ') FROM SystemLogs WHERE LogType = 'Email'", mdb).ExecuteScalar();
        Check(!details.Contains("anna@") && !details.Contains("Hello"), "the provider's log holds ids and outcomes only, no addresses or text");
    }
    await StartApi(("Mode", "File"), ("FileFolder", mailFolder), ("RedirectAllTo", "test.inbox@example.com"));
    Check((await sender.SendAsync(stale, confirmed: true)).Outcome == EmailSendOutcome.Sent, "retried after the cap");
    var redirected = File.ReadAllText(Path.Combine(mailFolder, $"{stale:N}.eml"));
    Check(redirected.Contains("To: test.inbox@example.com") && redirected.Contains("cara@example.com") && !redirected.Contains("\nTo: Cara"), "redirect: goes to the test inbox, the subject names the intended recipient");
    api!.Kill(true); api.WaitForExit(5000);
    var mD = Guid.Empty;
    var dana = RegisterB("Dana", "dana@example.com");
    mD = MailOf(dana);
    q.Approve(mD, "Hi", "Hello");
    Check((await sender.SendAsync(mD)).Outcome == EmailSendOutcome.NotSent && Mail(mD).Status == "Approved", "offline: stays approved, can be sent later");
    Check(q.MarkSent(mD).Succeeded && Mail(mD).ProviderMessageId == "manual", "sent by hand: marked");

    // ------------------------------------------------------------------ sync
    Section("20. Sync of the new tables");
    await StartApi();
    var syncTests = new PromotionTestService(bdb, bAdmin);
    var st = syncTests.Create(TestForm("Sync test", today.AddDays(5)), [new PromotionPick(mailA, "demo"), new PromotionPick(mailB, "demo")]);
    Check(st.Succeeded, "test in the branch " + st.ErrorText);
    var sync = new CloudSyncService(bdb, cloud, lic);
    var r1 = await sync.PushAsync();
    var pa = syncTests.Get(st.Id).Value!.Participants[0];
    syncTests.Withdraw(pa.ParticipantId, "sick");
    syncTests.AddParticipants(st.Id, [new PromotionPick(pa.AthleteId, "back")]);
    var feeNow = syncTests.Get(st.Id).Value!.Participants.Single(p => p.AthleteId == pa.AthleteId).FeeChargeId;
    new PaymentService(bdb, bAdmin).CollectFees(new CollectFeesModel { ChargeIds = [feeNow!.Value], PaymentMethod = "Cash", PaymentDate = today, AmountTendered = 850 });
    syncTests.Withdraw(pa.ParticipantId, "out", refund: true, refundMethod: "Cash");
    new InventoryService(bdb, bAdmin).Save(new InventoryItemModel { Name = "Paddles", OpeningStock = 4 });
    using (var db = bdb.Branch()) foreach (var a in db.Athletes.ToList()) { a.EnrollmentDate = today.AddDays(-30); }
    new RetentionService(bdb, bAdmin).Refresh();
    var r2 = await sync.PushAsync();
    Check(r1.State == SyncState.Synced && r2 is { State: SyncState.Synced, Pending: 0 }, $"pushed ({r1.Pushed} + {r2.Pushed}), remove-then-re-add included. {r1.Message} / {r2.Message}");
    using (var c = new SqlConnection(Cs("NTA_T_L2_Cloud")))
    {
        c.Open();
        int N(string sql) => (int)new SqlCommand(sql, c).ExecuteScalar();
        Check(N("SELECT COUNT(*) FROM PromotionTestEvents") == 1 && N("SELECT COUNT(*) FROM PromotionTestParticipants WHERE Result = 'Withdrawn'") == 1 && N("SELECT COUNT(*) FROM Refunds") == 1 && N("SELECT COUNT(*) FROM EquipmentMovements") == 1
              && N("SELECT COUNT(*) FROM PromotionTestEvents WHERE StartTime = '09:00'") == 1, "tests, participants, refunds, movements and the start time are in the cloud");
        Check(N("SELECT COUNT(*) FROM Charges WHERE Description = 'Promotion test: Sync test'") == 3, "with the charges' descriptions");
    }

    // ------------------------------------------------------------------ the migration itself
    Section("21. Upgrading a Lab 1 database");
    var old = new CrmsDatabases(Cs("NTA_T_L2_Old"));
    using (var db = CrmsDbContextFactory.CreateBranchForSync(Cs("NTA_T_L2_Old"))) db.Database.Migrate("20261122112643_RevenueTracking");
    using (var c = new SqlConnection(Cs("NTA_T_L2_Old")))
    {
        c.Open();
        void X(string sql) => new SqlCommand(sql, c).ExecuteNonQuery();
        X("INSERT INTO BeltRanks (BeltRankId, Name, SortOrder, RequiredSessions, CreatedAt, UpdatedAt, IsDeleted) VALUES (NEWID(), 'White', 1, 20, '2026-01-01', '2026-01-01', 0), (NEWID(), 'Brown Belt', 6, 30, '2026-01-01', '2026-01-01', 0), (NEWID(), 'Red', 7, 40, '2026-01-01', '2026-01-01', 0)");
        X("INSERT INTO RiskRuleConfigs (RuleId, RuleType, ThresholdValue, CreatedAt, UpdatedAt, IsDeleted) VALUES (NEWID(), 'NoAttendanceDays', 7, '2026-01-01', '2026-01-01', 0)");
    }
    old.Migrate();
    using (var db = CrmsDbContextFactory.CreateBranchForSync(Cs("NTA_T_L2_Old")))
    {
        var b = db.BeltRanks.ToDictionary(x => x.Name);
        Check(b["White"].CompetitionLevel == "Novice" && b["Red"].CompetitionLevel == "Advanced" && b["Brown Belt"].CompetitionLevel is null && b["White"].UpdatedAt == new DateTime(2026, 1, 1), "existing belts get their level by name; a renamed one stays empty; UpdatedAt untouched");
        Check(db.RiskRuleConfigs.Single().IsActive, "existing triggers stay on");
    }

    // ------------------------------------------------------------------ audit fixes (2026-11-29)
    Section("22. Audit fixes: memberships");
    var adminPay = new PaymentService(dbs, admin);
    var deskPay = new PaymentService(dbs, desk);
    var refunder = new RefundService(dbs, admin);
    Guid Monthly(string name, int daysAgo = 10, bool pay = true)
    {
        using var _ = Clock.Freeze(At(today.AddDays(-daysAgo), 9));
        var svc = new AthleteService(dbs, admin);
        var m = svc.NewAthlete(svc.LoadLookups());
        m.FirstName = name; m.LastName = "Audit"; m.Birthdate = AppClock.Today.AddYears(-20); m.Gender = "Female"; m.WeightKg = 55; m.Specialization = "Sparring"; m.EmergencyContact = "Mom 0917 123 4567";
        m.MembershipPlanId = monthly; m.CollectPaymentNow = pay; m.PaymentMethod = "Cash"; m.PaymentDate = AppClock.Today; m.AmountTendered = 1200;
        var r = svc.Register(m);
        if (!r.Succeeded) throw new Exception(r.ErrorText);
        return r.Value;
    }
    List<Charge> MembershipCharges(Guid id) { using var db = dbs.Branch(); return db.Charges.AsNoTracking().Where(c => c.AthleteId == id && c.ChargeType == "Membership").OrderBy(c => c.CreatedAt).ToList(); }
    // 1. an edit never grants time
    var au1 = Monthly("Edit", daysAgo: 60);
    var e1Before = Get(au1);
    var e1Form = new AthleteService(dbs, manager).Get(au1).Value!;
    e1Form.MembershipStartDate = today; e1Form.MembershipPlanId = (Guid)lk.MembershipPlanOptions()[3].Value!; e1Form.ContactNumber = "09170000000";
    Check(new AthleteService(dbs, manager).Update(e1Form).Succeeded && Get(au1) is var e1After && e1After.MembershipExpiryDate == e1Before.MembershipExpiryDate
          && e1After.MembershipPlanId == e1Before.MembershipPlanId && e1After.ContactNumber == "09170000000",
          $"#1 a Manager's edit saves the details but not the membership: expiry stays {e1Before.MembershipExpiryDate}, plan unchanged");
    Check(MembershipCharges(au1).Single() is { PeriodStart: { } ps, PeriodEnd: { } pe } && ps == today.AddDays(-60) && pe == today.AddDays(-60).AddMonths(1), "#1 the registration charge records the period it bought");
    Check(!new AthleteService(dbs, manager).CorrectMembershipStart(au1, today.AddDays(-50), "typo").Succeeded, "#1 only an Admin corrects membership dates");
    Check(!new AthleteService(dbs, admin).CorrectMembershipStart(au1, today.AddDays(-50), " ").Succeeded, "#1 ...with a reason");
    Check(new AthleteService(dbs, admin).CorrectMembershipStart(au1, today.AddDays(-50), "typed the wrong start").Succeeded
          && Get(au1).MembershipExpiryDate == today.AddDays(-50).AddDays(today.AddDays(-60).AddMonths(1).DayNumber - today.AddDays(-60).DayNumber)
          && Rows(d => d.AuditLogs.Count(a => a.ActionType == "MembershipCorrect" && a.EntityId == au1)) == 1,
          $"#1 Admin correction moves the period, keeping its length; expiry follows ({Get(au1).MembershipExpiryDate}); audited");
    adminPay.RecordPayment(new PaymentFormModel { AthleteId = au1, NewChargeType = "Membership", MembershipPlanId = monthly, NewChargeAmount = 1200, PaymentMethod = "Cash", AmountTendered = 1200, PaymentDate = today });
    Check(!new AthleteService(dbs, admin).CorrectMembershipStart(au1, today.AddDays(-90), "Entered by mistake").Succeeded, "#1 a correction can't overlap the previous period");
    var renewal1 = MembershipCharges(au1).Last();
    Check(renewal1.PeriodStart == renewal1.DueDate && renewal1.PeriodEnd == renewal1.PeriodStart!.Value.AddMonths(1) && Get(au1).MembershipExpiryDate == renewal1.PeriodEnd, "#1 a renewal records its period, and the expiry is its end");
    using (var db = dbs.Branch()) Check(adminPay.VoidCharge(db.Charges.Where(c => c.ChargeId == renewal1.ChargeId).Select(c => c.ChargeId).Single(), "Typed twice").Succeeded == false, "a paid renewal can't be voided as a charge");

    // 3. cancelling with an unpaid running period
    var un1 = Monthly("Unpaid", pay: false);
    Check(refunder.PreviewMembership(un1).Value!.UnpaidRunning == 1200, "#3 the preview shows the unpaid ₱1,200 of the running period");
    Check(refunder.CancelMembership(new CancelMembershipModel { AthleteId = un1, Reason = "moved away" }).Succeeded && MembershipCharges(un1).Single().Status == "Void", "#3 cancelled: the unpaid running charge is cancelled with it (default)");
    adminPay.RecordPayment(new PaymentFormModel { AthleteId = un1, NewChargeType = "Membership", MembershipPlanId = monthly, NewChargeAmount = 1200, PaymentMethod = "Cash", AmountTendered = 1200, PaymentDate = today });
    Check(new AttendanceService(dbs, desk).Preview(un1).Value!.WillBeAllowed, "#3 ...so a new renewal is let in (was denied for the old balance)");
    var un2 = Monthly("Owes", pay: false);
    refunder.CancelMembership(new CancelMembershipModel { AthleteId = un2, Reason = "left owing", KeepUnpaidOwed = true });
    Check(MembershipCharges(un2).Single() is { Status: "Unpaid", CancelledOn: not null }, "#3 kept as owed when the Admin chooses so");

    // 4. a cancelled period is never turned into a debt by a void
    var vo1 = Monthly("Voidcancel");
    refunder.CancelMembership(new CancelMembershipModel { AthleteId = vo1, Reason = "quit" });
    Guid v1Pay; using (var db = dbs.Branch()) v1Pay = db.Payments.Single(p => p.Charge!.AthleteId == vo1).PaymentId;
    var v1Void = adminPay.VoidPayment(v1Pay, "mistake");
    Check(!v1Void.Succeeded && v1Void.ErrorText.Contains("cancelled") && MembershipCharges(vo1).Single().Status == "Paid", "#4 voiding the payment of a cancelled period is refused: " + v1Void.ErrorText);

    // 7. the refund follows what was bought, not the plan as edited later
    var pl7 = Monthly("Quarter");
    var max7 = refunder.PreviewMembership(pl7).Value!.Periods.Single().MaximumRefund;
    var monthlyPlan = catalog.Get(CatalogKinds.Plans, monthly).Value!;
    monthlyPlan.Number1 = 6; catalog.Save(monthlyPlan);
    var max7After = refunder.PreviewMembership(pl7).Value!.Periods.Single().MaximumRefund;
    monthlyPlan.Number1 = 1; catalog.Save(monthlyPlan);
    Check(max7 == max7After && Get(pl7).MembershipExpiryDate == today.AddDays(-10).AddMonths(1), $"#7 the plan edited to 6 months: max refund stays {max7:N2} ({max7After:N2}), expiry unchanged");

    // 11. received-at dates
    var la1 = Monthly("Late");
    PaymentFormModel WalkIn(DateOnly on, string? why = null) => new() { AthleteId = la1, NewChargeType = "WalkIn", NewChargeAmount = 250, PaymentMethod = "Cash", AmountTendered = 250, PaymentDate = on, LateReason = why };
    Check(!adminPay.RecordPayment(WalkIn(today.AddDays(-11), "paper receipt")).Succeeded, "#11 not before the athlete enrolled");
    var l1Get = Get(la1);
    using (var db = dbs.Branch()) { db.Athletes.Single(a => a.AthleteId == la1).EnrollmentDate = today.AddYears(-1); db.SaveChanges(); }
    Check(deskPay.RecordPayment(WalkIn(today.AddDays(-7))).Succeeded, "#11 up to 7 days back: anyone");
    var late8 = deskPay.RecordPayment(WalkIn(today.AddDays(-8)));
    Check(!late8.Succeeded && late8.ErrorText.Contains("Admin"), "#11 8 days back: Desk Staff refused: " + late8.ErrorText);
    Check(!adminPay.RecordPayment(WalkIn(today.AddDays(-8))).Succeeded, "#11 ...an Admin needs a reason");
    var late8ok = adminPay.RecordPayment(WalkIn(today.AddDays(-8), "paper receipts after a power outage"));
    Check(late8ok.Succeeded && Rows(d => d.AuditLogs.Count(a => a.EntityId == late8ok.Value!.PaymentId && a.Details!.Contains("power outage"))) == 1, "#11 ...and the reason is in the audit log");

    // 16. stored status is refreshed at start-up
    using (var db = dbs.Branch()) { db.Athletes.Single(a => a.AthleteId == au1).MembershipStatus = "Active"; db.Athletes.Single(a => a.AthleteId == la1).MembershipStatus = "Active"; db.SaveChanges(); }
    using (var db = dbs.Branch()) db.Database.ExecuteSqlRaw("UPDATE Athletes SET MembershipStatus = 'Active' WHERE AthleteId = {0}", vo1);
    AthleteService.RefreshCategories(dbs);
    Check(Get(vo1).MembershipStatus == "Expired", "#16 a stored 'Active' on an ended membership is corrected at start-up");

    // 15. a void and a refund of the same payment at the same moment: exactly one wins
    var raceWins = 0;
    for (var i = 0; i < 4; i++)
    {
        var who = Register("Race" + (char)('A' + i), "Audit", on: today.AddDays(-40), months: 12);
        var race = tour.Create(TourForm("Race Cup " + i, today.AddDays(10)), [new RosterPick(who)]);
        var raceEntry = tour.Get(race.Id).Value!.Entries.Single();
        adminPay.CollectFees(new CollectFeesModel { ChargeIds = [raceEntry.FeeChargeId!.Value], PaymentMethod = "Cash", PaymentDate = today, AmountTendered = 1500 });
        new TournamentService(dbs, admin).Withdraw(raceEntry.RosterId, "injured");
        Guid racePay; using (var db = dbs.Branch()) racePay = db.Payments.Single(p => p.ChargeId == raceEntry.FeeChargeId && !p.IsVoided).PaymentId;
        var go = new ManualResetEventSlim();
        var voidTask = Task.Run(() => { go.Wait(); return new PaymentService(dbs, admin).VoidPayment(racePay, "race"); });
        var refundTask = Task.Run(() => { go.Wait(); return new RefundService(dbs, admin).RefundEventFee(raceEntry.FeeChargeId!.Value, "Cash", "race"); });
        go.Set();
        Task.WaitAll(voidTask, refundTask);
        using var db2 = dbs.Branch();
        var voided = db2.Payments.Single(p => p.PaymentId == racePay).IsVoided;
        var refunded = db2.Refunds.Any(r => r.PaymentId == racePay);
        if (voidTask.Result.Succeeded != refundTask.Result.Succeeded && voided != refunded) raceWins++;
    }
    Check(raceWins == 4, $"#15 void vs refund of one payment at the same moment, 4 rounds: exactly one wins every time ({raceWins}/4)");

    Section("23. Audit fixes: events");
    // 2. cancelling a membership with open entries
    var cx2 = Register("Leaver", "Audit", on: today.AddDays(-40), months: 12);
    var c2Kept = Register("Keeper", "Audit", on: today.AddDays(-40), months: 12);
    var c2Cup = tour.Create(TourForm("Leaver Cup", today.AddDays(12)), [new RosterPick(cx2), new RosterPick(c2Kept)]);
    var c2Test = tests.Create(TestForm("Leaver test", today.AddDays(12)), [new PromotionPick(cx2, "demo")]);
    var c2Entry = tour.Get(c2Cup.Id).Value!.Entries.Single(e => e.AthleteId == cx2);
    adminPay.CollectFees(new CollectFeesModel { ChargeIds = [c2Entry.FeeChargeId!.Value], PaymentMethod = "Cash", PaymentDate = today, AmountTendered = 1500 });
    var c2Preview = refunder.PreviewMembership(cx2).Value!;
    Check(c2Preview.OpenEntries.Count == 2 && c2Preview.OpenEntries.Any(t => t.Contains("Leaver Cup") && t.Contains("fee paid")), "#2 the cancel preview lists the open entries: " + string.Join(" | ", c2Preview.OpenEntries));
    Check(refunder.CancelMembership(new CancelMembershipModel { AthleteId = cx2, Reason = "quit the club", RefundMethod = "Cash" }).Succeeded, "#2 cancelled");
    var c2CupAfter = tour.Get(c2Cup.Id).Value!;
    var c2TestAfter = tests.Get(c2Test.Id).Value!;
    Check(c2CupAfter.Entries.Single(e => e.AthleteId == cx2).Payment == "Refunded" && c2TestAfter.Participants.Single().ResultCode == "Withdrawn"
          && c2TestAfter.Participants.Single().Payment.Contains("cancelled", StringComparison.OrdinalIgnoreCase),
          $"#2 ...withdrawn from both: paid tournament fee refunded ({c2CupAfter.Entries.Single(e => e.AthleteId == cx2).Payment}), unpaid test fee cancelled ({c2TestAfter.Participants.Single().Payment})");
    var cx3 = Register("Stayer", "Audit", on: today.AddDays(-40), months: 12);
    var c3Cup = tour.Create(TourForm("Stayer Cup", today.AddDays(12)), [new RosterPick(cx3)]);
    var c3Test = tests.Create(TestForm("Stayer test", today.AddDays(1)), [new PromotionPick(cx3, "demo")]);
    refunder.CancelMembership(new CancelMembershipModel { AthleteId = cx3, Reason = "quit", WithdrawFromEvents = false });
    new TournamentService(dbs, manager).AllowUnpaid(c3Cup.Id, tour.Get(c3Cup.Id).Value!.Entries.Select(e => e.RosterId).ToList(), "pays later");
    var c3Submit = tour.Submit(c3Cup.Id);
    Check(!c3Submit.Succeeded && c3Submit.ErrorText.Contains("left the club"), "#2 kept on the roster: submitting is refused while a member who left is on it: " + c3Submit.ErrorText);
    Check(tour.Get(c3Cup.Id).Value!.Entries.Single().Problems.Contains("left the club"), "#2 ...and the roster says so");
    BulkResult c3Pass, c3Absent;
    using (Clock.Freeze(At(today.AddDays(1), 12)))
    {
        var parts = tests.Get(c3Test.Id).Value!.Participants;
        c3Pass = tests.RecordResults(c3Test.Id, parts.Select(p => new TestResultInput(p.ParticipantId, "Passed", null, "allowed")).ToList());
        c3Absent = tests.RecordResults(c3Test.Id, parts.Select(p => new TestResultInput(p.ParticipantId, "Absent")).ToList());
    }
    Check(!c3Pass.Succeeded && c3Absent.Succeeded && Get(cx3).BeltRankId == Belt("White").BeltRankId, "#2 a member who left can't pass or fail a test (Absent is fine): " + c3Pass.ErrorText);
    // suspended
    var su2 = Register("Suspended", "Audit", on: today.AddDays(-40), months: 12);
    var s2Cup = tour.Create(TourForm("Suspended Cup", today.AddDays(12)), [new RosterPick(su2)]);
    new AthleteService(dbs, admin).SetSuspended(su2, true, "discipline");
    new TournamentService(dbs, manager).AllowUnpaid(s2Cup.Id, tour.Get(s2Cup.Id).Value!.Entries.Select(e => e.RosterId).ToList(), "pays later");
    var s2Submit = tour.Submit(s2Cup.Id);
    Check(!s2Submit.Succeeded && s2Submit.ErrorText.Contains("suspended"), "#2 a suspended member blocks the submission too: " + s2Submit.ErrorText);
    new AthleteService(dbs, admin).SetSuspended(su2, false, null);
    Check(tour.Submit(s2Cup.Id).Succeeded, "#2 ...reinstated: it submits");
    var su3 = Register("Suspendedtwo", "Audit", on: today.AddDays(-40), months: 12);
    var s3Cup = tour.Create(TourForm("Suspended Cup 2", today.AddDays(12)), [new RosterPick(su3)]);
    Check(new AthleteService(dbs, admin).OpenEventEntries(su3).Count == 1 && new AthleteService(dbs, admin).SetSuspended(su3, true, "discipline", withdrawFromEvents: true).Succeeded
          && tour.Get(s3Cup.Id).Value!.Entries.Single().Problems.Contains("Withdrawn"), "#2 suspending can withdraw the athlete from open events at the same time");

    // 5. cancelling an event long after it took place
    var au5 = Register("Went", "Audit", on: today.AddDays(-40), months: 12);
    TournamentFormModel Soon(string name) { var f = TourForm(name, today.AddDays(2)); f.RegistrationDeadline = today; return f; }   // a deadline not in the past
    var au5Cup = tour.Create(Soon("Old Cup"), [new RosterPick(au5)]);
    var e5Cup2 = tour.Create(Soon("Old Cup 2"), []);
    Check(au5Cup.Succeeded && e5Cup2.Succeeded, "#5 two events in two days " + au5Cup.ErrorText + e5Cup2.ErrorText);
    using (Clock.Freeze(At(today.AddDays(6), 12)))
        Check(!new TournamentService(dbs, admin).Cancel(au5Cup.Id, "never mind").Succeeded, "#5 4 days after the event: can't be cancelled any more");
    using (Clock.Freeze(At(today.AddDays(5), 12)))
        Check(new TournamentService(dbs, admin).Cancel(e5Cup2.Id, "did not take place").Succeeded, "#5 3 days after: an Admin can still cancel it");
    var e5Test = tests.Create(TestForm("Old test", today.AddDays(2)), []);
    using (Clock.Freeze(At(today.AddDays(6), 12)))
        Check(!new PromotionTestService(dbs, admin).Cancel(e5Test.Id, "Entered by mistake").Succeeded, "#5 the same for tests");

    // 8. an absent athlete's unpaid fee can be written off
    var ab8 = Register("Absent", "Audit", on: today.AddDays(-40), months: 12);
    var a8Test = tests.Create(TestForm("Absent test", today.AddDays(1)), [new PromotionPick(ab8, "demo")]);
    using (Clock.Freeze(At(today.AddDays(1), 12)))
        tests.RecordResults(a8Test.Id, tests.Get(a8Test.Id).Value!.Participants.Select(p => new TestResultInput(p.ParticipantId, "Absent")).ToList());
    var a8Row = tests.Get(a8Test.Id).Value!.Participants.Single();
    Check(!new PromotionTestService(dbs, manager).Waive(a8Row.ParticipantId, "didn't come").Succeeded && new PromotionTestService(dbs, admin).Waive(a8Row.ParticipantId, "didn't come").Succeeded
          && tests.Get(a8Test.Id).Value!.Participants.Single().Payment == "Waived", "#8 after the test, an Admin can waive an absent athlete's unpaid fee");
    var ab9 = Register("Absenttwo", "Audit", on: today.AddDays(-40), months: 12);
    var a9Test = tests.Create(TestForm("Absent test 2", today.AddDays(1)), [new PromotionPick(ab9, "demo")]);
    using (Clock.Freeze(At(today.AddDays(1), 12)))
        tests.RecordResults(a9Test.Id, tests.Get(a9Test.Id).Value!.Participants.Select(p => new TestResultInput(p.ParticipantId, "Absent")).ToList());
    Check(adminPay.VoidCharge(tests.Get(a9Test.Id).Value!.Participants.Single().FeeChargeId!.Value, "didn't come").Succeeded, "#8 ...or void it in Payments");

    // 9. refunded, then added again: the event keeps the refund in its totals
    var re9 = Register("Again", "Audit", on: today.AddDays(-40), months: 12);
    var r9Cup = tour.Create(TourForm("Again Cup", today.AddDays(10)), [new RosterPick(re9)]);
    var r9Entry = tour.Get(r9Cup.Id).Value!.Entries.Single();
    adminPay.CollectFees(new CollectFeesModel { ChargeIds = [r9Entry.FeeChargeId!.Value], PaymentMethod = "Cash", PaymentDate = today, AmountTendered = 1500 });
    new TournamentService(dbs, admin).Withdraw(r9Entry.RosterId, "injured", refund: true);
    tour.AddEntries(r9Cup.Id, [new RosterPick(re9)]);
    var r9Money = tour.Get(r9Cup.Id).Value!.Money;
    using (var db = dbs.Branch())
        Check(r9Money.Refunded == 1500 && r9Money.Owed == 1 && db.Charges.Count(c => c.TournamentId == r9Cup.Id) == 2, $"#9 refunded then re-added: the event shows refunded {r9Money.Refunded:N2} and the new unpaid fee; both fees carry the event");

    // 10 and 17. retention
    var leftAthlete = Register("Gone", "Audit", on: today.AddDays(-40), months: 12);
    var oldTimer = Register("Long", "Gone", on: today.AddDays(-400), months: 1);
    refunder.CancelMembership(new CancelMembershipModel { AthleteId = leftAthlete, Reason = "moved abroad" });
    using (Clock.Freeze(At(today.AddDays(9), 9))) new RetentionService(dbs, manager).Refresh();
    Check(Rows(d => d.RetentionFlags.Count(f => f.AthleteId == leftAthlete)) == 0, "#10 a member who cancelled is not flagged at risk");
    Check(Rows(d => d.RetentionFlags.Count(f => f.AthleteId == oldTimer)) == 0, "#17 someone gone over 90 days (the default limit) is not flagged");
    var stopRule = catalog.List(CatalogKinds.RiskRules).Single(r => r.Detail1.Contains("no longer flagged"));
    var stopModel = catalog.Get(CatalogKinds.RiskRules, stopRule.Id).Value!;
    stopModel.Number1 = 730; catalog.Save(stopModel);
    using (Clock.Freeze(At(today.AddDays(9), 9))) new RetentionService(dbs, manager).Refresh();
    Check(Rows(d => d.RetentionFlags.Count(f => f.AthleteId == oldTimer)) == 1, "#17 with the limit raised to 730 days, they are");
    stopModel.Number1 = 90; catalog.Save(stopModel);
    using (Clock.Freeze(At(today.AddDays(9), 9))) new RetentionService(dbs, manager).Refresh();
    Check(Rows(d => d.RetentionFlags.Count(f => f.AthleteId == oldTimer && f.Status == "Resolved")) == 1, "#17 back to 90: the flag closes by itself");
    stopModel.Number1 = 5;
    Check(!catalog.Save(stopModel).Succeeded, "#17 the limit is 14 to 730 days");
    var flagged = Register("Flagged", "Audit", on: today.AddDays(-40), months: 12);
    using (Clock.Freeze(At(today.AddDays(9), 9))) new RetentionService(dbs, manager).Refresh();
    var hadFlag = Rows(d => d.RetentionFlags.Count(f => f.AthleteId == flagged && (f.Status == "Open" || f.Status == "ActionTaken")));
    refunder.CancelMembership(new CancelMembershipModel { AthleteId = flagged, Reason = "left" });
    using (Clock.Freeze(At(today.AddDays(10), 9))) new RetentionService(dbs, manager).Refresh();
    Check(hadFlag == 1 && Rows(d => d.RetentionFlags.Count(f => f.AthleteId == flagged && f.Outcome == "MembershipCancelled")) == 1, "#10 an open flag closes as 'membership cancelled' (not a recovery)");

    Section("24. Audit fixes: email through NTA.API");
    // A mail server on this PC: "plain" offers no encryption; "tls" offers it with an untrusted certificate.
    using var plain = new FakeSmtp(tls: false);
    using var untrusted = new FakeSmtp(tls: true);
    var smtp = new[] { ("Mode", "Smtp"), ("RedirectAllTo", "inbox@example.com"), ("Smtp__Host", "127.0.0.1"), ("Smtp__User", "club@example.com"), ("Smtp__Password", "abcdefghijklmnop") };
    int Logged(string status) { using var c = new SqlConnection(config["MasterCloud"]); c.Open(); return (int)new SqlCommand($"SELECT COUNT(*) FROM SystemLogs WHERE LogType = 'Email' AND Status = '{status}'", c).ExecuteScalar()!; }
    Guid Approved(string first) { var id = MailOf(RegisterB(first, first.ToLowerInvariant() + "@example.com")); q.Approve(id, "Welcome", "Hello " + first); return id; }
    var failedBefore = Logged("Failed");
    await StartApi([.. smtp, ("Smtp__Port", plain.Port.ToString())]);
    var m6a = Approved("Dina");
    var s6a = await sender.SendAsync(m6a);
    Check(s6a.Outcome == EmailSendOutcome.Failed && s6a.Message.Contains("encrypted connection") && Mail(m6a).Status == "Failed", "#6 a server without encryption: a readable failure, nothing sent: " + s6a.Message);
    await StartApi([.. smtp, ("Smtp__Port", untrusted.Port.ToString())]);
    var m6b = Approved("Ella");
    var s6b = await sender.SendAsync(m6b);
    Check(s6b.Outcome == EmailSendOutcome.Failed && s6b.Message.Contains("certificate"), "#6 an untrusted certificate: " + s6b.Message);
    Check(Logged("Failed") == failedBefore + 2, "#6 both failures are in the provider's log");
    await StartApi(("Mode", "File"), ("FileFolder", mailFolder));
    var (sentBefore, writtenBefore) = (Logged("Sent"), Logged("Written"));
    var s6retry = await sender.SendAsync(m6a);
    Check(s6retry.Outcome == EmailSendOutcome.Sent, "#6 retried once mail works: sent. " + s6retry.Message);
    // 14. test files are logged as written, not sent
    Check(Logged("Sent") == sentBefore && Logged("Written") == writtenBefore + 1, $"#14 file mode records 'Written' ({writtenBefore} → {Logged("Written")}), never 'Sent' ({sentBefore} → {Logged("Sent")})");
    await StartApi(("Mode", "File"), ("FileFolder", mailFolder), ("DailyCapPerClub", "1"));
    // 12. the daily limit follows the club's day (UTC+8): a file written just before local midnight doesn't count today
    using (var c = new SqlConnection(config["MasterCloud"]))
    {
        c.Open();
        var localMidnightUtc = (DateTime.UtcNow.AddHours(8)).Date.AddHours(-8);
        new SqlCommand($"DELETE FROM SystemLogs WHERE LogType = 'Email' AND Status = 'Written'", c).ExecuteNonQuery();
        var cmd = new SqlCommand("INSERT INTO SystemLogs (LogId, CompanyId, BranchId, LogType, Status, Details, Timestamp, CreatedAt, UpdatedAt, IsDeleted) VALUES (NEWID(), @c, NULL, 'Email', 'Written', 'email:old', @t, SYSUTCDATETIME(), SYSUTCDATETIME(), 0)", c);
        cmd.Parameters.AddWithValue("@c", tenant.Value);
        cmd.Parameters.AddWithValue("@t", localMidnightUtc.AddMinutes(-1));
        cmd.ExecuteNonQuery();
    }
    var m12 = Approved("Fe");
    Check((await sender.SendAsync(m12)).Outcome == EmailSendOutcome.Sent, "#12 cap of 1: one written a minute before the club's midnight doesn't count today");
    var m12b = Approved("Gia");
    var s12b = await sender.SendAsync(m12b);
    Check(s12b.Outcome == EmailSendOutcome.Failed && s12b.Message.Contains("limit of 1"), "#12 ...the next one today does: " + s12b.Message);
    await StartApi(("Mode", "File"), ("FileFolder", mailFolder));
    // 13. an attempt cut off between sending and recording: a person checks first
    var m13 = Approved("Hana");
    using (var c = new SqlConnection(config["MasterCloud"]))
    {
        c.Open();
        var cmd = new SqlCommand("INSERT INTO SystemLogs (LogId, CompanyId, BranchId, LogType, Status, Details, Timestamp, CreatedAt, UpdatedAt, IsDeleted) VALUES (NEWID(), @c, NULL, 'Email', 'Sending', @d, SYSUTCDATETIME(), SYSUTCDATETIME(), SYSUTCDATETIME(), 0)", c);
        cmd.Parameters.AddWithValue("@c", tenant.Value);
        cmd.Parameters.AddWithValue("@d", $"email:{m13:N}");
        cmd.ExecuteNonQuery();
    }
    var files13 = Directory.GetFiles(mailFolder).Length;
    var s13 = await sender.SendAsync(m13);
    Check(s13.Outcome == EmailSendOutcome.NeedsConfirmation && s13.Message.Contains("may already have gone out") && Directory.GetFiles(mailFolder).Length == files13, "#13 a cut-off earlier attempt: not sent again blindly: " + s13.Message);
    Check((await sender.SendAsync(m13, confirmed: true)).Outcome == EmailSendOutcome.Sent && Directory.GetFiles(mailFolder).Length == files13 + 1, "#13 ...sent once a person confirms");
    // 18. many different emails go through the fixed set of locks
    var many = Enumerable.Range(0, 6).Select(i => Approved("Many" + (char)('a' + i))).ToList();
    var manyResults = await Task.WhenAll(many.Select(id => sender.SendAsync(id)));
    Check(manyResults.All(r => r.Outcome == EmailSendOutcome.Sent), "#18 six emails sent at once through the fixed set of locks");

    Section("25. Replies go to the club's contact email");
    // The app only sends; members' replies go to the club's own mailbox (Provider Console → Contact email).
    await StartApi(("Mode", "File"), ("FileFolder", mailFolder));
    Check(lic.ReplyToAddress == "club@example.com" && sender.ReplyTo == "club@example.com", "the PC learned where replies go from the cloud: " + sender.ReplyTo);
    Check(!tenants.ChangeContactEmail(tenant.Value, "not an address").Succeeded && !tenants.ChangeContactEmail(tenant.Value, "Club <a@example.com>").Succeeded
          && !tenants.ChangeContactEmail(tenant.Value, "  ").Succeeded && !tenants.ChangeContactEmail(Guid.NewGuid(), "a@example.com").Succeeded,
          "a broken address (or an unknown club) is refused");
    Check(tenants.ChangeContactEmail(tenant.Value, "  replies@example.com ").Succeeded && tenants.Get(tenant.Value).Value!.ContactEmail == "replies@example.com", "the provider changes the club's contact email (trimmed)");
    Check(tenants.ChangeContactEmail(tenant.Value, "replies@example.com").Succeeded, "saving the same address again is fine");
    using (var c = new SqlConnection(config["MasterLocal"]))
    {
        c.Open();
        Check((int)new SqlCommand("SELECT COUNT(*) FROM SystemLogs WHERE LogType = 'Provider' AND Status = 'ContactEmailChanged'", c).ExecuteScalar()! == 1, "one change, one entry in the provider's log");
    }
    var before25 = await lic.RefreshAsync();
    Check(before25.Refreshed && sender.ReplyTo == "club@example.com", "before Sync Master to cloud the clubs still get the old address");
    var push25 = new MasterSyncService(master).PushToCloud();
    var after25 = await lic.RefreshAsync();
    Check(push25.Succeeded && after25.Refreshed && sender.ReplyTo == "replies@example.com", "after Sync Master to cloud the next sign-in shows the new address. " + push25.Message);
    var m25 = Approved("Ivy");
    var s25 = await sender.SendAsync(m25);
    var eml25 = File.ReadAllText(Path.Combine(mailFolder, $"{m25:N}.eml"));
    Check(s25.Outcome == EmailSendOutcome.Sent && s25.Message.Contains("Replies go to replies@example.com") && eml25.Contains("Reply-To: Lab Club <replies@example.com>"),
          "the email says reply to the new address, and so does the result: " + s25.Message);
    tenants.ChangeContactEmail(tenant.Value, "office@example.com");
    new MasterSyncService(master).PushToCloud();
    var s25b = await sender.SendAsync(Approved("Joy"));
    Check(s25b.Message.Contains("office@example.com") && sender.ReplyTo == "office@example.com", "changed again while signed in: the next send reports it, and the review window follows");
    var offline25 = new LicenceService(bdb, new CloudApi("http://localhost:5999"), new FakeProtector());
    Check(!(await offline25.RefreshAsync()).Refreshed && offline25.ReplyToAddress is null, "offline since start-up: the address is unknown, never guessed");

    Section("26. Enrollment wizard: step 1 is checked without saving");
    // Angga, 2026-11-29: the enrollment is two steps (athlete, then membership and payment); only the last saves.
    var svc26 = new AthleteService(dbs, admin);
    var lk26 = svc26.LoadLookups();
    var before26 = svc26.CountAll();
    var empty26 = svc26.CheckDetails(svc26.NewAthlete(lk26));
    Check(!empty26.Succeeded && empty26.Errors.Contains("First name is required.") && empty26.Errors.Contains("Emergency contact is required.")
          && !empty26.Errors.Any(e => e.StartsWith("Membership plan") || e.Contains("tendered") || e.StartsWith("Payment type")),
          $"an empty step 1 lists the athlete's own problems only, no plan or payment yet ({empty26.Errors.Count})");
    var m26 = svc26.NewAthlete(lk26);
    m26.FirstName = "Step"; m26.LastName = "One"; m26.Birthdate = today.AddYears(-12); m26.Gender = "Female"; m26.WeightKg = 38;
    m26.Specialization = "Poomsae"; m26.EmergencyContact = "Mom 0917 123 4567"; m26.BeltRankId = lk26.StartingBeltRankId;
    Check(svc26.CheckDetails(m26) is { Succeeded: false } minor26 && minor26.Errors.Any(e => e.StartsWith("Guardian name")),
          "under 18 without a guardian: step 1 says so");
    m26.GuardianName = "Mrs One"; m26.GuardianContactNumber = "0917 123 4567";
    Check(svc26.CheckDetails(m26).Succeeded && svc26.CountAll() == before26, "complete details pass step 1, and nothing is written");
    m26.MembershipPlanId = null;
    Check(svc26.Register(m26) is { Succeeded: false } noPlan26 && noPlan26.Errors.Contains("Membership plan is required.") && svc26.CountAll() == before26,
          "completing without a plan is refused by the save itself, and still nothing is saved");
    var basic26 = new AthleteService(dbs, As(managerId, UserRoles.Manager, "Basic"));
    Check(basic26.CheckDetails(m26).Succeeded, "the same check works on the Basic plan (enrollment is a Basic feature)");

    Section("27. Version 3 screens: the payment pills and the report graphs' own filters");
    // Angga, 2026-11-29/30: the Payments counter (Unpaid / Paid pills, a "For" column) and Reports with a filter on every graph.
    var pay27 = new PaymentService(dbs, admin);
    var all27 = pay27.List(new ChargeFilter());
    var open27 = pay27.List(new ChargeFilter { Status = ChargeFilter.AnyOpen });
    var paid27 = pay27.List(new ChargeFilter { Status = ChargeFilter.AnyPaid });
    Check(open27.Count == all27.Count(c => c.Status is ChargeStatuses.Unpaid or ChargeStatuses.Overdue) && open27.All(c => c.IsOpen),
          $"the Unpaid pill lists every open charge, overdue ones too ({open27.Count})");
    Check(paid27.Count == all27.Count(c => c.Status is ChargeStatuses.Paid or ChargeStatuses.Refunded) && paid27.All(c => c.PaymentId is not null),
          $"the Paid pill lists the paid and refunded charges ({paid27.Count})");
    Check(all27.Where(c => c.ChargeType == "Membership").All(c => c.For == "Membership" || c.For.StartsWith("Membership · "))
          && all27.Where(c => c.Description.StartsWith("Promotion test: ")).All(c => c.For == "Promotion test · " + c.Description["Promotion test: ".Length..])
          && all27.Any(c => c.Description.StartsWith("Promotion test: ")),
          "\"For\" reads \"Membership · plan\" and \"Promotion test · event\" (the event named once)");

    var filter27 = new ReportFilter { From = today.AddMonths(-6), To = today.AddDays(10) };
    var report27 = reports.Get(filter27).Value!;
    ReportChart Graph27(string key, string? option = null) => reports.Graph(key, filter27, option).Value!;
    double Total27(ReportChart c) => c.Series.Sum(s => s.Values.Where(v => !double.IsNaN(v)).Sum());
    var revenue27 = Graph27(ReportGraphs.Revenue);
    Check(revenue27.Series.Count == 1 && Math.Abs(Total27(revenue27) - Total27(report27.Charts[0])) < 0.01,
          $"revenue on screen: one total per month, equal to the report's stacked graph ({Total27(revenue27):#,##0.00})");
    Check(Math.Abs(Total27(Graph27(ReportGraphs.Revenue, ChargeTypes.Membership)) - (report27.Charts[0].Series.FirstOrDefault(s => s.Name == "Membership")?.Values.Sum() ?? 0)) < 0.01,
          "narrowed to membership, it equals the report's membership part");
    var ages27 = reports.LoadLookups().AgeCategoryOptions().Select(o => Total27(Graph27(ReportGraphs.Attendance, o.Value!.ToString()))).ToList();
    Check(Graph27(ReportGraphs.Attendance).Series.Zip(report27.Charts[1].Series).All(p => p.First.Values.SequenceEqual(p.Second.Values))
          && ages27.Sum() > 0 && ages27.Sum() <= Total27(report27.Charts[1]),
          $"attendance: unfiltered it is the report's heat map; the age categories one by one add up to at most its let-ins ({ages27.Sum()} of {Total27(report27.Charts[1])})");
    var members27 = Graph27(ReportGraphs.Membership).Series[0].Values;
    var byPlan27 = reports.LoadLookups().PlanFilterOptions().Select(o => Graph27(ReportGraphs.Membership, o.Value!.ToString()).Series[0].Values).ToList();
    Check(members27.SequenceEqual(report27.Charts[2].Series[0].Values) && byPlan27.Sum(v => v.Sum()) > 0
          && Enumerable.Range(0, members27.Length).All(i => byPlan27.Sum(v => v[i]) <= members27[i]),
          "membership status: unfiltered it is the report's; the plans one by one never exceed the club's numbers");
    var leads27 = Graph27(ReportGraphs.Leads).Series[0].Values;
    Check(leads27.SequenceEqual(report27.Charts[3].Series[0].Values)
          && Enumerable.Range(0, 4).All(i => LeadSources.All.Sum(s => Graph27(ReportGraphs.Leads, s).Series[0].Values[i]) == leads27[i]),
          "lead funnel: unfiltered it is the report's, and the sources add up to it stage by stage");
    var flagged27 = Graph27(ReportGraphs.Retention);
    Check(flagged27.Series[0].Values.SequenceEqual(report27.Charts[4].Series[0].Values) && flagged27.Series[1].Values.SequenceEqual(report27.Charts[4].Series[1].Values)
          && RiskRuleTypes.AtRisk.All(r => Graph27(ReportGraphs.Retention, r).Series[0].Values.Sum() <= flagged27.Series[0].Values.Sum()),
          "at-risk: unfiltered it is the report's; one reason never shows more flags than all of them");
    var tests27 = Graph27(ReportGraphs.Promotion);
    var belts27 = reports.LoadLookups().BeltRankOptions();
    Check(tests27.Series[0].Values.SequenceEqual(report27.Charts[5].Series[0].Values)
          && belts27.Sum(b => Graph27(ReportGraphs.Promotion, b.Value!.ToString()).Series[0].Values.Sum()) == tests27.Series[0].Values.Sum(),
          "promotion results: unfiltered it is the report's; the belts tested for add up to the passes");
    Check(!new ReportService(dbs, manager).Graph(ReportGraphs.Revenue, filter27, null).Succeeded && !reports.Graph("nonsense", filter27, null).Succeeded,
          "a graph is for Admins only, and an unknown graph is refused");
    var app27 = NTA.DOCUMENTS.ChartRenderer.Render(revenue27, 320, 196, 1f, NTA.DOCUMENTS.ChartStyle.App);
    Check(app27.Png.Length > 1000 && app27.Hits.Count == revenue27.Labels.Length, "the screen's graphs draw in the app's colours, with a hover area per month");

    Section("28. Key figures open into what they are made of (Angga, 2026-12-02)");
    var report28 = reports.Get(filter27).Value!;
    // "₱1,234.00 · 32%" or "12 · 40%" → 1234.00 or 12; "3 of 10 converted · 30%" → 3.
    decimal Part28(BreakdownRow r) => decimal.Parse(new string(r.Value.Split(' ')[0].Where(ch => char.IsDigit(ch) || ch == '.').ToArray()), System.Globalization.CultureInfo.InvariantCulture);
    List<BreakdownRow> Rows28(string kpi, string heading) => reports.Breakdown(kpi, filter27).Value!.Sections.Single(s => s.Heading == heading).Rows;
    var opened28 = report28.Kpis.Select(k => (k.Name, Result: reports.Breakdown(k.Name, filter27))).ToList();
    Check(opened28.All(x => x.Result.Succeeded), "every one of the 16 figures opens: " + string.Join(", ", opened28.Select(x => $"{x.Name} {x.Result.Value?.Sections.Count ?? -1}")));
    Check(!reports.Breakdown("nonsense", filter27).Succeeded && !new ReportService(dbs, manager).Breakdown("Collected", filter27).Succeeded, "an unknown figure is refused, and breakdowns are for Admins only");
    Check(Rows28("Collected", "By what it was for").Sum(Part28) == report28.Collected && Rows28("Collected", "By payment method").Sum(Part28) == report28.Collected,
          $"Collected: by what it was for and by payment method, each adds up to {report28.Collected:#,##0.00}");
    Check(Rows28("Active members today", "By plan").Sum(Part28) == report28.Kpis.Single(k => k.Name == "Active members today").Number
          && Rows28("Active members today", "By belt").Sum(Part28) == report28.Kpis.Single(k => k.Name == "Active members today").Number,
          "Active members: by plan and by belt, each adds up to the figure");
    Check(Rows28("Let-ins", "By weekday").Sum(Part28) == report28.Kpis.Single(k => k.Name == "Let-ins").Number, "Let-ins: the weekdays add up to the figure");
    Check(Rows28("At risk now", "By status").Sum(Part28) == report28.Kpis.Single(k => k.Name == "At risk now").Number, "At risk now: no action yet + action taken = the figure");
    var conversion28 = report28.Kpis.Single(k => k.Name == "Lead conversion");
    Check(Rows28("Lead conversion", "By source").Sum(Part28) == decimal.Parse(conversion28.Note.Split(' ')[0]), $"Lead conversion: the sources' converted leads add up to the figure's ({conversion28.Note})");

    // ------------------------------------------------------------------ Lab 2 revision
    Section("29. Retention based on evidence (Lab 2 revision, 2026-12-03)");
    // A club of its own with a known history: 20 leavers (stopped coming 3 weeks before their 2nd month ended, never renewed)
    // and 20 stayers (three times a week, renewing a day early every month).
    var idbs = new CrmsDatabases(Cs("NTA_T_L2_Insights"));
    idbs.Migrate();
    idbs.UseIdentity(new BranchIdentity(branch, true));
    ClubCatalogSeeder.Seed(idbs, "Main Branch", "Probe#1234");
    Guid iAdminId, iManagerId, iDeskId;
    using (var db = idbs.Branch())
    {
        iAdminId = db.Users.First(u => u.Role == UserRoles.Admin).UserId;
        iManagerId = db.Users.First(u => u.Role == UserRoles.Manager).UserId;
        iDeskId = db.Users.First(u => u.Role == UserRoles.DeskStaff).UserId;
    }
    T Rows29<T>(Func<BranchDbContext, T> q) { using var db = idbs.Branch(); return q(db); }
    var iAdmin = As(iAdminId, UserRoles.Admin);
    var iManager = As(iManagerId, UserRoles.Manager);
    var iDesk = As(iDeskId, UserRoles.DeskStaff);
    Guid Join29(string first, DateOnly on, int plan = 0)
    {
        using var _ = Clock.Freeze(At(on, 9));
        var svc = new AthleteService(idbs, iAdmin);
        var lookups = svc.LoadLookups();
        var m = svc.NewAthlete(lookups);
        m.FirstName = first; m.LastName = "Evidence"; m.Birthdate = AppClock.Today.AddYears(-25); m.Gender = "Male"; m.WeightKg = 70; m.Specialization = "Sparring";
        m.EmergencyContact = "Mom 0917 123 4567"; m.Email = first.ToLowerInvariant() + "@example.com"; m.EmailOptIn = true;
        m.MembershipPlanId = (Guid)lookups.MembershipPlanOptions()[plan].Value!;
        m.PaymentMethod = PaymentMethods.Cash; m.PaymentDate = AppClock.Today; m.AmountTendered = AthleteService.Derive(m, lookups).AmountDue;
        var r = svc.Register(m);
        if (!r.Succeeded) throw new Exception(r.ErrorText);
        return r.Value;
    }
    DateOnly Expiry29(Guid id) => new PaymentService(idbs, iAdmin).GetContext(id).Value!.MembershipExpiry!.Value;
    void Renew29(Guid id, DateOnly on)
    {
        using var _ = Clock.Freeze(At(on, 10));
        var p = new PaymentService(idbs, iDesk);
        var price = p.GetContext(id).Value!.ChargeTypes.First(t => t.ChargeType == ChargeTypes.Membership).Price;
        var r = p.RecordPayment(new PaymentFormModel { AthleteId = id, NewChargeType = ChargeTypes.Membership, NewChargeAmount = price, PaymentMethod = "Cash", AmountTendered = price, PaymentDate = on });
        if (!r.Succeeded) throw new Exception("renew: " + r.ErrorText);
    }
    void Visits29(Guid id, DateOnly from, DateOnly to, params DayOfWeek[] days)
    {
        days = days.Length == 0 ? [DayOfWeek.Monday, DayOfWeek.Wednesday, DayOfWeek.Friday] : days;
        using var db = idbs.Branch();
        for (var d = from; d <= to; d = d.AddDays(1))
            if (days.Contains(d.DayOfWeek))
                db.AttendanceRecords.Add(new AttendanceRecord { AthleteId = id, CheckInDateTime = At(d), Status = AttendanceStatuses.Allowed, RecordedBy = iDeskId });
        db.SaveChanges();
    }
    var leavers29 = new List<Guid>();
    for (var i = 0; i < 20; i++)
    {
        var id = Join29("Leaver" + (char)('A' + i), today.AddDays(-115));
        Renew29(id, Expiry29(id).AddDays(-1));
        Visits29(id, today.AddDays(-114), Expiry29(id).AddDays(-22));
        leavers29.Add(id);
    }
    for (var i = 0; i < 20; i++)
    {
        var id = Join29("Stayer" + (char)('A' + i), today.AddDays(-120));
        while (Expiry29(id).AddDays(-1) < today) Renew29(id, Expiry29(id).AddDays(-1));
        Visits29(id, today.AddDays(-119), today.AddDays(-1));
    }
    var insights = new RetentionInsightsService(idbs, iAdmin);
    var evidence = insights.Evidence();
    EvidenceRow Ev(string type) => evidence.Rows.Single(r => r.RuleType == type);
    Check(evidence.Leavers == 20 && evidence.Stayers >= 60, $"leavers and stayers counted from the membership periods: {evidence.Leavers} leavers, {evidence.Stayers} stayers");
    var absence29 = Ev(RiskRuleTypes.AtRiskNoAttendance);
    var at7 = absence29.Points.Single(x => x.Value == 7);
    Check(at7.A == 1 && at7.B == 0 && absence29.Suggested == 5 && absence29.CanApply,
          $"no attendance: at 7 days every leaver was caught and no stayer flagged; the earliest equally good setting (5 days) is suggested: {absence29.Finding}");
    var drop29 = Ev(RiskRuleTypes.AtRiskAttendanceDrop);
    Check(drop29 is { IsOn: false, Suggested: 30, CanApply: true } && drop29.Verdict == "Change" && drop29.Suggestion.Contains("switched on"),
          $"attendance drop (off by default): the evidence suggests switching it on at 30% ({drop29.Verdict}, {drop29.Suggestion})");
    Check(Ev(RiskRuleTypes.AtRiskUnpaid).Suggested is null && Ev(RiskRuleTypes.AtRiskNotRenewed).Verdict == "Need more data",
          "unpaid (everyone paid) has no clear signal; not renewed needs late renewals first");
    Check(Ev(RiskRuleTypes.MembershipExpiringDays) is { IsEmailTrigger: true, Suggested: 2 }, "renewal reminder: everyone renews a day early, so the reminder goes 2 days before");
    Check(!new RetentionInsightsService(idbs, iManager).ApplySuggestion(RiskRuleTypes.AtRiskAttendanceDrop).Succeeded && !new RetentionInsightsService(idbs, iManager).Evidence().Rows.Any(r => r.CanApply),
          "a Manager sees the evidence but can't apply it (the rules are the club's, Admin only)");
    Check(insights.ApplySuggestion(RiskRuleTypes.AtRiskAttendanceDrop).Succeeded, "an Admin applies the suggestion");
    using (var db = idbs.Branch())
    {
        var rule = db.RiskRuleConfigs.Single(r => r.RuleType == RiskRuleTypes.AtRiskAttendanceDrop);
        Check(rule is { IsActive: true, ThresholdValue: 30 } && db.TenantAuditLogs.Count(a => a.ActionType == AuditActions.RuleSuggestionApplied && a.Details!.Contains("Evidence:")) == 1,
              "the rule is switched on at 30% and the change is in the audit log with its evidence");
    }
    Check(new RetentionInsightsService(idbs, iAdmin).Evidence().Rows.Single(r => r.RuleType == RiskRuleTypes.AtRiskAttendanceDrop).Verdict == "Keep", "applied: the data now agrees");

    // The rule at work: usually 3 a week, only once in the last 2 weeks (2 days ago, so not absent).
    var dropper = Join29("Dropper", today.AddDays(-100), plan: 3);
    Visits29(dropper, today.AddDays(-99), today.AddDays(-15));
    Visits29(dropper, today.AddDays(-3), today.AddDays(-3), today.AddDays(-3).DayOfWeek);
    var retention29 = new RetentionService(idbs, iManager);
    retention29.Refresh();
    var dropFlag = retention29.List(new RetentionFilter()).SingleOrDefault(f => f.AthleteId == dropper);
    Check(dropFlag is not null && dropFlag.Reason.StartsWith("Attendance dropped"), "attendance drop flags a regular who suddenly trains less: " + dropFlag?.Reason);
    Check(!retention29.LogAction(dropFlag!.FlagId, "Teleport", "x").Succeeded && retention29.LogAction(dropFlag.FlagId, RetentionActionTypes.Call, "Called the dad: exams").Succeeded,
          "a logged action has a kind from the list");
    using (var db = idbs.Branch())
        Check(db.RetentionActions.Count(a => a.FlagId == dropFlag.FlagId && a.ActionType == RetentionActionTypes.Call) == 1
              && db.RetentionFlags.Single(f => f.FlagId == dropFlag.FlagId).ActionNotes!.Contains("[Phone call] Called the dad"),
              "kept as a typed action, and in the flag's notes");

    // Decide → Act → Learn
    var opportunity = new RetentionInsightsService(idbs, iManager).Opportunities().SingleOrDefault(o => o.Code == OpportunityCodes.WinBack);
    Check(opportunity is not null && opportunity.TargetIds.Count == 20 && opportunity.TargetIds.All(leavers29.Contains), "opportunity: the 20 lapsed members, with the numbers behind it");
    var campaigns29 = new CampaignService(idbs, iManager);
    CampaignModel From(OpportunityItem o) => new()
    {
        Name = o.SuggestedName, Goal = o.Goal, Basis = o.Basis, OpportunityCode = o.Code, Audience = o.Audience, Subject = o.SuggestedSubject, Body = o.SuggestedBody,
        StartDate = today, EndDate = today.AddDays(14), MeasureDays = 30, HoldOut = true, TargetIds = o.TargetIds
    };
    Check(!new CampaignService(idbs, iDesk).Create(From(opportunity!)).Succeeded && !new CampaignService(idbs, basicAdmin).Create(From(opportunity!)).Succeeded, "Desk Staff and a Basic club can't create campaigns");
    var winBack = campaigns29.Create(From(opportunity!));
    Check(winBack.Succeeded && Rows29(d => d.CampaignTargets.Count(t => t.CampaignId == winBack.Value)) == 20 && Rows29(d => d.EmailLogs.Count(e => e.TemplateType == EmailTemplateTypes.Campaign)) == 0,
          "created as a draft: 20 people, nothing drafted yet " + winBack.ErrorText);
    var started29 = campaigns29.Start(winBack.Value);
    Check(started29.Succeeded && Rows29(d => d.CampaignTargets.Count(t => t.CampaignId == winBack.Value && t.InHoldOut)) == 4
          && Rows29(d => d.EmailLogs.Count(e => e.TemplateType == EmailTemplateTypes.Campaign && e.Status == EmailStatuses.DraftPendingReview && e.SourceKey == $"campaign:{winBack.Value:N}")) == 16,
          "starting it holds back a random 4 (20%) and drafts 16 emails for review, none sent: " + started29.Value);
    Check(campaigns29.Detail(winBack.Value).Value!.Baseline.Contains("0 of 20"), "the baseline is fixed from the history: " + campaigns29.Detail(winBack.Value).Value!.Baseline);
    var answered = Rows29(d => d.CampaignTargets.Where(t => t.CampaignId == winBack.Value && !t.InHoldOut).Select(t => t.RecipientId).Take(5).ToList());
    foreach (var id in answered) Renew29(id, today);
    var live29 = campaigns29.Detail(winBack.Value).Value!.Result;
    Check(live29 is { Contacted: 16, HeldBack: 4, Succeeded: 5, Final: false } && live29.Text.Contains("+31 points"), "measured live: 5 of 16 came back against 0% before: " + live29.Text);
    var mail29 = Rows29(d => d.EmailLogs.First(e => e.TemplateType == EmailTemplateTypes.Campaign).EmailId);
    Check(campaigns29.End(winBack.Value).Succeeded && Rows29(d => d.CampaignTargets.Count(t => t.CampaignId == winBack.Value && t.Outcome == CampaignOutcomes.Renewed)) == 5
          && Rows29(d => d.CampaignTargets.Count(t => t.CampaignId == winBack.Value && t.Outcome == CampaignOutcomes.NoResponse)) == 15,
          "ending it keeps each outcome: 5 renewed, 15 no response");
    Check(new EmailQueueService(idbs, iAdmin).Get(mail29).Value!.Warning == "The campaign is no longer running.", "an unsent draft of an ended campaign warns before sending");
    var second = new RetentionInsightsService(idbs, iManager).Opportunities().Single(o => o.Code == OpportunityCodes.WinBack);
    var again29 = campaigns29.Create(From(second));
    campaigns29.Start(again29.Value);
    Check(second.TargetIds.Count == 15 && !campaigns29.Cancel(again29.Value, " ").Succeeded && campaigns29.Cancel(again29.Value, "Wrong offer").Succeeded
          && Rows29(d => d.EmailLogs.Count(e => e.SourceKey == $"campaign:{again29.Value:N}" && e.Status == EmailStatuses.DraftPendingReview)) == 0,
          "the 5 who came back are no longer an opportunity; cancelling needs a reason and discards the unsent drafts");
    Check(new RetentionInsightsService(idbs, basicAdmin).Evidence().Rows.Count == 0 && new RetentionInsightsService(idbs, basicAdmin).Opportunities().Count == 0
          && new RetentionInsightsService(idbs, iDesk).Opportunities().Count == 0, "Basic and Desk Staff: no insights");
    // Learn: one of the five who came back had a call logged; the flags close when the refresh sees the renewals.
    var called = retention29.List(new RetentionFilter()).First(f => f.AthleteId == answered[0]);
    retention29.LogAction(called.FlagId, RetentionActionTypes.Call, "Called: offered the comeback class");
    retention29.Refresh();
    var recovered29 = new ReportService(idbs, iAdmin).Breakdown("Recovered", new ReportFilter { From = today.AddMonths(-6), To = today.AddDays(1) });
    var byAction = recovered29.Value?.Sections.SingleOrDefault(x => x.Heading == "Recovered, by action taken");
    Check(byAction is not null && byAction.Rows.Any(r => r.Label == "Phone call" && r.Value.StartsWith("1 of 1")) && byAction.Rows.Any(r => r.Label == "No action logged"),
          "Reports: recovered flags by the kind of action taken: " + string.Join(", ", byAction?.Rows.Select(r => $"{r.Label} {r.Value}") ?? []));
    var works = new RetentionInsightsService(idbs, iManager).ActionEffectiveness();
    Check(works.Any(w => w.Action == "Phone call" && w.Flags == 1 && w.Recovered == 1), "What works: the call is counted as a recovery");
    // ------------------------------------------------------------------ photo and QR code
    Section("30. Athlete photo and check-in QR code (2026-12-07)");
    var quinn = Register("Quinn", "Ramos");
    var rhea = Register("Rhea", "Santos", age: 12, gender: "Female", kg: 35);
    var q30 = Get(quinn);
    Check(q30.QrToken is { Length: 26 } && AthleteQr.TryReadToken(AthleteQr.Payload(q30.QrToken)) == q30.QrToken, "a new athlete gets a check-in code at registration: " + AthleteQr.Payload(q30.QrToken ?? ""));
    using (var db = dbs.Branch())
    {
        var codes = db.Athletes.AsNoTracking().Select(a => a.QrToken).ToList();
        Check(codes.All(c => c != null) && codes.Distinct().Count() == codes.Count, $"every registered athlete has a code, all different ({codes.Count} athletes)");
    }
    var deskAthletes = new AthleteService(dbs, desk);
    Check(deskAthletes.FindByQr(AthleteQr.Payload(q30.QrToken!)).Value == quinn, "a scanned code selects its athlete (desk staff)");
    var junk30 = deskAthletes.FindByQr("https://example.com");
    var unknown30 = deskAthletes.FindByQr(AthleteQr.Payload(AthleteQr.NewToken()));
    Check(!junk30.Succeeded && !unknown30.Succeeded && junk30.ErrorText != unknown30.ErrorText, $"other text and unknown codes are refused, each in its own words: \"{junk30.ErrorText}\" / \"{unknown30.ErrorText}\"");
    Check(new AthleteService(dbs, basicAdmin).FindByQr(AthleteQr.Payload(q30.QrToken!)).Succeeded, "scanning works on the Basic plan too (attendance is Basic)");
    var scannedPreview = new AttendanceService(dbs, desk).Preview(deskAthletes.FindByQr(AthleteQr.Payload(q30.QrToken!)).Value).Value!;
    var pickedPreview = new AttendanceService(dbs, desk).Preview(quinn).Value!;
    Check(scannedPreview.WillBeAllowed == pickedPreview.WillBeAllowed && scannedPreview.MembershipStatus == pickedPreview.MembershipStatus && scannedPreview.PhotoUrl == pickedPreview.PhotoUrl,
        "a scanned athlete gets exactly the evaluation of a picked one (the check-in rules are unchanged)");
    Check(!deskAthletes.ReplaceQr(quinn, "lost").Succeeded && !new AthleteService(dbs, manager).ReplaceQr(quinn, "  ").Succeeded, "replacing a code needs a Manager and a reason");
    Check(new AthleteService(dbs, manager).ReplaceQr(quinn, "Phone lost").Succeeded, "a Manager replaces a lost code");
    var q30b = Get(quinn);
    Check(q30b.QrToken != q30.QrToken && !deskAthletes.FindByQr(AthleteQr.Payload(q30.QrToken!)).Succeeded && deskAthletes.FindByQr(AthleteQr.Payload(q30b.QrToken!)).Value == quinn,
        "the old code stops working at once; the new one works");
    using (var db = dbs.Branch()) Check(db.AuditLogs.Any(a => a.ActionType == AuditActions.QrReplace && a.EntityId == quinn && a.Details!.Contains("Phone lost")), "the replacement is in the audit log with its reason");
    var png30 = new AthleteService(dbs, desk).QrCode(quinn);
    Check(png30.Succeeded && png30.Value!.Png.Take(4).SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47 }) && png30.Value.Payload == AthleteQr.Payload(q30b.QrToken!), "the profile's QR picture is a PNG of the current code");

    // Athletes registered before this update: each branch gives its own athletes codes when it opens.
    using (var db = dbs.Branch())
        db.Database.ExecuteSql($"UPDATE Athletes SET QrToken = NULL, SyncedAt = UpdatedAt WHERE AthleteId IN ({quinn}, {rhea})");
    var issued = AthleteQr.IssueMissing(dbs);
    var (q30c, r30c) = (Get(quinn), Get(rhea));
    Check(issued == 2 && q30c.QrToken is { Length: 26 } && r30c.QrToken is { Length: 26 } && q30c.QrToken != r30c.QrToken, "two athletes without a code (from before the update) get one each when the branch opens");
    Check(q30c.UpdatedAt > q30c.SyncedAt!.Value && AthleteQr.IssueMissing(dbs) == 0, "they are marked to back up with the next Sync, and the next start-up has nothing to do");

    // 9.35: codes issued before 2026-12-07 weren't checked; about 1 in 200 can't be read by the scanner. Once per branch, the
    // app replaces those (audited by "The app (automatic)"), and leaves readable ones alone.
    var unreadable = Enumerable.Range(0, 20000)   // a random token the scanner can't read (about 1 in 200)
        .Select(_ => new string(Enumerable.Range(0, 26).Select(_ => "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567"[Random.Shared.Next(32)]).ToArray()))
        .First(t => !AthleteQr.IsReadable(t));
    using (var db = dbs.Branch())
        db.Database.ExecuteSql($"UPDATE Athletes SET QrToken = {unreadable} WHERE AthleteId = {quinn}");
    var kept = Get(rhea).QrToken;
    var replacedCount = AthleteQr.ReplaceUnreadable(dbs);
    var (q30d, r30d) = (Get(quinn), Get(rhea));
    Check(replacedCount == 1 && q30d.QrToken != unreadable && AthleteQr.IsReadable(q30d.QrToken!) && r30d.QrToken == kept,
        "an unreadable code from before the fix gets a new, readable one; a readable code is left alone");
    using (var db = dbs.Branch())
        Check(db.AuditLogs.Any(a => a.ActionType == AuditActions.QrReplace && a.EntityId == quinn && a.UserId == Guid.Empty && a.Details!.Contains("could not be read"))
              && db.AuditLogs.Any(a => a.ActionType == AuditActions.QrCheck && a.Details!.Contains("1 replaced")),
            "the replacement is in the audit log by the app, with the branch's check");
    Check(AthleteQr.ReplaceUnreadable(dbs) == -1 && Get(quinn).QrToken == q30d.QrToken, "the check runs once per branch: the next start-up leaves every code alone");
    Check(new AuditLogService(dbs, admin).List(new AuditFilter()).Any(a => a.User == "The app (automatic)" && a.Action == "QR code replaced"),
        "the audit list shows who did it: \"The app (automatic)\"");

    // Photos through NTA.API (its File test mode stands in for Cloudinary; the same route and checks).
    Check(CloudinarySign([new("eager", "w_400,h_300,c_pad|w_260,h_200,c_crop"), new("public_id", "sample_image"), new("timestamp", "1315060510")], "abcd") == "bfd09f95f331f558cbd1320e67aa8d488770583e",
        "the Cloudinary request signature matches Cloudinary's own documented example");
    var photoRoot = Path.Combine(Path.GetTempPath(), "nta-l2-photos-" + Guid.NewGuid().ToString("N")[..8]);
    var cloudPhotos = Path.Combine(photoRoot, "cloud");
    PhotoStore.Root = Path.Combine(photoRoot, "pc");
    await StartApi(("Mode", "File"), ("FileFolder", mailFolder), ("Photos__Mode", "File"), ("Photos__FileFolder", cloudPhotos));
    Guid bUser(string role) { using var db = bdb.Branch(); return db.Users.First(u => u.Role == role).UserId; }
    var bDesk = new UserSession(bUser(UserRoles.DeskStaff), "Desk", UserRoles.DeskStaff, bl.BranchId, bl.BranchName, true, bl.CompanyName, bl.ToSnapshot());
    var bManager = new UserSession(bUser(UserRoles.Manager), "Manager", UserRoles.Manager, bl.BranchId, bl.BranchName, true, bl.CompanyName, bl.ToSnapshot());
    byte[] FakeJpeg(byte seed) => [0xFF, 0xD8, 0xFF, 0xE0, .. Enumerable.Range(0, 2000).Select(i => (byte)(i * seed)), 0xFF, 0xD9];
    Athlete GetB(Guid id) { using var db = bdb.Branch(); return db.Athletes.AsNoTracking().Single(a => a.AthleteId == id); }
    var pia = RegisterB("Pia", null);
    var deskPhotos = new PhotoService(bdb, bDesk, cloud, lic);
    var managerPhotos = new PhotoService(bdb, bManager, cloud, lic);
    Check((await deskPhotos.SaveAsync(pia, FakeJpeg(3), consent: false)).Kind == PhotoOutcomeKind.Failed && GetB(pia).PhotoUrl is null, "no photo without consent");
    var first30 = await deskPhotos.SaveAsync(pia, FakeJpeg(3), consent: true);
    var pia1 = GetB(pia);
    Check(first30.Kind == PhotoOutcomeKind.Saved && pia1.PhotoUrl!.StartsWith("file:///") && pia1.PhotoPublicId!.StartsWith("nta-crms/TENANT-L/athletes/") && pia1.PhotoConsent
          && File.Exists(new Uri(pia1.PhotoUrl).LocalPath), "desk staff add a first photo: stored in the club's own folder under a random name, consent recorded. " + first30.Message);
    Check(!pia1.PhotoPublicId!.Contains(pia.ToString("N")) && !pia1.PhotoUrl.Contains("Pia"), "the stored name gives nothing away (no athlete id or name)");
    Check((await deskPhotos.SaveAsync(pia, FakeJpeg(5), consent: true)).Kind == PhotoOutcomeKind.Failed && GetB(pia).PhotoUrl == pia1.PhotoUrl, "desk staff can't replace a photo");
    Check(new AthleteRecordService(bdb, bDesk).Profile(pia).Value! is { CanSetPhoto: false, CanRemovePhoto: false, PhotoUrl: not null }
          && new AthleteRecordService(bdb, bManager).Profile(pia).Value! is { CanSetPhoto: true, CanRemovePhoto: true }, "the profile offers change and remove to a Manager only");
    var second30 = await managerPhotos.SaveAsync(pia, FakeJpeg(5), consent: true);
    var pia2 = GetB(pia);
    Check(second30.Kind == PhotoOutcomeKind.Saved && pia2.PhotoUrl != pia1.PhotoUrl && File.Exists(new Uri(pia2.PhotoUrl!).LocalPath) && !File.Exists(new Uri(pia1.PhotoUrl).LocalPath),
        "a Manager replaces it; the old photo is deleted from storage");
    Check((await managerPhotos.LoadAsync(pia, pia2.PhotoUrl)) is { } shown30 && shown30.SequenceEqual(FakeJpeg(5)), "the photo shown is the new one");
    using (var db = bdb.Branch())
        Check(db.AuditLogs.Count(a => a.EntityId == pia && (a.ActionType == AuditActions.PhotoAdd || a.ActionType == AuditActions.PhotoChange)) == 2, "adding and replacing are audited");
    Check((await deskPhotos.RemoveAsync(pia)).Kind == PhotoOutcomeKind.Failed, "desk staff can't remove a photo");
    var removed30 = await managerPhotos.RemoveAsync(pia);
    var pia3 = GetB(pia);
    Check(removed30.Kind == PhotoOutcomeKind.Removed && pia3 is { PhotoUrl: null, PhotoPublicId: null, PhotoConsent: false } && !File.Exists(new Uri(pia2.PhotoUrl!).LocalPath), "a Manager removes it, from storage too");
    var refusedDelete = await Refused(() => cloud.DeletePhotoAsync(key, "nta-crms/TENANT-X/athletes/abcdefghijklmnopqrstuvwxyz"));
    var refusedGif = await Refused(() => cloud.UploadPhotoAsync(key, [(byte)'G', (byte)'I', (byte)'F', (byte)'8', (byte)'9', (byte)'a', 0, 0, 0, 0]));
    Check(refusedDelete.Contains("does not belong") && refusedGif.Contains("JPEG or PNG"), $"the API refuses another club's photo and a file that isn't JPEG/PNG: \"{refusedDelete}\" / \"{refusedGif}\"");

    // Offline: the photo waits on this PC and the next Sync uploads it.
    var nora = RegisterB("Nora", null);
    var offlinePhotos = new PhotoService(bdb, bManager, new CloudApi("http://localhost:5093"), lic);
    var pending30 = await offlinePhotos.SaveAsync(nora, FakeJpeg(7), consent: true);
    Check(pending30.Kind == PhotoOutcomeKind.Pending && PhotoStore.IsPending(nora) && GetB(nora).PhotoUrl is null
          && new AthleteRecordService(bdb, bManager).Profile(nora).Value!.PhotoPending, "offline: kept on this PC, shown as waiting. " + pending30.Message);
    Check((await offlinePhotos.LoadAsync(nora, null))?.SequenceEqual(FakeJpeg(7)) == true, "this PC shows the waiting photo meanwhile");
    var uploaded30 = await new PhotoService(bdb, bAdmin, cloud, lic).UploadPendingAsync();
    var nora1 = GetB(nora);
    Check(uploaded30 == "1 offline photo(s) uploaded" && nora1.PhotoUrl is not null && !PhotoStore.IsPending(nora), "the next Sync uploads it: " + uploaded30);
    using (var db = bdb.Branch())
        Check(db.AuditLogs.Any(a => a.EntityId == nora && a.ActionType == AuditActions.PhotoAdd && a.Details!.Contains("taken offline by Manager")), "its audit line says who took it, offline");
    var offlineRemove = await new PhotoService(bdb, bManager, new CloudApi("http://localhost:5093"), lic).RemoveAsync(nora);
    Check(offlineRemove.Kind == PhotoOutcomeKind.Removed && File.Exists(new Uri(nora1.PhotoUrl!).LocalPath), "removed offline: gone from the record, the stored file waits");
    await new PhotoService(bdb, bAdmin, cloud, lic).UploadPendingAsync();
    Check(!File.Exists(new Uri(nora1.PhotoUrl!).LocalPath), "the next Sync deletes it from storage");

    // The photo address and the code back up like any other column.
    var photoAgain = await managerPhotos.SaveAsync(nora, FakeJpeg(9), consent: true);
    var nora2 = GetB(nora);
    var push30 = await new CloudSyncService(bdb, cloud, lic).PushAsync();
    using (var c = new SqlConnection(config["CloudT"]))
    {
        c.Open();
        using var cmd = new SqlCommand("SELECT PhotoUrl, QrToken FROM Athletes WHERE AthleteId = @id", c);
        cmd.Parameters.AddWithValue("@id", nora);
        using var row = cmd.ExecuteReader();
        Check(push30.State == SyncState.Synced && row.Read() && row.GetString(0) == nora2.PhotoUrl && row.GetString(1) == nora2.QrToken, "the photo address and the QR code reach the cloud database with Sync");
    }

    // The welcome email carries the code (as it is when the email is sent).
    var wena = RegisterB("Wena", "wena@example.com");
    var wm = MailOf(wena);
    Check(q.Get(wm).Value!.Attachment is not null && q.Get(stale).Value!.Attachment is null, "the review window says the welcome email goes with the QR code (and only the welcome email)");
    q.Approve(wm, "Welcome, Wena!", "Hello Wena,\r\nSee you on the mat.");
    var wsent = await sender.SendAsync(wm);
    var weml = File.ReadAllText(Path.Combine(mailFolder, $"{wm:N}.eml"));
    var png64 = PartBody(weml, "image/png");
    var wenaCode = GetB(wena).QrToken!;
    Check(wsent.Outcome == EmailSendOutcome.Sent && weml.Contains("multipart/related") && weml.Contains("text/html") && weml.Contains("src=\"cid:")
          && weml.Contains("Hello Wena,"), "sent with the code inside the message (an HTML copy shows it under the text). " + wsent.Message);
    Check(png64 is not null && Convert.FromBase64String(png64).SequenceEqual(AthleteQr.Png(wenaCode, 10)), "the image in the email is exactly this athlete's current code");
    Check(!redirected.Contains("image/png"), "other emails carry no image");
    try { Directory.Delete(photoRoot, true); } catch { }

    // ------------------------------------------------------------------ NFR round 2 (2026-12-11)
    Section("31. Backup reminder: what waits for the cloud, and for how long");
    var now31 = DateTime.UtcNow;
    Check(new PendingChanges(0, null).Line(now31) == "Cloud backup: up to date"
          && new PendingChanges(1234, now31.AddHours(-2)).Line(now31) == "Cloud backup: 1,234 changes not backed up"
          && new PendingChanges(1, now31.AddHours(-25)).Line(now31) == "Not backed up for 1 day: 1 change"
          && new PendingChanges(5, now31.AddDays(-3).AddMinutes(-1)).Line(now31) == "Not backed up for 3 days: 5 changes",
          "the sidebar line: up to date / N changes not backed up / not backed up for N days after a day");
    Check(!new PendingChanges(3, now31.AddHours(-23)).IsOverdue(now31) && new PendingChanges(3, now31.AddHours(-24)).IsOverdue(now31) && !new PendingChanges(0, null).IsOverdue(now31),
          "overdue (the warning colour) from the day a change has waited, never when nothing waits");
    var sync31 = new CloudSyncService(bdb, cloud, lic);
    var push31 = await sync31.PushAsync();
    var clean31 = sync31.PendingSummary();
    Check(push31.State == SyncState.Synced && clean31.Count == 0 && clean31.OldestUtc is null, $"after a backup nothing waits ({clean31.Count}) " + push31.Message);
    new InventoryService(bdb, bAdmin).Save(new InventoryItemModel { Name = "Reminder pads", OpeningStock = 2 });
    var fresh31 = sync31.PendingSummary();
    Check(fresh31.Count > 0 && fresh31.Count == sync31.CountPending() && fresh31.OldestUtc is { } o31 && Math.Abs((DateTime.UtcNow - o31).TotalMinutes) < 5
          && !fresh31.IsOverdue(DateTime.UtcNow) && fresh31.Line(DateTime.UtcNow).StartsWith("Cloud backup: "),
          $"a new change waits: counted as Sync counts ({fresh31.Count}), oldest a moment ago, not overdue yet");
    using (var c = new SqlConnection(Cs("NTA_T_L2_Branch")))
    {
        c.Open();
        new SqlCommand("UPDATE EquipmentItems SET UpdatedAt = DATEADD(hour, -73, SYSUTCDATETIME()) WHERE ItemName = 'Reminder pads'", c).ExecuteNonQuery();
    }
    var old31 = sync31.PendingSummary();
    Check(old31.Count == fresh31.Count && old31.IsOverdue(DateTime.UtcNow) && old31.Line(DateTime.UtcNow) == $"Not backed up for 3 days: {old31.Changes}",
          "a change made three days ago and never backed up: " + old31.Line(DateTime.UtcNow));
    var push31b = await sync31.PushAsync();
    Check(push31b.State == SyncState.Synced && sync31.PendingSummary() is { Count: 0, OldestUtc: null }, "the next backup clears it");

    // ------------------------------------------------------------------ QA round
    Section("32. QA round: input rules, offers for chosen people, campaign audiences, report findings (2026-12-16)");
    // The rules every form and its service use.
    Check(InputRules.PersonName("Ma. Clara Dela Cruz-Santos", "Name") is null && InputRules.PersonName("O'Neil", "Name") is null && InputRules.PersonName("José", "Name") is null,
          "names: letters with spaces, hyphens, apostrophes and periods (Ma. Clara Dela Cruz-Santos, O'Neil, José)");
    Check(InputRules.PersonName("Juan2", "First name")!.Contains("numbers") && InputRules.PersonName("J@n", "First name") is not null && InputRules.PersonName("--", "First name") is not null
          && InputRules.PersonName(" ", "First name") is not null, "names: no numbers, no symbols, not blank");
    string[] badEmails32 = ["juan", "juan@", "@mail.com", "juan@mail", "juan@@mail.com", "juan @mail.com", "juan..x@mail.com", "juan@mail.c", "juan@-mail.com"];
    Check(InputRules.Email("juan.dela-cruz+club@mail.example.ph") is null && badEmails32.All(e => InputRules.Email(e) is not null),
          $"email: only name@domain.ending ({badEmails32.Length} malformed addresses refused)");
    Check(InputRules.Email("juan@gmail.con")!.Contains("juan@gmail.com") && InputRules.Email("juan@mail.con")!.Contains(".com"), "email: a misspelled provider or .con is caught, with the likely address");
    Check(new[] { "0917 123 4567", "+63 917 123 4567", "(082) 234-5678" }.All(p => InputRules.Phone(p, "Contact number") is null)
          && new[] { "0917", "0917-abc-4567", "0917+1234567", "0917 123 4567 8901 2345" }.All(p => InputRules.Phone(p, "Contact number") is not null),
          "contact numbers: 7 to 15 digits, + only first, no letters");
    Check(InputRules.EmergencyContact("Maria Cruz 0917 123 4567") is null && InputRules.EmergencyContact("Mom 0917") is not null && InputRules.EmergencyContact("Maria Cruz") is not null,
          "emergency contact: a name and a number of at least 7 digits");

    // A small club with a known history: eight members joined 70 days ago on the monthly plan and never renewed;
    // three joined 5 days ago.
    var qa = new CrmsDatabases(Cs("NTA_T_L2_QA"));
    qa.Migrate();
    qa.UseIdentity(new BranchIdentity(branch, true));
    ClubCatalogSeeder.Seed(qa, "Main Branch", "Probe#1234");
    Guid qAdminId, qManagerId, qDeskId;
    using (var db = qa.Branch())
    {
        qAdminId = db.Users.First(u => u.Role == UserRoles.Admin).UserId;
        qManagerId = db.Users.First(u => u.Role == UserRoles.Manager).UserId;
        qDeskId = db.Users.First(u => u.Role == UserRoles.DeskStaff).UserId;
    }
    T Rows32<T>(Func<BranchDbContext, T> q) { using var db = qa.Branch(); return q(db); }
    var qAdmin = As(qAdminId, UserRoles.Admin);
    var qManager = As(qManagerId, UserRoles.Manager);
    var qDesk = As(qDeskId, UserRoles.DeskStaff);
    AthleteFormModel NewQ(string first, string last)
    {
        var svc = new AthleteService(qa, qAdmin);
        var lookups = svc.LoadLookups();
        var m = svc.NewAthlete(lookups);
        m.FirstName = first; m.LastName = last; m.Birthdate = AppClock.Today.AddYears(-25); m.Gender = "Female"; m.WeightKg = 55; m.Specialization = "Poomsae";
        m.EmergencyContact = "Maria Cruz 0917 123 4567"; m.Email = $"{first}.{last}@example.com".ToLowerInvariant(); m.EmailOptIn = true;
        m.MembershipPlanId = (Guid)lookups.MembershipPlanOptions()[0].Value!;   // monthly
        m.PaymentMethod = PaymentMethods.Cash; m.PaymentDate = AppClock.Today; m.AmountTendered = AthleteService.Derive(m, lookups).AmountDue;
        return m;
    }
    Guid JoinQ(string first, string last, DateOnly on)
    {
        using var _ = Clock.Freeze(At(on, 9));
        var r = new AthleteService(qa, qAdmin).Register(NewQ(first, last));
        if (!r.Succeeded) throw new Exception(r.ErrorText);
        return r.Value;
    }
    var leaversQ = new[] { "Ana", "Bea", "Cora", "Dina", "Elsa", "Fe", "Gina", "Hana" }.Select(n => JoinQ(n, "Reyes", today.AddDays(-70))).ToList();
    var newcomersQ = new[] { "Ivy", "Jade", "Kim" }.Select(n => JoinQ(n, "Santos", today.AddDays(-5))).ToList();

    // Every form's service refuses what the rules refuse (the form shows the same words before it saves).
    var regQ = new AthleteService(qa, qAdmin);
    var badMail32 = NewQ("Juan", "Cruz"); badMail32.Email = "juan@gmail.con";
    var badContact32 = NewQ("Juan", "Cruz"); badContact32.EmergencyContact = "Mom 0917";
    var r32a = regQ.Register(NewQ("Juan2", "Cruz"));
    var r32b = regQ.Register(badMail32);
    var r32c = regQ.Register(badContact32);
    Check(!r32a.Succeeded && r32a.ErrorText.Contains("numbers") && !r32b.Succeeded && r32b.ErrorText.Contains("gmail.com") && !r32c.Succeeded && r32c.ErrorText.Contains("7 digits"),
          $"registration refuses a name with a number, a misspelled email and an emergency contact without a real number: \"{r32a.ErrorText}\" / \"{r32b.ErrorText}\" / \"{r32c.ErrorText}\"");
    var leadsQ = new LeadService(qa, qDesk);
    var lkQ = leadsQ.LoadLookups();
    LeadFormModel LeadQ(string last, string? phone, string? email) =>
        new() { FirstName = "Lea", LastName = last, ContactNumber = phone, Email = email, Source = "Facebook", InquiryReasonId = (Guid)lkQ.InquiryReasonOptions()[0].Value!, AssignedTo = qDeskId };
    var l32a = leadsQ.Save(LeadQ("Cruz3", "0917 123 4567", null));
    var l32b = leadsQ.Save(LeadQ("Cruz", "0917", null));
    var l32c = leadsQ.Save(LeadQ("Cruz", null, "lea@mail"));
    var l32d = leadsQ.Save(LeadQ("Dela Cruz", "0917 123 4567", "lea.delacruz@example.com"));
    Check(!l32a.Succeeded && !l32b.Succeeded && !l32c.Succeeded && l32d.Succeeded,
          $"leads: the same rules (\"{l32a.ErrorText}\" / \"{l32b.ErrorText}\" / \"{l32c.ErrorText}\"); a proper lead is saved {l32d.ErrorText}");
    var pdfBytes32 = System.Text.Encoding.ASCII.GetBytes("%PDF-1.7\n1 0 obj << /Type /Catalog >> endobj\n%%EOF\n");
    var photo32 = await new PhotoService(qa, qAdmin, cloud, lic).SaveAsync(leaversQ[0], pdfBytes32, consent: true);
    Check(!photo32.Succeeded && photo32.Message.Contains("JPEG"), "a PDF is never stored as an athlete photo, even if it gets past the screen: " + photo32.Message);

    // The report's findings: worked out from its own figures, each with its rule and one suggested action.
    var reportsQ = new ReportService(qa, qAdmin);
    var filterQ = new ReportFilter { From = today.AddDays(-60), To = today };
    var reportQ = reportsQ.Get(filterQ).Value!;
    var lapsedQ = reportQ.Findings.SingleOrDefault(f => f.Code == FindingCodes.Lapsed);
    var renewalQ = reportQ.Findings.SingleOrDefault(f => f.Code == FindingCodes.RenewalRate);
    Check(reportQ.ThisBranchOnly && lapsedQ is { Level: FindingLevels.NeedsAttention, Action: FindingActions.Campaign, Goal: CampaignGoals.WinBack, Matches: 8, PlannedAs: null }
          && lapsedQ.Evidence.StartsWith("8 of 8") && lapsedQ.Audience is { Kind: AudienceKinds.Members, Membership: AudienceMemberships.Ended, Days: 90 },
          "finding: 8 of 8 memberships that ended were not renewed (needs attention); suggested: win them back, the members whose membership ended in the last 90 days (8 today)");
    Check(renewalQ is { Level: FindingLevels.NeedsAttention, Goal: CampaignGoals.Renewal, Matches: 3 } && renewalQ.ReachText == "Suggested group today: 3 people.",
          "finding: renewal rate 0%; suggested group, the members whose membership ends within 30 days: " + renewalQ?.ReachText);
    Check(reportQ.Findings.All(f => f.Rule.StartsWith("Flagged when") && f.Evidence.Length > 0 && f.Suggestion.Length > 0 && f.ActionText.Length > 0)
          && reportQ.Findings.SkipWhile(f => f.Level == FindingLevels.NeedsAttention).All(f => f.Level != FindingLevels.NeedsAttention),
          "every finding states its rule, its numbers and one action; the ones that need attention come first: " + string.Join(", ", reportQ.Findings.Select(f => $"{f.Code} ({f.Level})")));
    var pdf32 = NTA.DOCUMENTS.ReportExport.ToPdf(reportQ, ReportService.NewReference(AppClock.UtcNow));
    using (var doc = PdfSharp.Pdf.IO.PdfReader.Open(new MemoryStream(pdf32), PdfSharp.Pdf.IO.PdfDocumentOpenMode.Import))
        Check(doc.PageCount >= 2, $"the PDF snapshot prints the findings first: {doc.PageCount} pages");
    var preview32 = new CampaignService(qa, qManager).Preview(CampaignService.AudienceFor(CampaignGoals.WinBack), today).Value!;
    var everyone32 = new CampaignService(qa, qManager).Preview(new AudienceRule { Kind = AudienceKinds.Everyone }, today).Value!;
    var chosen32 = new CampaignService(qa, qManager).Preview(new AudienceRule { Kind = AudienceKinds.Chosen }, today, [leaversQ[0], newcomersQ[0]]).Value!;
    Check(preview32 is { Count: 8, Reachable: 8 } && everyone32.Count == 3 && chosen32.Count == 2 && chosen32.Text == "2 chosen athletes",
          $"the planner's live count: ended in the last 90 days {preview32.Count} ({preview32.Reachable} can be emailed), everyone (active members) {everyone32.Count}, two chosen {chosen32.Count}");

    // An offer for the people a campaign sends it to: who may use it is part of the offer.
    var catalogQ = new CatalogService(qa, qAdmin);
    CatalogItemModel OfferQ(string name) => new()
    {
        Kind = CatalogKinds.Promos, Name = name, Code = PromoDiscountTypes.Percentage, Amount = 20, Date1 = today, Date2 = today.AddDays(40),
        OfferKind = PromoKinds.WinBack, Eligibility = PromoEligibility.CampaignOnly, MembershipOnly = true, OncePerPerson = true
    };
    var tooMuch32 = OfferQ("Too generous"); tooMuch32.Amount = 150;
    var backwards32 = OfferQ("Backwards"); backwards32.Date1 = today.AddDays(5); backwards32.Date2 = today.AddDays(2);
    Check(!catalogQ.Save(tooMuch32).Succeeded && !catalogQ.Save(backwards32).Succeeded && !new CatalogService(qa, qManager).Save(OfferQ("Manager offer")).Succeeded,
          "offers: over 100% and an end before the start are refused; only an Admin adds offers");
    var winBackOffer32 = OfferQ("Welcome back 20%");
    var saved32 = catalogQ.Save(winBackOffer32);
    var offerId32 = winBackOffer32.Id ?? Guid.Empty;
    var campaignsQ = new CampaignService(qa, qManager);
    Check(saved32.Succeeded && offerId32 != Guid.Empty && campaignsQ.OfferChoices(today).FirstOrDefault() is { CampaignOnly: true } first32 && first32.Id == offerId32,
          "an Admin adds a campaign-only win-back offer (20% off a membership, once per person); the planner lists it first " + saved32.ErrorText);
    var payQ = new PaymentService(qa, qDesk);
    OperationResult<PaymentReceipt> PayQ(Guid id, Guid? promo, string type = ChargeTypes.Membership, decimal? amount = null)
    {
        var price = amount ?? new PaymentService(qa, qDesk).GetContext(id).Value!.ChargeTypes.First(t => t.ChargeType == ChargeTypes.Membership).Price;
        return new PaymentService(qa, qDesk).RecordPayment(new PaymentFormModel
        {
            AthleteId = id, NewChargeType = type, NewChargeAmount = price, PromoId = promo, PaymentMethod = "Cash", AmountTendered = price, PaymentDate = AppClock.Today
        });
    }
    var early32 = PayQ(leaversQ[0], offerId32);
    Check(!early32.Succeeded && early32.ErrorText.Contains("running campaign") && !payQ.GetContext(leaversQ[0]).Value!.Offers.Any(o => o.PromoId == offerId32),
          "until a running campaign sends it, nobody can use it, and the counter doesn't list it: " + early32.ErrorText);

    // Plan the campaign from the finding.
    var (subject32, body32) = CampaignService.DefaultText(CampaignGoals.WinBack);
    CampaignModel Plan32(ReportFinding f, AudienceRule rule) => new()
    {
        Name = f.SuggestedName!, Goal = f.Goal!, Basis = f.Evidence, Rule = rule, FindingCode = f.Code, PromoId = offerId32,
        Subject = subject32, Body = body32, StartDate = today, EndDate = today.AddDays(30), MeasureDays = 30
    };
    var leadsWinBack32 = campaignsQ.Create(Plan32(lapsedQ!, new AudienceRule { Kind = AudienceKinds.Leads }));
    var membersConversion32 = Plan32(lapsedQ!, lapsedQ!.Audience!);
    membersConversion32.Goal = CampaignGoals.Conversion;
    Check(!leadsWinBack32.Succeeded && leadsWinBack32.ErrorText.Contains("convert leads") && !campaignsQ.Create(membersConversion32).Succeeded
          && !new CampaignService(qa, qDesk).Create(Plan32(lapsedQ!, lapsedQ!.Audience!)).Succeeded,
          "leads only in a campaign to convert leads, and members never in one; Desk Staff can't plan campaigns");
    var planned32 = campaignsQ.Create(Plan32(lapsedQ!, lapsedQ!.Audience!));
    var id32 = planned32.Value;
    Check(planned32.Succeeded && Rows32(d => d.CampaignTargets.Count(t => t.CampaignId == id32)) == 8
          && Rows32(d => d.Campaigns.Single(c => c.CampaignId == id32)) is { FindingCode: FindingCodes.Lapsed, AudienceRule: not null, AudienceText: "Members: membership ended within the last 90 days" },
          "planned from the finding as a draft: the 8 people, the rule kept with it in words, the finding noted " + planned32.ErrorText);
    var detail32 = campaignsQ.Detail(id32).Value!;
    var replanned32 = reportsQ.Get(filterQ).Value!.Findings.Single(f => f.Code == FindingCodes.Lapsed);
    Check(detail32.Audience.Contains("ended within the last 90 days") && detail32.Promo.Contains("20%") && replanned32.PlannedAs is { } p32 && p32.Contains("(draft)"),
          $"the campaign shows who and the offer (\"{detail32.Promo}\"); the report now says it is already planned: {replanned32.PlannedAs}");

    // Before it starts, the group changes: one of the eight renews, and the three newcomers' month ends.
    using (Clock.Freeze(At(today.AddDays(20), 10)))
        Check(PayQ(leaversQ[7], null).Succeeded, "one of the eight renews (full price) before the campaign starts");
    using (Clock.Freeze(At(today.AddDays(29), 10)))
    {
        var started32 = campaignsQ.Start(id32);
        var removed32 = Rows32(d => d.CampaignTargets.IgnoreQueryFilters().Where(t => t.CampaignId == id32 && t.IsDeleted).Select(t => t.RecipientId).ToList());
        Check(started32.Succeeded && started32.Value!.Contains("10 people (8 when it was planned)") && Rows32(d => d.CampaignTargets.Count(t => t.CampaignId == id32)) == 10
              && removed32.SequenceEqual([leaversQ[7]]),
              "starting it finds the group again: the 3 whose month ended join, the one who renewed leaves: " + started32.Value + started32.ErrorText);
        var drafts32 = Rows32(d => d.EmailLogs.Where(e => e.SourceKey == $"campaign:{id32:N}").ToList());
        Check(drafts32.Count == 10 && drafts32.All(e => e.Status == EmailStatuses.DraftPendingReview && e.Body.Contains("Your offer: Welcome back 20%, 20% off your membership, until") && e.Body.Contains("(once per person)")),
              "10 drafts for review (none sent), each with the offer's terms: " + drafts32.FirstOrDefault()?.Body.Split('\n').FirstOrDefault(l => l.Contains("Your offer"))?.Trim());
        var price32 = payQ.GetContext(leaversQ[0]).Value!.ChargeTypes.First(t => t.ChargeType == ChargeTypes.Membership).Price;
        Check(payQ.GetContext(leaversQ[0]).Value!.Offers.Any(o => o.PromoId == offerId32 && o.Label.Contains("(campaign offer)")), "the counter now lists it for the people the campaign sent it to");
        var used32 = PayQ(leaversQ[0], offerId32);
        Check(used32.Succeeded && used32.Value!.AmountDue == Math.Round(price32!.Value * 0.8m, 2), $"one of them renews with it: {used32.Value?.AmountDue} instead of {price32} " + used32.ErrorText);
        var walkIn32 = PayQ(newcomersQ[0], offerId32, ChargeTypes.WalkIn, 150m);
        var twice32 = PayQ(leaversQ[0], offerId32);
        var dropped32 = PayQ(leaversQ[7], offerId32);
        Check(!walkIn32.Succeeded && walkIn32.ErrorText.Contains("memberships only") && !twice32.Succeeded && twice32.ErrorText.Contains("once per person")
              && !dropped32.Succeeded && dropped32.ErrorText.Contains("running campaign"),
              $"but not on another charge, not twice, and not by someone the campaign no longer includes: \"{walkIn32.ErrorText}\" / \"{twice32.ErrorText}\" / \"{dropped32.ErrorText}\"");
    }

    string CloudinarySign(List<KeyValuePair<string, string>> parameters, string secret)
    {
        var apiAssembly = System.Reflection.Assembly.LoadFrom(@"C:\Users\63960\source\repos\NTA.API\bin\Debug\net10.0\NTA.API.dll");
        return (string)apiAssembly.GetType("NTA.API.CloudinaryClient", true)!.GetMethod("Sign")!.Invoke(null, [parameters, secret])!;
    }
    static async Task<string> Refused(Func<Task> call)
    {
        try { await call(); return "(accepted)"; }
        catch (CloudApiException ex) { return ex.Message; }
    }
    static string? PartBody(string eml, string contentType)
    {
        var at = eml.IndexOf("Content-Type: " + contentType, StringComparison.Ordinal);
        if (at < 0) return null;
        var start = eml.IndexOf("\r\n\r\n", at, StringComparison.Ordinal) + 4;
        var end = eml.IndexOf("\r\n--", start, StringComparison.Ordinal);
        return string.Concat(eml[start..end].Split("\r\n").Select(l => l.Trim()));
    }
}
catch (Exception ex)
{
    fail++;
    Console.WriteLine("  [FAIL] exception: " + ex);
}
finally
{
    try { api?.Kill(true); } catch { }
    try { if (Directory.Exists(mailFolder)) Directory.Delete(mailFolder, true); } catch { }
    SqlConnection.ClearAllPools();
    Drop();
    Console.WriteLine($"\nRESULT: {pass} passed, {fail} failed (throwaway databases dropped)");
}

/// <summary>A mail server on 127.0.0.1 for tests: it never delivers anything. With tls, it offers STARTTLS with a self-signed certificate.</summary>
sealed class FakeSmtp : IDisposable
{
    private readonly System.Net.Sockets.TcpListener _listener = new(System.Net.IPAddress.Loopback, 0);
    private readonly System.Security.Cryptography.X509Certificates.X509Certificate2? _cert;
    public int Port { get; }

    public FakeSmtp(bool tls)
    {
        if (tls)
        {
            using var key = System.Security.Cryptography.RSA.Create(2048);
            var req = new System.Security.Cryptography.X509Certificates.CertificateRequest("CN=fake.test", key, System.Security.Cryptography.HashAlgorithmName.SHA256, System.Security.Cryptography.RSASignaturePadding.Pkcs1);
            using var made = req.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
            _cert = System.Security.Cryptography.X509Certificates.X509CertificateLoader.LoadPkcs12(made.Export(System.Security.Cryptography.X509Certificates.X509ContentType.Pfx), null);
        }
        _listener.Start();
        Port = ((System.Net.IPEndPoint)_listener.LocalEndpoint).Port;
        _ = Task.Run(Accept);
    }

    private async Task Accept()
    {
        while (true)
        {
            System.Net.Sockets.TcpClient client;
            try { client = await _listener.AcceptTcpClientAsync(); } catch { return; }
            _ = Task.Run(() => Serve(client));
        }
    }

    private async Task Serve(System.Net.Sockets.TcpClient client)
    {
        using var _ = client;
        Stream stream = client.GetStream();
        try
        {
            async Task Say(string line) { var b = System.Text.Encoding.ASCII.GetBytes(line + "\r\n"); await stream.WriteAsync(b); }
            await Say("220 fake.test ESMTP");
            var reader = new StreamReader(stream, System.Text.Encoding.ASCII);
            while (await reader.ReadLineAsync() is { } line)
            {
                var cmd = line.ToUpperInvariant();
                if (cmd.StartsWith("EHLO")) await Say(_cert is not null && stream is not System.Net.Security.SslStream ? "250-fake.test\r\n250-STARTTLS\r\n250 OK" : "250-fake.test\r\n250 OK");
                else if (cmd.StartsWith("STARTTLS") && _cert is not null)
                {
                    await Say("220 Ready");
                    var ssl = new System.Net.Security.SslStream(stream);
                    await ssl.AuthenticateAsServerAsync(_cert);
                    stream = ssl;
                    reader = new StreamReader(stream, System.Text.Encoding.ASCII);
                }
                else if (cmd.StartsWith("QUIT")) { await Say("221 Bye"); return; }
                else await Say("250 OK");
            }
        }
        catch { /* the client refused us: that is the point */ }
    }

    public void Dispose() => _listener.Stop();
}

sealed class FakeProtector : ISecretProtector
{
    public string Protect(string secret) => "P:" + Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(secret));
    public string Unprotect(string p) => System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(p[2..]));
}
