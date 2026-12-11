// Speed, growth and memory checks of the services each screen uses (HANDOVER 9.32 and 9.33), against a throwaway
// LocalDB database with the Standard demo data (NTA_T_Perf unless --db=, kept between runs so the seeding is paid once).
// Every SQL command EF sends is recorded through EF's DiagnosticListener, so each step reports its query count and the
// time spent in SQL (executing, including any wait for memory or locks, plus reading the rows).
//
//   dotnet run -c Release -- [options]        (LocalDB only; never point it at a club's database)
//   --runs=N        times each step N times (default 3); the first run includes EF preparing the queries
//   --only=text     only the steps whose name contains the text
//   --sql / --fullsql / --timeline   the slowest queries / every query / every command event with its time
//   --scale=N       once per database: N more copies of every day-to-day record, each one more year back
//                   (a club after N+1 years: the same members, N times more history and former members)
//   --grants        turns Query Store on and lists every query that asks SQL Server for working memory
//                   (desired and required KB, memory waits); the queries behind RESOURCE_SEMAPHORE waits
//   --dump=file     the payment lists of 9.32 for 3,150 filters, as JSON lines (compare before / after a change)
//   --dump2=file    leads, emails, belt tests, candidates and profiles of 9.33, as JSON lines
//   --two-desks     the same payment, check-in, renewal and lead conversion from two sessions at once (9.34; writes)
// Drop the databases afterwards (NTA_T_*), as with the other harnesses.
using System.Diagnostics;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore.Diagnostics;
using NTA.APPLICATION.Cloud;
using NTA.APPLICATION.Common;
using NTA.APPLICATION.Licensing;
using NTA.APPLICATION.Models;
using NTA.APPLICATION.Seeding;
using NTA.APPLICATION.Services;
using NTA.DOMAIN.Common;
using NTA.INFRASTRUCTURE.data;
using Microsoft.EntityFrameworkCore;

const string Server = @"(localdb)\MSSQLLocalDB";
string Cs(string db) => $"Server={Server};Database={db};Integrated Security=true;TrustServerCertificate=true;Connect Timeout=90;Command Timeout=300";
var dbName = args.FirstOrDefault(a => a.StartsWith("--db="))?[5..] ?? "NTA_T_Perf";
var only = args.FirstOrDefault(a => a.StartsWith("--only="))?[7..];
var showSql = args.Contains("--sql");
var fullSql = args.Contains("--fullsql");
var timeline = args.Contains("--timeline");
var runs = args.FirstOrDefault(a => a.StartsWith("--runs=")) is { } r ? int.Parse(r[7..]) : 3;

var recorder = new Recorder();
DiagnosticListener.AllListeners.Subscribe(recorder);

bool exists;
using (var c = new SqlConnection(Cs("master")))
{
    c.Open();
    exists = new SqlCommand($"SELECT DB_ID('{dbName}')", c).ExecuteScalar() is not DBNull;
}
var databases = new CrmsDatabases(Cs(dbName));
var sw = Stopwatch.StartNew();
databases.Migrate();
Console.WriteLine($"migrate: {sw.ElapsedMilliseconds} ms (existed: {exists})");
var licences = new LicenceService(databases, new CloudApi("http://localhost:1"), new Plain());
if (licences.LoadLocal() is null)
{
    var codes = NTA.DOMAIN.Entities.Branch.BranchLicense.Join(NTA.DOMAIN.Licensing.Features.DefaultCodesFor("Standard"));
    var basic = NTA.DOMAIN.Entities.Branch.BranchLicense.Join(NTA.DOMAIN.Licensing.Features.DefaultCodesFor("Basic"));
    using var conn = new SqlConnection(Cs(dbName));
    conn.Open();
    var cmd = new SqlCommand(@"INSERT INTO BranchLicenses (BranchLicenseId, CompanyId, CompanyCode, CompanyName, BranchId, BranchName, IsMainBranch, Tier,
        SubscriptionEndDate, IsSuspended, GrantedFeatures, BasicFeatures, MaxBranches, ProtectedSyncKey, ActivatedAt, RefreshedAt, CreatedAt, UpdatedAt)
        VALUES (NEWID(), NEWID(), 'TENANT-A', 'Perf Club', @b, 'Main Branch', 1, 'Standard', NULL, 0, @g, @basic, NULL, 'x', SYSUTCDATETIME(), SYSUTCDATETIME(), SYSUTCDATETIME(), SYSUTCDATETIME())", conn);
    cmd.Parameters.AddWithValue("@b", Guid.Parse("11111111-2222-3333-4444-555555555555"));
    cmd.Parameters.AddWithValue("@g", codes);
    cmd.Parameters.AddWithValue("@basic", basic);
    cmd.ExecuteNonQuery();
}
var licence = licences.LoadLocal()!;
databases.UseIdentity(new BranchIdentity(licence.BranchId, licence.IsMainBranch));
ClubCatalogSeeder.Seed(databases, "Main Branch", "Perf#1234");
if (DemoDataSeeder.IsEmpty(databases))
{
    sw.Restart();
    var seeded = DemoDataSeeder.Seed(databases, licence, 200);
    Console.WriteLine($"demo data: {(seeded.Succeeded ? seeded.Value!.Summary : seeded.ErrorText)} in {sw.Elapsed.TotalSeconds:0} s");
}
// --scale=N: N more copies of every day-to-day record, each shifted N years back (a club after N+1 years of use:
// the same active members, N times more history and former members). Applied once per database.
if (args.FirstOrDefault(a => a.StartsWith("--scale="))?[8..] is { } scaleText) ScaleUp(databases.ConnectionString, int.Parse(scaleText));
var session = new AuthService(databases).Login("admin@nta.local", "Perf#1234", licence).Value!;
var today = AppClock.Today;
var month = new DateOnly(today.Year, today.Month, 1);

// --dump=<file>: every service result the speed work touches, for many filters, as JSON lines (compare before / after).
if (args.FirstOrDefault(a => a.StartsWith("--dump="))?[7..] is { } dumpFile)
{
    var desk = new AuthService(databases).Login("desk@nta.local", "Perf#1234", licence).Value!;
    var json = new System.Text.Json.JsonSerializerOptions { WriteIndented = false };
    using var writer = new StreamWriter(dumpFile);
    var names = new PaymentService(databases, session).List(new ChargeFilter()).Select(c => c.AthleteName).Distinct().Take(3).ToList();
    string?[] statuses = [null, ChargeFilter.AnyOpen, ChargeFilter.AnyPaid, "Unpaid", "Overdue", "Paid", "Refunded", "Void", "Nonsense"];
    string?[] types = [null, "Membership", "WalkIn", "PromotionTest", "Tournament"];
    string?[] searches = [null, "", "a", "Promotion", "  " + names[0] + "  ", names[1][..3], "zzz"];
    (DateOnly?, DateOnly?)[] ranges = [(null, null), (today.AddDays(-30), today), (today.AddDays(-400), today.AddDays(-30)), (null, today.AddDays(-60)), (today, null)];
    var count = 0;
    foreach (var who in new[] { session, desk })
        foreach (var st in statuses)
            foreach (var ty in types)
                foreach (var se in searches)
                    foreach (var (from, to) in ranges)
                    {
                        var f = new ChargeFilter { Status = st, ChargeType = ty, Search = se, From = from, To = to };
                        var rows = new PaymentService(databases, who).List(f);
                        writer.WriteLine($"{who.Role}|{st}|{ty}|{se}|{from}|{to}|{rows.Count}|" + System.Text.Json.JsonSerializer.Serialize(rows, json));
                        count++;
                    }
    foreach (var a in new PaymentService(databases, session).List(new ChargeFilter()).Select(c => c.AthleteId).Distinct())
        writer.WriteLine("context|" + a + "|" + System.Text.Json.JsonSerializer.Serialize(new PaymentService(databases, session).GetContext(a).Value, json));
    Console.WriteLine($"dumped {count} payment lists to {dumpFile}");
    return;
}

// --dump2=<file>: the lists and figures the NFR pass touches (leads, emails, belt-test sessions), as JSON lines.
if (args.FirstOrDefault(a => a.StartsWith("--dump2="))?[8..] is { } dump2)
{
    var desk = new AuthService(databases).Login("desk@nta.local", "Perf#1234", licence).Value!;
    var manager = new AuthService(databases).Login("manager@nta.local", "Perf#1234", licence).Value!;
    var json = new System.Text.Json.JsonSerializerOptions { WriteIndented = false };
    using var writer = new StreamWriter(dump2);
    var lines = 0;
    void W(string key, object? value) { writer.WriteLine(key + "|" + System.Text.Json.JsonSerializer.Serialize(value, json)); lines++; }
    var lookups = new LeadService(databases, session).LoadLookups();
    var staff = lookups.StaffFilterOptions().Select(o => o.Value as Guid?).Where(g => g is not null).Take(4).ToList();
    var reasons = lookups.InquiryReasonOptions().Select(o => o.Value as Guid?).Take(3).ToList();
    var someLead = new LeadService(databases, session).List(new LeadFilter()).Select(l => l.Name).Skip(3).FirstOrDefault() ?? "a";
    foreach (var who in new[] { session, desk })
    {
        foreach (var st in new string?[] { null }.Concat(LeadStatuses.All))
            foreach (var src in new string?[] { null }.Concat(LeadSources.All))
                foreach (var se in new string?[] { null, "a", someLead[..Math.Min(4, someLead.Length)], "zzz", "@example" })
                    W($"leads|{who.Role}|{st}|{src}|{se}", new LeadService(databases, who).List(new LeadFilter { Status = st, Source = src, Search = se }));
        foreach (var rid in reasons) W($"leads|{who.Role}|reason {rid}", new LeadService(databases, who).List(new LeadFilter { InquiryReasonId = rid }));
        foreach (var s in staff) W($"leads|{who.Role}|assigned {s}", new LeadService(databases, who).List(new LeadFilter { AssignedTo = s }));
        W($"pipeline|{who.Role}", new LeadService(databases, who).PipelineCounts());
        foreach (var st in new string?[] { null }.Concat(EmailStatuses.All))
            W($"emails|{who.Role}|{st}", new EmailQueueService(databases, who).List(new EmailFilter { Status = st }));
        foreach (var ty in new[] { EmailTemplateTypes.AtRiskCheckIn, EmailTemplateTypes.AbsenceFollowUp, EmailTemplateTypes.MembershipExpired })
            W($"emails|{who.Role}|type {ty}", new EmailQueueService(databases, who).List(new EmailFilter { TemplateType = ty }));
    }
    var promo = new PromotionTestService(databases, manager);
    foreach (var t in promo.List())
    {
        W($"test|{t.PromotionTestId}", promo.Get(t.PromotionTestId).Value);
        W($"candidates|{t.PromotionTestId}|false", promo.Candidates(t.PromotionTestId, false));
        W($"candidates|{t.PromotionTestId}|true", promo.Candidates(t.PromotionTestId, true));
    }
    W("candidates|none|false", promo.Candidates(null, false));
    W("candidates|none|true", promo.Candidates(null, true));
    var records = new AthleteRecordService(databases, manager);
    foreach (var a in new AthleteService(databases, manager).List(new AthleteFilter()).Take(60)) W($"profile|{a.AthleteId}", records.Profile(a.AthleteId).Value);
    W("records", records.List(new AthleteRecordFilter()));
    Console.WriteLine($"dumped {lines} lines to {dump2}");
    return;
}

// --two-desks: the same action on the same record from two sessions at the same moment (9.34): pay a charge, check an
// athlete in, renew a membership, convert a lead. Prints what the database holds afterwards. It writes: use a throwaway DB.
if (args.Contains("--two-desks"))
{
    var auth = new AuthService(databases);
    var desk1 = auth.Login("desk@nta.local", "Perf#1234", licence).Value!;
    var desk2 = auth.Login("desk2@nta.local", "Perf#1234", licence).Value ?? auth.Login("manager@nta.local", "Perf#1234", licence).Value!;
    var lookups = new LeadService(databases, desk1).LoadLookups();
    var started = DateTime.UtcNow.AddSeconds(-2);
    (T, T) Both<T>(Func<T> a, Func<T> b)
    {
        using var go = new Barrier(2);
        var ta = Task.Run(() => { go.SignalAndWait(); return a(); });
        var tb = Task.Run(() => { go.SignalAndWait(); return b(); });
        Task.WaitAll(ta, tb);
        return (ta.Result, tb.Result);
    }
    string ShowT<T>(Func<OperationResult<T>> run) { try { var r = run(); return r.Succeeded ? "ok" : "refused"; } catch (Exception ex) { return "EXCEPTION " + ex.GetBaseException().GetType().Name; } }
    void Tally(string what, IEnumerable<string> outcomes, string verdict) =>
        Console.WriteLine($"{what,-38} {string.Join(", ", outcomes.GroupBy(o => o).Select(g => $"{g.Key} x{g.Count()}"))}  =>  {verdict}");

    // 1. Pay the same open charge from two desks.
    {
        List<(Guid Charge, Guid Athlete)> open;
        using (var db = databases.Branch())
            open = db.Charges.Where(c => c.Status == ChargeStatuses.Unpaid).OrderBy(c => c.ChargeId).Take(15).Select(c => new { c.ChargeId, c.AthleteId }).ToList().Select(x => (x.ChargeId, x.AthleteId)).ToList();
        var outcomes = new List<string>();
        foreach (var (charge, athlete) in open)
        {
            PaymentFormModel M() => new() { AthleteId = athlete, ExistingChargeId = charge, PaymentMethod = PaymentMethods.Cash, AmountTendered = 100000, PaymentDate = today, LateReason = "concurrency test" };
            var (a, b) = Both(() => ShowT(() => new PaymentService(databases, desk1).RecordPayment(M())), () => ShowT(() => new PaymentService(databases, desk2).RecordPayment(M())));
            outcomes.Add(a); outcomes.Add(b);
        }
        int doubles;
        using (var db = databases.Branch())
        {
            var ids = open.Select(o => o.Charge).ToList();
            doubles = db.Payments.Where(p => !p.IsVoided).WhereIn(p => p.ChargeId, ids).GroupBy(p => p.ChargeId).Count(g => g.Count() > 1);
        }
        Tally($"1. same charge paid twice ({open.Count})", outcomes, doubles == 0 ? "no charge paid twice" : $"BROKEN: {doubles} charges paid twice");
    }

    // 2. Check the same athlete in from two desks.
    {
        List<Guid> athletes;
        using (var db = databases.Branch())
        {
            var from = AppClock.StartOfDayUtc(today);
            var inToday = db.AttendanceRecords.Where(r => r.CheckInDateTime >= from).Select(r => r.AthleteId).Distinct().ToList();
            athletes = db.Athletes.Where(a => a.MembershipExpiryDate >= today && a.MembershipStatus != MembershipStatuses.Suspended).Select(a => a.AthleteId).ToList().Except(inToday).Take(15).ToList();
        }
        var outcomes = new List<string>();
        foreach (var id in athletes)
        {
            var (a, b) = Both(() => ShowT(() => new AttendanceService(databases, desk1).CheckIn(id)), () => ShowT(() => new AttendanceService(databases, desk2).CheckIn(id)));
            outcomes.Add(a); outcomes.Add(b);
        }
        int doubles;
        using (var db = databases.Branch())
        {
            var from = AppClock.StartOfDayUtc(today);
            doubles = db.AttendanceRecords.Where(r => r.CheckInDateTime >= from && (r.Status == AttendanceStatuses.Allowed || r.OverrideStatus == OverrideStatuses.Approved)).WhereIn(r => r.AthleteId, athletes).GroupBy(r => r.AthleteId).Count(g => g.Count() > 1);
            var letIn = db.AttendanceRecords.Where(r => r.CheckInDateTime >= from && r.Status == AttendanceStatuses.Allowed).WhereIn(r => r.AthleteId, athletes).Select(r => r.AthleteId).Distinct().Count();
            Console.WriteLine($"   (of {athletes.Count} athletes, {letIn} were let in; the rest were refused at the desk, which may be recorded more than once)");
        }
        Tally($"2. same athlete checked in twice ({athletes.Count})", outcomes, doubles == 0 ? "one check-in per athlete" : $"BROKEN: {doubles} athletes checked in twice");
    }

    // 3. Renew the same athlete's membership from two desks.
    {
        List<(Guid Id, DateOnly? Expiry, Guid? Plan)> people;
        using (var db = databases.Branch())
            people = db.Athletes.Where(a => a.MembershipPlanId != null && a.MembershipExpiryDate >= today).OrderBy(a => a.AthleteId).Take(10)
                .Select(a => new { a.AthleteId, a.MembershipExpiryDate, a.MembershipPlanId }).ToList().Select(a => (a.AthleteId, a.MembershipExpiryDate, a.MembershipPlanId)).ToList();
        var outcomes = new List<string>();
        var lost = 0;
        foreach (var (id, expiry, planId) in people)
        {
            NTA.DOMAIN.Entities.Club.MembershipPlan plan;
            using (var pdb = databases.Branch()) plan = pdb.MembershipPlans.AsNoTracking().Single(x => x.PlanId == planId);
            PaymentFormModel M() => new() { AthleteId = id, NewChargeType = ChargeTypes.Membership, MembershipPlanId = plan.PlanId, NewChargeAmount = plan.Price, PaymentMethod = PaymentMethods.Cash, AmountTendered = 100000, PaymentDate = today, LateReason = "concurrency test" };
            var (a, b) = Both(() => ShowT(() => new PaymentService(databases, desk1).RecordPayment(M())), () => ShowT(() => new PaymentService(databases, desk2).RecordPayment(M())));
            outcomes.Add(a); outcomes.Add(b);
            using var db = databases.Branch();
            var periods = db.Charges.AsNoTracking().Where(c => c.AthleteId == id && c.ChargeType == ChargeTypes.Membership && c.CreatedAt >= started && c.Status != ChargeStatuses.Void)
                .Select(c => c.PeriodStart).ToList();
            if (periods.Count != periods.Distinct().Count()) lost++;
        }
        Tally($"3. same athlete renewed twice ({people.Count})", outcomes, lost == 0 ? "no period charged twice" : $"BROKEN: {lost} athletes charged twice for the same period");
    }

    // 4. Convert the same lead from two desks.
    {
        List<Guid> leads;
        using (var db = databases.Branch())
            leads = db.Leads.Where(l => l.Status == LeadStatuses.New && l.ConvertedAthleteId == null).OrderBy(l => l.LeadId).Take(10).Select(l => l.LeadId).ToList();
        var outcomes = new List<string>();
        foreach (var leadId in leads)
        {
            AthleteFormModel M(UserSession s)
            {
                var m = new LeadService(databases, s).GetConversionDraft(leadId, lookups).Value!;
                m.Birthdate = new DateOnly(1995, 1, 1); m.Gender = "Male"; m.WeightKg = 60; m.Specialization = Specializations.All[0];
                m.ContactNumber ??= "0917 000 0000"; m.EmergencyContact = "Mother 0917 111 1111";
                m.MembershipPlanId = lookups.MembershipPlanOptions().Select(o => o.Value as Guid?).First(g => g is not null); m.CollectPaymentNow = false;
                return m;
            }
            var (a, b) = Both(() => ShowT(() => new LeadService(databases, desk1).ConvertToAthlete(M(desk1))), () => ShowT(() => new LeadService(databases, desk2).ConvertToAthlete(M(desk2))));
            outcomes.Add(a); outcomes.Add(b);
        }
        int made;
        using (var db = databases.Branch()) made = db.Athletes.Count(a => a.CreatedAt >= started && a.EnrollmentDate == today && a.EmergencyContact == "Mother 0917 111 1111");
        var extra = made - leads.Count;
        Tally($"4. same lead converted twice ({leads.Count})", outcomes, extra <= 0 ? "one athlete per lead" : $"BROKEN: {extra} duplicate athletes");
    }
    return;
}

var steps = new List<(string Name, Func<object?> Run)>
{
    ("Lab: charges as listed (include + split)", () =>
    {
        using var db = databases.Branch();
        return Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.AsNoTracking(db.Charges)
            .Include(c => c.Athlete).Include(c => c.Payments.Where(p => !p.IsVoided)).ThenInclude(p => p.Refunds)
            .AsSplitQuery().OrderByDescending(c => c.CreatedAt).ToList().Count;
    }),
    ("Lab: charges, single query", () =>
    {
        using var db = databases.Branch();
        return Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.AsNoTracking(db.Charges)
            .Include(c => c.Athlete).Include(c => c.Payments.Where(p => !p.IsVoided)).ThenInclude(p => p.Refunds)
            .AsSingleQuery().OrderByDescending(c => c.CreatedAt).ToList().Count;
    }),
    ("Lab: charges only", () =>
    {
        using var db = databases.Branch();
        return Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.AsNoTracking(db.Charges).OrderByDescending(c => c.CreatedAt).ToList().Count;
    }),
    ("Lab: raw ADO charges+athletes", () =>
    {
        using var c = new SqlConnection(databases.ConnectionString);
        c.Open();
        using var cmd = new SqlCommand("SELECT c.*, a.* FROM Charges c JOIN Athletes a ON a.AthleteId = c.AthleteId ORDER BY c.CreatedAt DESC", c);
        using var rd = cmd.ExecuteReader();
        var n = 0;
        while (rd.Read()) n++;
        return n;
    }),
    ("Lab: open connection only", () =>
    {
        using var c = new SqlConnection(databases.ConnectionString);
        c.Open();
        return 0;
    }),
    ("Lab: LoadLookups", () => NTA.APPLICATION.Lookups.TenantLookups.Load(databases)),
    ("Lab: old emails list query (whole rows)", () => { using var db = databases.Branch(); return Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.AsNoTracking(db.EmailLogs).OrderByDescending(e => e.CreatedAt).ToList().Count; }),
    ("Lab: old leads list query (whole rows)", () => { using var db = databases.Branch(); return Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.AsNoTracking(db.Leads).OrderByDescending(l => l.CreatedAt).ToList().Count; }),
    ("Dashboard: Retention.Refresh", () => new RetentionService(databases, session).Refresh()),
    ("Dashboard: Get", () => new DashboardService(databases, session).Get()),
    ("Leads: List + PipelineCounts", () => (new LeadService(databases, session).List(new LeadFilter()), new LeadService(databases, session).PipelineCounts())),
    ("Trials: List (scheduled)", () => new TrialService(databases, session).List(new TrialFilter { Status = NTA.DOMAIN.Common.TrialStatuses.Scheduled })),
    ("Emails: DraftDue", () => new TrialService(databases, session).DraftDue()),
    ("Emails: List", () => new EmailQueueService(databases, session).List(new EmailFilter())),
    ("Registration: List + CountAll", () => (new AthleteService(databases, session).List(new AthleteFilter()), new AthleteService(databases, session).CountAll())),
    ("Attendance: List (7 days)", () => new AttendanceService(databases, session).List(new AttendanceFilter { From = today.AddDays(-6), To = today })),
    ("Attendance: List (any date)", () => new AttendanceService(databases, session).List(new AttendanceFilter())),
    ("Payments: List (unpaid) + CountAll", () => (new PaymentService(databases, session).List(new ChargeFilter { Status = ChargeFilter.AnyOpen }), new PaymentService(databases, session).CountAll())),
    ("Payments: List (all)", () => new PaymentService(databases, session).List(new ChargeFilter())),
    ("Payments: ChargeTypeFilterOptions", () => new PaymentService(databases, session).ChargeTypeFilterOptions()),
    ("Counter: AthleteOptions", () => new AthleteService(databases, session).AthleteOptions()),
    ("Counter: GetContext", () =>
    {
        var any = new PaymentService(databases, session).List(new ChargeFilter { Status = ChargeFilter.AnyOpen }).First();
        recorder.Reset();
        return new PaymentService(databases, session).GetContext(any.AthleteId);
    }),
    ("Feedback: List", () => new FeedbackService(databases, session).List(new FeedbackFilter())),
    ("Records: List", () => new AthleteRecordService(databases, session).List(new AthleteRecordFilter())),
    ("Promotion: List", () => new PromotionTestService(databases, session).List()),
    ("Promotion: Get (open test)", () =>
    {
        var s = new PromotionTestService(databases, session);
        var open = s.List().FirstOrDefault(t => t.StatusCode == "Open") ?? s.List().FirstOrDefault();
        recorder.Reset();
        return open is null ? "no test" : s.Get(open.PromotionTestId);
    }),
    ("Promotion: Candidates", () => new PromotionTestService(databases, session).Candidates(null, false)),
    ("Records: Profile (first athlete)", () =>
    {
        var id = new AthleteService(databases, session).List(new AthleteFilter()).First().AthleteId;
        recorder.Reset();
        return new AthleteRecordService(databases, session).Profile(id);
    }),
    ("Campaigns: List", () => new CampaignService(databases, session).List()),
    ("Tournaments: List", () => new TournamentService(databases, session).List()),
    ("At-risk: List + Counts + Rules", () => { var s = new RetentionService(databases, session); return (s.List(new RetentionFilter { Status = RetentionViews.Live }), s.Counts(), s.RulesText()); }),
    ("Inventory: List", () => new InventoryService(databases, session).List(new InventoryFilter())),
    ("Insights: Evidence", () => new RetentionInsightsService(databases, session).Evidence()),
    ("Operations: Queue", () => new OperationsService(databases, session).Queue()),
    ("Revenue: Get", () => new RevenueService(databases, session).Get(new RevenueFilter { From = month.AddMonths(-5), To = today })),
    ("Audit logs: List", () => new AuditLogService(databases, session).List(new AuditFilter())),
    ("Reports: Get (6 months)", () => new ReportService(databases, session).Get(new ReportFilter { From = month.AddMonths(-5), To = today })),
    ("Reports: render 6 charts", () =>
    {
        var report = new ReportService(databases, session).Get(new ReportFilter { From = month.AddMonths(-5), To = today }).Value!;
        var w = Stopwatch.StartNew();
        foreach (var chart in report.Charts) if (!chart.IsEmpty) NTA.DOCUMENTS.ChartRenderer.Render(chart, 520, 240, 1f);
        return $"render only {w.ElapsedMilliseconds} ms";
    }),
};

var grants = args.Contains("--grants");
if (grants)
{
    using var qs = new SqlConnection(databases.ConnectionString);
    qs.Open();
    new SqlCommand($"ALTER DATABASE [{dbName}] SET QUERY_STORE = ON (OPERATION_MODE = READ_WRITE, QUERY_CAPTURE_MODE = ALL, INTERVAL_LENGTH_MINUTES = 1); ALTER DATABASE [{dbName}] SET QUERY_STORE CLEAR;", qs).ExecuteNonQuery();
}
var stepOfSql = new Dictionary<string, string>();
foreach (var (name, run) in steps)
{
    if (only is not null && !name.Contains(only, StringComparison.OrdinalIgnoreCase)) continue;
    recorder.Step = name;
    var times = new List<string>();
    string extra = "";
    for (var i = 0; i < runs; i++)
    {
        recorder.Reset();
        var t = Stopwatch.StartNew();
        recorder.Clock = t;
        var result = run();
        var ms = t.Elapsed.TotalMilliseconds;
        times.Add($"{ms,6:0} ms ({recorder.Count,3} q, sql {recorder.SqlMs,5:0} ms)");
        if (result is string s) extra = s;
        if (i == runs - 1 && showSql)
            foreach (var q in recorder.Slowest(4)) Console.WriteLine($"        {q.Ms,6:0.0} ms x{q.Times}  {q.Sql}");
        if (i == runs - 1 && timeline)
            foreach (var (at, what) in recorder.Timeline()) Console.WriteLine($"        {at,7:0.0} ms  {what}");
        if (i == runs - 1 && fullSql)
            foreach (var q in recorder.All()) Console.WriteLine("-- " + q.Ms.ToString("0.0") + " ms" + Environment.NewLine + q.Sql + Environment.NewLine);
    }
    Console.WriteLine($"{name,-38} {string.Join(" | ", times)} {extra}");
}

if (grants)
{
    using var qs = new SqlConnection(databases.ConnectionString);
    qs.Open();
    new SqlCommand("EXEC sp_query_store_flush_db", qs).ExecuteNonQuery();
    var rows = new List<(int Desired, int Required, long Execs, double AvgMs, double MaxMs, double MemWaitMs, string Sql, string Steps)>();
    using (var cmd = new SqlCommand(@"SELECT qt.query_sql_text, CAST(p.query_plan AS nvarchar(max)), SUM(rs.count_executions), AVG(rs.avg_duration) / 1000.0, MAX(rs.max_duration) / 1000.0,
            ISNULL((SELECT SUM(ws.total_query_wait_time_ms) FROM sys.query_store_wait_stats ws WHERE ws.plan_id = p.plan_id AND ws.wait_category_desc = 'Memory'), 0)
        FROM sys.query_store_query q JOIN sys.query_store_query_text qt ON qt.query_text_id = q.query_text_id
        JOIN sys.query_store_plan p ON p.query_id = q.query_id JOIN sys.query_store_runtime_stats rs ON rs.plan_id = p.plan_id
        GROUP BY qt.query_sql_text, CAST(p.query_plan AS nvarchar(max)), p.plan_id", qs) { CommandTimeout = 600 })
    using (var rd = cmd.ExecuteReader())
        while (rd.Read())
        {
            var sql = rd.GetString(0);
            var plan = rd.IsDBNull(1) ? "" : rd.GetString(1);
            var desired = Regex(plan, @"SerialDesiredMemory=""(\d+)""");
            var required = Regex(plan, @"SerialRequiredMemory=""(\d+)""");
            if (desired == 0 && required == 0) continue;
            var body = sql.Contains(')') && sql.StartsWith('(') ? sql[(sql.IndexOf(")SELECT", StringComparison.Ordinal) is var i and >= 0 ? i + 1 : 0)..] : sql;
            var stepNames = string.Join(", ", recorder.StepsFor(body));
            rows.Add((desired, required, Convert.ToInt64(rd.GetValue(2)), Convert.ToDouble(rd.GetValue(3)), Convert.ToDouble(rd.GetValue(4)), Convert.ToDouble(rd.GetValue(5)), body, stepNames));
        }
    Console.WriteLine();
    Console.WriteLine("Queries that need a memory grant (desired KB, required KB, runs, avg ms, max ms, memory wait ms, step, sql):");
    foreach (var x in rows.OrderByDescending(x => x.Desired))
    {
        var one = string.Join(' ', x.Sql.Split((char[])['\r', '\n', '\t', ' '], StringSplitOptions.RemoveEmptyEntries));
        Console.WriteLine($"{x.Desired,8} {x.Required,7} {x.Execs,4} {x.AvgMs,8:0.0} {x.MaxMs,8:0.0} {x.MemWaitMs,8:0}  [{x.Steps}]  {one[..Math.Min(one.Length, 230)]}");
    }
    static int Regex(string text, string pattern) => System.Text.RegularExpressions.Regex.Match(text, pattern) is { Success: true } m ? int.Parse(m.Groups[1].Value) : 0;
}

static void ScaleUp(string cs, int copies)
{
    using var c = new SqlConnection(cs);
    c.Open();
    int Exec(string sql) { using var cmd = new SqlCommand(sql, c) { CommandTimeout = 1200 }; return cmd.ExecuteNonQuery(); }
    object? Scalar(string sql) { using var cmd = new SqlCommand(sql, c) { CommandTimeout = 1200 }; return cmd.ExecuteScalar(); }
    if ((int)Scalar("SELECT CASE WHEN OBJECT_ID('dbo._Scale') IS NULL THEN 0 ELSE 1 END")! == 1)
    {
        Console.WriteLine($"scale: already applied ({Scalar("SELECT TOP 1 Copies FROM dbo._Scale")} copies)");
        return;
    }
    string[] tables = ["Athletes", "Leads", "TrialSessions", "EmailLogs", "AttendanceRecords", "Charges", "Payments", "Refunds", "FeedbackComplaints",
        "BeltPromotionRecords", "PromotionTestEvents", "PromotionTestParticipants", "TournamentEvents", "TournamentRosters", "RetentionFlags",
        "RetentionActions", "Campaigns", "CampaignTargets", "AuditLogs"];
    var sw = Stopwatch.StartNew();
    Exec("CREATE TABLE #map (Old uniqueidentifier NOT NULL, K int NOT NULL, New uniqueidentifier NOT NULL, PRIMARY KEY (Old, K))");
    var pks = new Dictionary<string, string>();
    foreach (var t in tables)
    {
        pks[t] = (string)Scalar($@"SELECT c.name FROM sys.indexes i JOIN sys.index_columns ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id
            JOIN sys.columns c ON c.object_id = i.object_id AND c.column_id = ic.column_id WHERE i.is_primary_key = 1 AND i.object_id = OBJECT_ID('dbo.[{t}]')")!;
        Exec($"INSERT #map (Old, K, New) SELECT [{pks[t]}], k.n, NEWID() FROM dbo.[{t}] CROSS JOIN (SELECT TOP ({copies}) ROW_NUMBER() OVER (ORDER BY (SELECT 1)) n FROM sys.objects) k");
    }
    Exec("EXEC sp_MSforeachtable 'ALTER TABLE ? NOCHECK CONSTRAINT ALL'");
    foreach (var t in tables)
    {
        var cols = new List<(string Name, string Type, bool Computed)>();
        using (var cmd = new SqlCommand($"SELECT c.name, TYPE_NAME(c.user_type_id), c.is_computed FROM sys.columns c WHERE c.object_id = OBJECT_ID('dbo.[{t}]') ORDER BY c.column_id", c))
        using (var r = cmd.ExecuteReader())
            while (r.Read()) cols.Add((r.GetString(0), r.GetString(1), r.GetBoolean(2)));
        var insert = cols.Where(x => !x.Computed && x.Type != "timestamp").ToList();
        string Expr((string Name, string Type, bool Computed) col) =>
            col.Name == pks[t] ? "m.New"
            : col.Name == "QrToken" ? "NULL"
            : col.Name == "SourceKey" ? "CASE WHEN t.SourceKey IS NULL THEN NULL ELSE LEFT(t.SourceKey, 140) + '#' + CAST(m.K AS varchar(3)) END"
            : col.Type == "uniqueidentifier" ? $"COALESCE((SELECT x.New FROM #map x WHERE x.Old = t.[{col.Name}] AND x.K = m.K), t.[{col.Name}])"
            : col.Type is "date" or "datetime" or "datetime2" or "datetimeoffset" ? $"DATEADD(year, -m.K, t.[{col.Name}])"
            : $"t.[{col.Name}]";
        var n = Exec($"INSERT INTO dbo.[{t}] ({string.Join(", ", insert.Select(x => $"[{x.Name}]"))}) SELECT {string.Join(", ", insert.Select(Expr))} " +
                     $"FROM dbo.[{t}] t JOIN #map m ON m.Old = t.[{pks[t]}]");
        Console.WriteLine($"scale: {t} +{n}");
    }
    Exec("EXEC sp_MSforeachtable 'ALTER TABLE ? WITH CHECK CHECK CONSTRAINT ALL'");
    Exec($"CREATE TABLE dbo._Scale (Copies int); INSERT dbo._Scale VALUES ({copies})");
    Exec("EXEC sp_updatestats");
    Console.WriteLine($"scale: done in {sw.Elapsed.TotalSeconds:0} s");
}

sealed class Plain : ISecretProtector
{
    public string Protect(string plain) => plain;
    public string Unprotect(string protectedValue) => protectedValue;
}

sealed class Recorder : IObserver<DiagnosticListener>, IObserver<KeyValuePair<string, object?>>
{
    private readonly object _gate = new();
    private readonly List<(string Sql, double Ms)> _commands = new();
    private readonly List<(double At, string What)> _events = new();
    private readonly Dictionary<System.Data.Common.DbCommand, double> _executing = new();
    public Stopwatch? Clock;
    public string Step = "";
    private readonly Dictionary<string, HashSet<string>> _steps = new();
    public IEnumerable<string> StepsFor(string sql)
    {
        lock (_gate)
        {
            var key = Norm(sql);
            return _steps.Where(kv => kv.Key.Length > 0 && (kv.Key.StartsWith(key[..Math.Min(key.Length, 150)]) || key.StartsWith(kv.Key[..Math.Min(kv.Key.Length, 150)])))
                .SelectMany(kv => kv.Value).Distinct().ToList();
        }
    }
    private static string Norm(string sql) => string.Join(' ', sql.Split((char[])['\r', '\n', '\t', ' '], StringSplitOptions.RemoveEmptyEntries));
    public void Reset() { lock (_gate) { _commands.Clear(); _events.Clear(); } }
    public List<(double At, string What)> Timeline() { lock (_gate) return _events.ToList(); }
    public int Count { get { lock (_gate) return _commands.Count; } }
    public double SqlMs { get { lock (_gate) return _commands.Sum(c => c.Ms); } }
    public IEnumerable<(double Ms, int Times, string Sql)> Slowest(int n)
    {
        lock (_gate)
            return _commands.GroupBy(c => c.Sql).Select(g => (g.Sum(x => x.Ms), g.Count(), Short(g.Key)))
                .OrderByDescending(x => x.Item1).Take(n).ToList();
    }
    public List<(double Ms, string Sql)> All() { lock (_gate) return _commands.Select(c => (c.Ms, c.Sql)).ToList(); }
    private static string Short(string sql)
    {
        var one = string.Join(' ', sql.Split((char[])['\r', '\n', '\t', ' '], StringSplitOptions.RemoveEmptyEntries));
        return one.Length > 260 ? one[..260] + "…" : one;
    }
    public void OnNext(DiagnosticListener listener)
    {
        if (listener.Name == Microsoft.EntityFrameworkCore.DbLoggerCategory.Name) listener.Subscribe(this);
    }
    public void OnNext(KeyValuePair<string, object?> e)
    {
        if (Clock is not null && (e.Value is CommandEventData || e.Value is DataReaderDisposingEventData))
        {
            var sql = e.Value is CommandEventData ce ? ce.Command.CommandText : ((DataReaderDisposingEventData)e.Value).Command.CommandText;
            var kind = e.Key.Split('.').Last();
            lock (_gate) _events.Add((Clock.Elapsed.TotalMilliseconds, kind + "  " + Short(sql)[..Math.Min(90, Short(sql).Length)]));
        }
        // A reader command = executing (CommandExecuted's duration, which includes waiting for memory or locks)
        // + reading the rows (the reader's own duration, reported when it is disposed). Others end at CommandExecuted.
        if (e.Key.EndsWith("CommandExecuting") && e.Value is CommandEventData started)
            lock (_gate)
            {
                var key = Norm(started.Command.CommandText);
                if (!_steps.TryGetValue(key, out var set)) _steps[key] = set = new();
                set.Add(Step);
            }
        if (e.Value is CommandExecutedEventData x)
        {
            if (x.ExecuteMethod == DbCommandMethod.ExecuteReader) lock (_gate) _executing[x.Command] = x.Duration.TotalMilliseconds;
            else lock (_gate) _commands.Add((x.Command.CommandText, x.Duration.TotalMilliseconds));
        }
        else if (e.Value is DataReaderDisposingEventData d)
            lock (_gate)
            {
                var executing = _executing.Remove(d.Command, out var ms) ? ms : 0;
                _commands.Add((d.Command.CommandText, executing + d.Duration.TotalMilliseconds));
            }
    }
    public void OnError(Exception error) { }
    public void OnCompleted() { }
}
