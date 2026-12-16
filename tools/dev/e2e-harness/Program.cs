// End-to-end check of architecture v2 on THROWAWAY databases (NTA_T_*) on .\NTA_MASTER, or on the
// server named in NTA_TEST_SERVER, e.g. (localdb)\MSSQLLocalDB, which needs no admin rights.
// Starts the real NTA.API (built DLL) on port 5099 pointed at the throwaway cloud databases.
using System.Diagnostics;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using NTA.DOMAIN.Entities.Branch;
using NTA.APPLICATION.Cloud;
using NTA.APPLICATION.Common;
using NTA.APPLICATION.Licensing;
using NTA.APPLICATION.Models;
using NTA.APPLICATION.Provider;
using NTA.APPLICATION.Services;
using NTA.APPLICATION.Sync;
using NTA.DOMAIN.Common;
using NTA.DOMAIN.Entities.Club;
using NTA.DOMAIN.Licensing;
using NTA.INFRASTRUCTURE.data;

var Server = Environment.GetEnvironmentVariable("NTA_TEST_SERVER") is { Length: > 0 } testServer ? testServer : @".\NTA_MASTER";
string Cs(string db) => $"Server={Server};Database={db};Integrated Security=true;TrustServerCertificate=true;Connect Timeout=90;Command Timeout=300";
string[] dbs = ["NTA_T_MasterLocal", "NTA_T_MasterCloud", "NTA_T_TenantCloud", "NTA_T_BranchMain", "NTA_T_Branch2", "NTA_T_Demo", "NTA_T_DemoBasic"];
// Once a day: no athlete is let in (Allowed or approved override) twice on the same local day.
bool NoDoubleLetIns(CrmsDatabases d)
{
    using var db = d.Branch();
    var bad = db.AttendanceRecords.Where(r => r.Status == AttendanceStatuses.Allowed || r.OverrideStatus == OverrideStatuses.Approved).ToList()
        .GroupBy(r => (r.AthleteId, AppClock.ToLocalDate(r.CheckInDateTime))).Where(g => g.Count() > 1).ToList();
    foreach (var g in bad)
        Console.WriteLine($"   DIAG double let-in {g.Key.AthleteId} on {g.Key.Item2}: " + string.Join(", ", g.Select(r => $"{AppClock.ToLocal(r.CheckInDateTime):HH:mm:ss} {r.Status}/{r.OverrideStatus} created {r.CreatedAt:HH:mm:ss}")));
    return bad.Count == 0;
}
const string Api = "http://localhost:5099";
const string Pw = "Test#12345";

int pass = 0, fail = 0;
void Check(bool ok, string what)
{
    if (ok) pass++; else fail++;
    Console.WriteLine($"  [{(ok ? "PASS" : "FAIL")}] {what}");
}
void Drop()
{
    using var c = new SqlConnection(Cs("master"));
    c.Open();
    foreach (var d in dbs)
        new SqlCommand($"IF DB_ID('{d}') IS NOT NULL BEGIN ALTER DATABASE [{d}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{d}]; END", c).ExecuteNonQuery();
}

Drop();
Process? api = null;
try
{
    var config = new Dictionary<string, string>
    {
        ["MasterLocal"] = Cs("NTA_T_MasterLocal"),
        ["MasterCloud"] = Cs("NTA_T_MasterCloud"),
        ["CloudT"] = Cs("NTA_T_TenantCloud"),
    };
    var master = new MasterDatabases(k => config.GetValueOrDefault(k));

    Console.WriteLine("1. Provider: local Master, library, admin");
    master.MigrateLocal();
    Console.WriteLine("   " + MasterSeeder.Seed(master));
    Console.WriteLine("   " + MasterSeeder.Seed(master) + " (second run)");
    var auth = new ProviderAuthService(master);
    Check(!auth.AnyAdmins(), "no provider admin yet");
    var created = auth.CreateFirstAdmin("owner@nta.dev", "Gym#Key2468", "Gym#Key2468");
    Check(created.Succeeded, "first super admin created");
    Check(!auth.CreateFirstAdmin("x@nta.dev", "Gym#Key2468", "Gym#Key2468").Succeeded, "second 'first admin' refused");
    Check(!auth.Login("owner@nta.dev", "wrong").Succeeded, "wrong password refused");
    var provider = auth.Login("owner@nta.dev", "Gym#Key2468");
    Check(provider.Succeeded, "super admin login");
    var session = provider.Value!;

    var library = new LibraryService(master, session);
    var tiers = library.Tiers();
    Check(tiers.Select(t => $"{t.Tier}:{t.MonthlyPrice:0}").SequenceEqual(["Basic:0", "Standard:999", "Premium:2799"]), "tiers & prices " + string.Join(", ", tiers.Select(t => $"{t.Tier} {t.MonthlyPrice:0} ({t.EnabledFeatures} features)")));
    var basicLib = library.Library("Basic");
    Check(basicLib.Count == Features.All.Count, $"library lists all {Features.All.Count} features");
    Check(basicLib.Where(f => f.Enabled).Select(f => f.Code).ToHashSet().SetEquals(Features.DefaultCodesFor("Basic")), "Basic defaults = accepted matrix");
    Check(!basicLib.First(f => f.Code == Features.Reports).Enabled, "Basic: Reports locked");

    Console.WriteLine("2. Provider: onboard a Premium tenant with 2 branches");
    var tenants = new TenantAdminService(master, session);
    var bad = tenants.Create(new NewTenantModel { Code = "x", Name = "", ContactEmail = "nope", Tier = "Premium", CloudCredentialKey = "Missing" });
    Check(!bad.Succeeded && bad.Errors.Count >= 4, "invalid tenant refused: " + bad.Errors.Count + " errors");
    var t = tenants.Create(new NewTenantModel
    {
        Code = "tenant-t", Name = "Test Club", ContactEmail = "club@test.ph", Tier = "Premium",
        PaidUntil = Clock.Today.AddMonths(1), MainBranchName = "Main Branch", CloudCredentialKey = "CloudT"
    });
    Check(t.Succeeded, "tenant created " + t.ErrorText);
    var companyId = t.Value;
    var b2 = tenants.AddBranch(companyId, "Branch 2", "Somewhere");
    Check(b2.Succeeded, "Branch 2 added (Premium, unlimited)");
    var detail = tenants.Get(companyId).Value!;
    var mainId = detail.Branches.Single(b => b.IsMain).BranchId;
    var mainKey = tenants.IssueKey(mainId).Value!.Key;
    var b2Key = tenants.IssueKey(b2.Value).Value!.Key;
    var oldKey = mainKey;
    mainKey = tenants.IssueKey(mainId).Value!.Key;   // re-issue: old one must be revoked
    Check(tenants.Get(companyId).Value!.Keys.Count(k => k.IsActive) == 2, "re-issuing a key revokes the previous one");
    Check(tenants.ApplyCloudSchema(companyId).Succeeded, "cloud tenant schema applied");

    Console.WriteLine("3. Provider: Sync Master to cloud");
    var masterSync = new MasterSyncService(master);
    var ms = masterSync.PushToCloud();
    Check(ms.Succeeded && ms.Pushed > 0 && ms.Pending == 0, ms.Message);
    Check(masterSync.PushToCloud().Pushed == 0, "second master sync pushes nothing");

    Console.WriteLine("4. Start NTA.API against the throwaway cloud");
    var apiDir = @"C:\Users\63960\source\repos\NTA.API";
    var psi = new ProcessStartInfo("dotnet", $@"bin\Debug\net10.0\NTA.API.dll --urls {Api}")
    { WorkingDirectory = apiDir, UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
    psi.Environment["ConnectionStrings__MasterCloud"] = config["MasterCloud"];
    psi.Environment["ConnectionStrings__CloudT"] = config["CloudT"];
    psi.Environment["ASPNETCORE_ENVIRONMENT"] = "Production";
    api = Process.Start(psi)!;
    api.OutputDataReceived += (_, e) => { if (e.Data?.Contains("fail", StringComparison.OrdinalIgnoreCase) == true) Console.WriteLine("   API: " + e.Data); };
    api.ErrorDataReceived += (_, e) => { if (!string.IsNullOrEmpty(e.Data)) Console.WriteLine("   API ERR: " + e.Data); };
    api.BeginOutputReadLine(); api.BeginErrorReadLine();
    using (var http = new HttpClient())
        for (var i = 0; i < 40; i++)
        {
            try { if ((await http.GetAsync(Api)).IsSuccessStatusCode) break; } catch { }
            await Task.Delay(500);
        }
    var cloud = new CloudApi(Api);
    var protector = new FakeProtector();

    Console.WriteLine("5. Main branch workstation: activation, sign-in, locks");
    var mainDb = new CrmsDatabases(Cs("NTA_T_BranchMain"));
    mainDb.Migrate();
    var mainLic = new LicenceService(mainDb, cloud, protector);
    Check(mainLic.LoadLocal() is null, "not activated yet");
    Check(!(await mainLic.ActivateAsync(oldKey, Pw)).Succeeded, "revoked key refused at activation");
    var act = await mainLic.ActivateAsync(mainKey, Pw);
    Check(act.Succeeded, "activated: " + (act.Succeeded ? $"{act.Value!.CompanyName} / {act.Value.BranchName} / {act.Value.Tier}" : act.ErrorText));
    Check(!(await mainLic.ActivateAsync(mainKey, Pw)).Succeeded, "second activation of the same DB refused");
    var licence = mainLic.LoadLocal()!;
    Check(mainDb.Identity is { IsMainBranch: true } && licence.BranchId == mainId, "identity = Master's Main BranchId");
    using (var db = mainDb.Branch())
    {
        Check(db.Branches.Single(b => b.IsMainBranch).BranchId == mainId && db.Branches.Count() == 2, "club Branch rows use Master's ids (Main + Branch 2, from the licence's branch list)");
        Check(db.MembershipPlans.Count() == 4 && db.Users.Count() == 4, "catalogs + 4 dev users seeded at Main");
        Check(db.BranchLicenses.Single().ProtectedSyncKey.StartsWith("P:"), "sync key stored protected");
    }
    var authSvc = new AuthService(mainDb);
    var login = authSvc.Login("admin@nta.local", Pw, licence);
    Check(login.Succeeded, "admin signs in at Main");
    var admin = login.Value!;
    Check(admin.Access(Features.Reports) == FeatureAccess.Full && admin.Access(Features.Consolidation) == FeatureAccess.Full, "Premium at Main: Reports + Consolidation Full");
    var desk = authSvc.Login("desk@nta.local", Pw, licence).Value!;

    Console.WriteLine("6. Record data through the services, then sync");
    var leads = new LeadService(mainDb, desk);
    var lk = leads.LoadLookups();
    var lead = leads.Save(new LeadFormModel
    {
        FirstName = "Lia", LastName = "Cruz", ContactNumber = "09171234567", Source = LeadSources.Facebook,
        InquiryReasonId = (Guid)lk.InquiryReasonOptions()[0].Value!, AssignedTo = desk.UserId,
        ScheduleTrial = true, TrialScheduledAt = DateTime.Now.AddDays(2)
    });
    Check(lead.Succeeded, "lead + inline trial saved " + lead.ErrorText);
    var athletes = new AthleteService(mainDb, desk);
    var model = athletes.NewAthlete(lk);
    model.FirstName = "Ben"; model.LastName = "Reyes"; model.Birthdate = new DateOnly(2001, 5, 1); model.Gender = Genders.Male;
    model.WeightKg = 60; model.Specialization = Specializations.Sparring; model.EmergencyContact = "Mom 0917 123 4567";
    model.MembershipPlanId = (Guid)lk.MembershipPlanOptions()[0].Value!;
    model.AmountTendered = AthleteService.Derive(model, lk).AmountDue;
    var reg = athletes.Register(model);
    Check(reg.Succeeded, "athlete registered with first payment " + reg.ErrorText);
    var fb = new FeedbackService(mainDb, desk).Log(new FeedbackFormModel
    { Type = FeedbackTypes.Complaint, SubjectStaffId = authSvc.Login("desk2@nta.local", Pw, licence).Value!.UserId, Description = "Late class start" });
    Check(fb.Succeeded, "feedback logged " + fb.ErrorText);
    using (var db = mainDb.Branch())
        Check(db.Athletes.All(a => a.BranchId == mainId) && db.Leads.All(l => l.BranchId == mainId) && db.Payments.All(p => p.BranchId == mainId),
            "BranchId stamped automatically on every new row");

    var sync = new CloudSyncService(mainDb, cloud, mainLic);
    var pending = sync.CountPending();
    var run = await sync.PushAsync();
    Check(run.State == SyncState.Synced && run.Pushed == pending && run.Pending == 0, $"Main pushed {run.Pushed}/{pending} rows: {run.Message}");
    using (var cdb = CrmsDbContextFactory.CreateBranchForSync(Cs("NTA_T_TenantCloud")))
    {
        Check(cdb.Athletes.Count() == 1 && cdb.Users.Count() == 4 && cdb.MembershipPlans.Count() == 4, "cloud tenant DB has Main's club data + records");
        Check(cdb.Users.All(u => u.LastLoginAt == null), "LastLoginAt (local-only) never reaches the cloud");
        Check(!cdb.BranchLicenses.Any(), "BranchLicense (local-only table) never synced");
    }

    Console.WriteLine("7. Edits and soft deletes travel too");
    using (var db = mainDb.Branch())
    {
        var l = db.Leads.Single();
        l.InterestNotes = "Edited after sync";
        db.SaveChanges();
        db.Remove(db.FeedbackComplaints.Single());
        db.SaveChanges();
    }
    run = await sync.PushAsync();
    using (var cdb = CrmsDbContextFactory.CreateBranchForSync(Cs("NTA_T_TenantCloud")))
    {
        Check(cdb.Leads.Single().InterestNotes == "Edited after sync", "edit reached the cloud");
        Check(cdb.FeedbackComplaints.IgnoreQueryFilters().Single().IsDeleted, "delete reached the cloud as a soft delete");
    }

    Console.WriteLine("8. Single-writer rule");
    var b2Db = new CrmsDatabases(Cs("NTA_T_Branch2"));
    b2Db.Migrate();
    var b2Lic = new LicenceService(b2Db, cloud, protector);
    var b2Act = await b2Lic.ActivateAsync(b2Key, Pw);
    // Lab 3: an additional branch activates by first downloading the club's staff and catalogs Main backed up.
    Check(b2Act.Succeeded && b2Db.Identity is { IsMainBranch: false }, "non-main activation downloads the club's data " + b2Act.ErrorText);
    using (var db = b2Db.Branch()) Check(db.Users.Count() == 4 && db.MembershipPlans.Count() == 4, "Branch 2 received Main's staff and plans");
    using (var db = b2Db.Branch())
    {
        db.MembershipPlans.Add(new MembershipPlan { Name = "Rogue", Price = 1, DurationMonths = 1 });
        try { db.SaveChanges(); Check(false, "branch 2 local write of club data blocked"); }
        catch (SingleWriterViolationException) { Check(true, "branch 2 local write of club data blocked"); }
    }
    try
    {
        await cloud.PushAsync(b2Key, "MembershipPlan", [new() { ["PlanId"] = Guid.NewGuid(), ["Name"] = "Rogue", ["Price"] = 1m, ["DurationMonths"] = 1, ["IsActive"] = true, ["CreatedAt"] = DateTime.UtcNow, ["UpdatedAt"] = DateTime.UtcNow, ["IsDeleted"] = false }]);
        Check(false, "API refuses club data from a non-main branch");
    }
    catch (CloudApiException ex) { Check(ex.Message.Contains("Main branch"), "API refuses club data from a non-main branch: " + ex.Message); }
    Guid athleteId;
    using (var cdb = CrmsDbContextFactory.CreateBranchForSync(Cs("NTA_T_TenantCloud"))) athleteId = cdb.Athletes.Single().AthleteId;
    try
    {
        await cloud.PushAsync(b2Key, "Lead", [new() { ["LeadId"] = Guid.NewGuid(), ["BranchId"] = mainId, ["FirstName"] = "Spoof", ["LastName"] = "X", ["Source"] = "WalkIn", ["Status"] = "New", ["InquiryReasonId"] = Guid.NewGuid(), ["AssignedTo"] = Guid.NewGuid(), ["CreatedAt"] = DateTime.UtcNow, ["UpdatedAt"] = DateTime.UtcNow, ["IsDeleted"] = false }]);
        Check(false, "API refuses rows tagged with another branch");
    }
    catch (CloudApiException ex) { Check(ex.Message.Contains("another branch"), "API refuses rows tagged with another branch: " + ex.Message); }
    try
    {
        await cloud.PushAsync(b2Key, "Lead", [new() { ["LeadId"] = Guid.NewGuid(), ["BranchId"] = b2.Value, ["FirstName"] = "Own", ["LastName"] = "Row", ["Source"] = "WalkIn", ["Status"] = "New", ["InquiryReasonId"] = Guid.NewGuid(), ["AssignedTo"] = Guid.NewGuid(), ["CreatedAt"] = DateTime.UtcNow, ["UpdatedAt"] = DateTime.UtcNow, ["IsDeleted"] = false }]);
        Check(true, "API accepts Branch 2's own rows (into the same cloud DB)");
    }
    catch (CloudApiException ex) { Check(false, "API accepts Branch 2's own rows: " + ex.Message); }
    using (var cdb = CrmsDbContextFactory.CreateBranchForSync(Cs("NTA_T_TenantCloud")))
        Check(cdb.Leads.Select(l => l.BranchId).Distinct().Count() == 2, "cloud tenant DB now holds rows of 2 branches (consolidation-ready)");

    Console.WriteLine("9. Plan changes: downgrade guard, downgrade, lapse");
    var down = tenants.ChangeSubscription(companyId, "Standard", Clock.Today, Clock.Today.AddMonths(1));
    Check(!down.Succeeded, "downgrade to 1-branch plan refused while 2 branches active: " + down.ErrorText);
    Check(tenants.SetBranchActive(b2.Value, false).Succeeded, "Branch 2 deactivated");
    Check(tenants.ChangeSubscription(companyId, "Standard", Clock.Today, Clock.Today.AddMonths(1)).Succeeded, "downgraded to Standard");
    masterSync.PushToCloud();
    var b2Licence = await cloud.GetLicenceAsync(b2Key);
    Check(b2Licence.IsSuspended && !b2Licence.IsMainBranch, "deactivated branch gets a read-only (suspended) licence, not a refusal");
    var refresh = await mainLic.RefreshAsync();
    licence = mainLic.LoadLocal()!;
    Check(refresh.Refreshed && licence.Tier == "Standard", "Main's licence refreshed to Standard: " + refresh.Message);
    admin = authSvc.Login("admin@nta.local", Pw, licence).Value!;
    Check(admin.Access(Features.Reports) == FeatureAccess.Full && admin.Access(Features.Consolidation) == FeatureAccess.None, "Standard: Reports Full, Consolidation None");

    Check(tenants.ChangeSubscription(companyId, "Standard", Clock.Today.AddDays(-70), Clock.Today.AddDays(-20)).Succeeded, "subscription back-dated (ended 20 days ago)");
    masterSync.PushToCloud();
    await mainLic.RefreshAsync();
    licence = mainLic.LoadLocal()!;
    admin = authSvc.Login("admin@nta.local", Pw, licence).Value!;
    Check(admin.LicenceStatus == LicenceStatus.Lapsed, "status Lapsed after the 14-day grace");
    Check(admin.Access(Features.Leads) == FeatureAccess.Full && admin.Access(Features.Reports) == FeatureAccess.ReadOnly, "Lapsed at Main: Basic Full, paid features read-only");
    desk = authSvc.Login("desk@nta.local", Pw, licence).Value!;
    var lockedWrite = new FeedbackService(mainDb, desk).Log(new FeedbackFormModel { Type = FeedbackTypes.Suggestion, SubjectStaffId = desk.UserId, Description = "Mats need cleaning" });
    Check(!lockedWrite.ErrorText.Contains("read-only"), "Basic feature (Feedback) still writable when lapsed");

    Check(tenants.ChangeSubscription(companyId, "Standard", Clock.Today.AddDays(-40), Clock.Today.AddDays(-5)).Succeeded, "ended 5 days ago");
    masterSync.PushToCloud();
    await mainLic.RefreshAsync();
    admin = authSvc.Login("admin@nta.local", Pw, mainLic.LoadLocal()!).Value!;
    Check(admin.LicenceStatus == LicenceStatus.Grace && admin.Access(Features.Reports) == FeatureAccess.Full, "Grace: everything still Full");

    Check(tenants.SetSuspended(companyId, true).Succeeded, "tenant suspended");
    masterSync.PushToCloud();
    await mainLic.RefreshAsync();
    desk = authSvc.Login("desk@nta.local", Pw, mainLic.LoadLocal()!).Value!;
    var suspendedWrite = new FeedbackService(mainDb, desk).Log(new FeedbackFormModel { Type = FeedbackTypes.Suggestion, SubjectStaffId = desk.UserId, Description = "x" });
    Check(desk.LicenceStatus == LicenceStatus.Suspended && !suspendedWrite.Succeeded && suspendedWrite.ErrorText.Contains("read-only"), "Suspended: writes refused, read-only: " + suspendedWrite.ErrorText);
    Check(new FeedbackService(mainDb, desk).List(new FeedbackFilter()).Count > 0, "Suspended: records still viewable");

    Console.WriteLine("10. Offline: cached licence still decides");
    var offline = new LicenceService(mainDb, new CloudApi("http://localhost:5999"), protector);
    var off = await offline.RefreshAsync();
    Check(!off.Refreshed && mainLic.LoadLocal()!.IsSuspended, "offline refresh keeps the cached licence: " + off.Message);

    Console.WriteLine("11. Demo data: 200 transactions or more, through the services");
    tenants.SetSuspended(companyId, false);
    tenants.ChangeSubscription(companyId, "Standard", Clock.Today, Clock.Today.AddMonths(1));
    masterSync.PushToCloud();
    var demoDb = new CrmsDatabases(Cs("NTA_T_Demo"));
    demoDb.Migrate();
    var demoLic = new LicenceService(demoDb, cloud, protector);
    Check((await demoLic.ActivateAsync(mainKey, Pw)).Succeeded, "demo DB activated");
    var sw = Stopwatch.StartNew();
    var demo = NTA.APPLICATION.Seeding.DemoDataSeeder.Seed(demoDb, demoLic.LoadLocal()!);
    Check(demo.Succeeded && demo.Value!.Transactions >= 200, $"demo seeded in {sw.Elapsed.TotalSeconds:0}s: {(demo.Succeeded ? demo.Value!.Transactions + " = " + demo.Value.Summary : demo.ErrorText)}");
    Check(!NTA.APPLICATION.Seeding.DemoDataSeeder.Seed(demoDb, demoLic.LoadLocal()!).Succeeded, "demo seeder refuses a non-empty database");
    using (var db = demoDb.Branch())
    {
        var leadsN = db.Leads.Count(); var trialsN = db.TrialSessions.Count(); var athletesN = db.Athletes.Count();
        var paymentsN = db.Payments.Count(); var checkinsN = db.AttendanceRecords.Count(); var feedbackN = db.FeedbackComplaints.Count();
        Console.WriteLine($"   DB: {leadsN} leads, {trialsN} trials, {athletesN} athletes, {paymentsN} payments, {checkinsN} check-ins ({db.AttendanceRecords.Count(a => a.Status == "Denied")} denied), {feedbackN} feedback, {db.EmailLogs.Count()} email drafts, {db.AuditLogs.Count()} audit rows");
        Check(leadsN + trialsN + athletesN + (paymentsN - athletesN) + checkinsN + feedbackN >= 200, "well over 200 records across the system");
        // Attendance differs from athlete to athlete (Lab 2 demo).
        var perAthlete = db.Athletes.Select(a => db.AttendanceRecords.Count(r => r.AthleteId == a.AthleteId && r.Status == "Allowed")).ToList();
        Check(perAthlete.Max() >= 30 && perAthlete.Count(n => n >= 20) >= 3 && perAthlete.Min() <= 5, $"varied attendance: {perAthlete.Min()} to {perAthlete.Max()} sessions, {perAthlete.Count(n => n >= 20)} with 20 or more");
        Check(db.Athletes.All(a => a.Email == null || a.Email.EndsWith("@example.com")) && db.Leads.All(l => l.Email == null || l.Email.EndsWith("@example.com")), "every demo address is @example.com");
        var testsN = db.PromotionTestEvents.ToList();
        Check(testsN.Count(t => t.Status == "Completed") >= 1 && testsN.Any(t => t.Status == "Open" && t.EventDate > Clock.Today) && testsN.Any(t => t.Status == "Cancelled"), $"tests: {string.Join(", ", testsN.Select(t => t.Name + " " + t.Status))}");
        Check(db.BeltPromotionRecords.Any() && db.PromotionTestParticipants.Any(p => p.Result == "Failed") && db.PromotionTestParticipants.Any(p => p.Result == "Pending"), $"{db.BeltPromotionRecords.Count()} promotions, failed and pending entries");
        Check(db.TournamentEvents.Count() == 2 && db.TournamentRosters.Any(r => r.DivisionText != null), "one submitted and one open tournament");
        Check(db.Refunds.Count() >= 2 && db.RetentionFlags.Any(f => f.Status == "Open") && db.RetentionFlags.Any(f => f.Status == "Resolved") && db.EquipmentItems.Count() == 9, $"{db.Refunds.Count()} refunds, {db.RetentionFlags.Count()} flags ({db.RetentionFlags.Count(f => f.Status == "Resolved")} resolved), 9 stock items");
        Check(db.EmailLogs.Any(e => e.Status == "Sent") && db.EmailLogs.Any(e => e.Status == "Draft-PendingReview"), $"emails: {db.EmailLogs.Count(e => e.Status == "Sent")} handled, {db.EmailLogs.Count(e => e.Status == "Draft-PendingReview")} waiting");
        Check(db.Charges.All(c => (c.ChargeType != "PromotionTest" && c.ChargeType != "Tournament") || db.PromotionTestParticipants.Any(p => p.FeeChargeId == c.ChargeId) || db.TournamentRosters.Any(r => r.FeeChargeId == c.ChargeId) || c.Status == "Void"), "every event fee belongs to an entry");
        // Standard and up: about a year of club life (Lab 2 revision, 2026-12-03), so Retention Insights has evidence.
        var oldest = Clock.UtcNow.AddDays(-381);
        Check(db.Leads.All(l => l.CreatedAt > oldest && l.CreatedAt <= Clock.UtcNow) && db.AttendanceRecords.All(a => a.CheckInDateTime <= Clock.UtcNow)
              && db.Leads.Any(l => l.CreatedAt < Clock.UtcNow.AddDays(-300)),
            "Standard demo: records over about a year, none in the future");
        var ended = db.RetentionActions.Select(a => a.ActionType).Distinct().Count();
        Check(ended >= 4, $"Standard demo: typed retention actions ({ended} kinds)");
        Check(db.Campaigns.Count(c => c.Status == "Ended") >= 1 && db.Campaigns.Any(c => c.Status == "Active"),
            $"Standard demo: one ended and one running campaign ({string.Join(", ", db.Campaigns.Select(c => c.Name + " " + c.Status))})");
        Check(db.Leads.Count(l => l.Status == "Converted") > 0 && db.Athletes.Count() == db.Payments.Count(p => p.Charge!.ChargeType == "Membership" && p.Charge.DueDate == p.Charge.Athlete!.EnrollmentDate) , "conversions present; every athlete has a first membership payment");
        Check(athletesN <= 80, $"a realistic club size for a year ({athletesN} athletes)");
        string[] femaleNames = ["Maria", "Angela", "Sofia", "Isabel", "Camille", "Beatriz", "Kristine", "Andrea", "Patricia", "Nicole", "Trisha", "Samantha", "Bianca", "Leah", "Mikaela", "Carmela", "Rosario", "Katrina", "Danica", "Hannah", "Julia", "Gabriela", "Angelica", "Theresa", "Monica"];
        var demoAthletes = db.Athletes.ToList();
        Check(demoAthletes.All(a => (a.Gender == Genders.Female) == femaleNames.Contains(a.FirstName)), "demo genders match first names");
        Check(demoAthletes.Select(a => a.FullName).Distinct().Count() == demoAthletes.Count && db.Leads.Select(l => l.FirstName + " " + l.LastName).Distinct().Count() == db.Leads.Count(),
            "demo full names are unique");
        Check(demoAthletes.Where(a => !string.IsNullOrWhiteSpace(a.Email)).All(a => a.EmailOptIn), "seeded athletes with an email have email updates on");
    }
    Check(NoDoubleLetIns(demoDb), "demo: no athlete let in twice on the same day");

    Console.WriteLine("11b. Demo data on a Basic licence");
    var basicDemo = new CrmsDatabases(Cs("NTA_T_DemoBasic"));
    basicDemo.Migrate();
    var basicLic = new LicenceService(basicDemo, cloud, protector);
    Check((await basicLic.ActivateAsync(mainKey, Pw)).Succeeded, "Basic demo DB activated");
    using (var db = basicDemo.Branch())
    {
        var lic = db.BranchLicenses.Single();
        lic.Tier = SubscriptionTiers.Basic;
        lic.GrantedFeatures = BranchLicense.Join(Features.DefaultCodesFor(SubscriptionTiers.Basic));
        db.SaveChanges();
    }
    var basicSeed = NTA.APPLICATION.Seeding.DemoDataSeeder.Seed(basicDemo, basicLic.LoadLocal()!);
    Check(basicSeed.Succeeded && basicSeed.Value!.Transactions >= 200, "Basic demo seeded: " + (basicSeed.Succeeded ? basicSeed.Value!.Summary : basicSeed.ErrorText));
    using (var db = basicDemo.Branch())
    {
        var basicTypes = db.Charges.GroupBy(c => c.ChargeType).Select(g => new { g.Key, N = g.Count() }).ToList();
        Check(basicTypes.All(t => t.Key is ChargeTypes.Membership or ChargeTypes.WalkIn) && basicTypes.Any(t => t.Key == ChargeTypes.WalkIn),
            "Basic demo: only membership + walk-in charges (" + string.Join(", ", basicTypes.Select(t => $"{t.Key} {t.N}")) + ")");
        Check(db.Athletes.ToList().Where(a => !string.IsNullOrWhiteSpace(a.Email)).All(a => a.EmailOptIn), "Basic demo: athletes with an email have email updates on");
        Check(!db.PromotionTestEvents.Any() && !db.TournamentEvents.Any() && !db.RetentionFlags.Any() && !db.EquipmentItems.Any() && !db.EmailLogs.Any(e => e.TemplateType == EmailTemplateTypes.Welcome), "Basic demo: no Standard records at all");
        var basicOldest = Clock.UtcNow.AddDays(-91);
        Check(db.Leads.All(l => l.CreatedAt > basicOldest && l.CreatedAt <= Clock.UtcNow) && db.AttendanceRecords.All(a => a.CheckInDateTime <= Clock.UtcNow) && db.Athletes.Count() <= 36,
            $"Basic demo: the last 90 days of a small club, unchanged ({db.Athletes.Count()} athletes)");
    }
    Check(NoDoubleLetIns(basicDemo), "Basic demo: no athlete let in twice on the same day");

    Console.WriteLine("13. Lab 1: Basic screens through their services (demo data)");
    var demoLicence = demoLic.LoadLocal()!;
    LicenceSnapshot Tier(string tier) => new(tier, Clock.Today.AddMonths(1), false, Features.DefaultCodesFor(tier).ToHashSet(), Features.DefaultCodesFor("Basic").ToHashSet());
    var demoAuth = new AuthService(demoDb);
    UserSession As(UserSession u, string tier, string? role = null) =>
        new(u.UserId, u.FullName, role ?? u.Role, u.BranchId, u.BranchName, u.IsMainBranch, u.CompanyName, Tier(tier));
    var dAdmin = demoAuth.Login("admin@nta.local", Pw, demoLicence).Value!;
    var dDesk = demoAuth.Login("desk@nta.local", Pw, demoLicence).Value!;
    var bAdmin = As(dAdmin, "Basic");
    var bDesk = As(dDesk, "Basic");
    var sAdmin = As(dAdmin, "Standard");

    // Dashboard
    var dash = new DashboardService(demoDb, bAdmin).Get();
    using (var db = demoDb.Branch())
    {
        var today2 = Clock.Today;
        var activeN = db.Athletes.ToList().Count(a => NTA.DOMAIN.Services.MembershipRules.EffectiveStatus(a.MembershipStatus, a.MembershipExpiryDate, today2) == MembershipStatuses.Active);
        var pendingN = db.Leads.Count(l => l.Status == LeadStatuses.New || l.Status == LeadStatuses.Contacted || l.Status == LeadStatuses.FollowUp);
        var openN = db.FeedbackComplaints.Count(f => f.Status == FeedbackStatuses.Pending || f.Status == FeedbackStatuses.UnderReview);
        Check(dash.CheckInsToday is not null && dash.PendingLeads is not null && dash.ActiveAthletes is not null && dash.OpenFeedback is not null, "dashboard: all 4 Basic cards present");
        Check(dash.ActiveAthletes!.Value == activeN && dash.PendingLeads!.Value == pendingN && dash.OpenFeedback!.Value == openN,
            $"dashboard numbers match the data (active {activeN}, pending leads {pendingN}, open feedback {openN}; check-ins today {dash.CheckInsToday!.Value})");
        Check(dash.RecentCheckIns.Count is > 0 and <= 10, $"dashboard: {dash.RecentCheckIns.Count} recent check-ins listed (ten at most)");
    }

    // Athlete records + profile
    var recordsB = new AthleteRecordService(demoDb, bAdmin);
    var recList = recordsB.List(new AthleteRecordFilter());
    using (var db = demoDb.Branch()) Check(recList.Count == db.Athletes.Count(), $"athlete records list all {recList.Count} athletes");
    var someAthlete = recList.First();
    var profB = recordsB.Profile(someAthlete.AthleteId).Value!;
    Check(profB.Promotions is null && profB.Tournaments is null && profB.PlanName == "Basic", "Basic profile: promotion + tournament history 'not in this plan'");
    Check(profB.BalanceDue is not null && profB.CanEdit, $"Basic profile shows attendance ({profB.SessionsAttended} sessions) and payments ({profB.BalanceDue}); Admin may edit");
    var profS = new AthleteRecordService(demoDb, sAdmin).Profile(someAthlete.AthleteId).Value!;
    Check(profS.Promotions is not null && profS.Tournaments is not null, "Standard profile: development history shown");
    Check(!new AthleteRecordService(demoDb, bDesk).Profile(someAthlete.AthleteId).Value!.CanEdit, "Desk Staff profile is view-only");
    var beltFilter = recordsB.List(new AthleteRecordFilter { BeltRankId = recordsB.LoadLookups().StartingBeltRankId });
    Check(beltFilter.Count > 0 && beltFilter.Select(r => r.BeltRank).Distinct().Count() == 1, "belt filter narrows the list");

    // The demo data follows today's date, so on some days too few memberships have lapsed for the
    // checks below (they use 5). Lapse the ones closest to expiry, so the result doesn't depend on the day.
    using (var db = demoDb.Branch())
    {
        var t0 = Clock.Today;
        var dayStart = AppClock.StartOfDayUtc(t0);
        string Status(Athlete a) => NTA.DOMAIN.Services.MembershipRules.EffectiveStatus(a.MembershipStatus, a.MembershipExpiryDate, t0);
        var everyone = db.Athletes.ToList();
        var busy = db.Charges.Where(c => c.Status == ChargeStatuses.Unpaid).Select(c => c.AthleteId).ToList()
            .Concat(db.AttendanceRecords.Where(r => r.CheckInDateTime >= dayStart).Select(r => r.AthleteId)).ToHashSet();
        var shortBy = Math.Max(0, 5 - everyone.Count(a => Status(a) == MembershipStatuses.Expired));
        foreach (var a in everyone.Where(a => Status(a) == MembershipStatuses.Active && !busy.Contains(a.AthleteId)).OrderBy(a => a.MembershipExpiryDate).Take(shortBy).ToList())
        {
            a.MembershipExpiryDate = t0.AddDays(-1);
            if (a.MembershipStartDate > t0.AddMonths(-1)) a.MembershipStartDate = t0.AddMonths(-1);
        }
        db.SaveChanges();
        Console.WriteLine($"   ({shortBy} memberships lapsed for the checks below)");
    }

    // Override workflow: a denied entry stays denied; staff request; an Admin approves or rejects.
    Guid expiredAthlete;
    using (var db = demoDb.Branch())
    {
        var t0 = Clock.Today;
        expiredAthlete = db.Athletes.ToList().First(a => NTA.DOMAIN.Services.MembershipRules.EffectiveStatus(a.MembershipStatus, a.MembershipExpiryDate, t0) != MembershipStatuses.Active).AthleteId;
    }
    var dashBefore = new DashboardService(demoDb, bAdmin).Get().CheckInsToday!.Value;
    var deskAttendance = new AttendanceService(demoDb, bDesk);
    var deniedIn = deskAttendance.CheckIn(expiredAthlete);
    Check(deniedIn.Succeeded && !deniedIn.Value!.IsAllowed, "expired member is DENIED at check-in (" + deniedIn.Value?.DenialReason + ")");
    Check(new DashboardService(demoDb, bAdmin).Get().CheckInsToday!.Value == dashBefore, "a recorded denied entry is NOT counted as a check-in on the dashboard");
    Check(deskAttendance.RequestOverride(deniedIn.Value!.AttendanceId, "Will pay renewal today").Succeeded, "desk records + requests an override");
    Check(!deskAttendance.RequestOverride(deniedIn.Value.AttendanceId, "again").Succeeded, "only one request per entry");
    var queue = new OperationsService(demoDb, bAdmin).Queue();
    Check(queue.DeniedCheckIns.Count == 1 && queue.DeniedCheckIns[0].AttendanceId == deniedIn.Value.AttendanceId && queue.DeniedCheckIns[0].Override.StartsWith("Requested by"),
        "the request waits in the Admin's queue: " + queue.DeniedCheckIns.FirstOrDefault()?.Override);
    using (var db = demoDb.Branch())
        Check(db.FeedbackComplaints.Count(f => f.Status == FeedbackStatuses.Pending || f.Status == FeedbackStatuses.UnderReview) == queue.OpenFeedback.Count, $"operations lists the {queue.OpenFeedback.Count} open feedback entries");
    var deskQueue = new OperationsService(demoDb, bDesk).Queue();
    Check(deskQueue.DeniedCheckIns.Count == 0 && deskQueue.OpenFeedback.Count == 0, "operations: Desk Staff get nothing (Admin only)");
    Check(!deskAttendance.ReviewOverride(deniedIn.Value.AttendanceId, true, "ok").Succeeded, "Desk Staff can't approve an override");
    Check(new DashboardService(demoDb, bAdmin).Get().CheckInsToday!.Note.Contains("override request"), "dashboard shows the waiting request");
    Check(new AttendanceService(demoDb, bAdmin).ReviewOverride(deniedIn.Value.AttendanceId, true, "Paid at the desk").Succeeded, "Admin approves the request");
    using (var db = demoDb.Branch())
    {
        var rec = db.AttendanceRecords.Single(r => r.AttendanceId == deniedIn.Value.AttendanceId);
        Check(rec.Status == AttendanceStatuses.Denied && rec.OverrideStatus == OverrideStatuses.Approved && rec.OverrideBy == bAdmin.UserId
              && rec.OverrideReason == "Paid at the desk" && rec.OverrideRequestNote == "Will pay renewal today" && rec.OverrideRequestedBy == bDesk.UserId,
            "entry stays Denied; the request, the approval and both people are recorded");
    }
    Check(new DashboardService(demoDb, bAdmin).Get().CheckInsToday!.Value == dashBefore + 1, "an APPROVED override counts as let in");
    Check(new OperationsService(demoDb, bAdmin).Queue().DeniedCheckIns.Count == 0, "a decided request leaves the queue");
    // Once a day: the athlete just let in by the approved override can't check in again today.
    var again = deskAttendance.CheckIn(expiredAthlete);
    Check(!again.Succeeded && again.ErrorText.Contains("once a day") && again.ErrorText.Contains("override"), "once a day: no second check-in after an approved override: " + again.ErrorText);
    Check(deskAttendance.Preview(expiredAthlete).Value!.CheckedInToday is not null, "check-in form is blocked for an athlete already let in today");
    List<Guid> notActive;
    using (var db = demoDb.Branch())
    {
        var t0 = Clock.Today;
        notActive = db.Athletes.ToList().Where(a => a.AthleteId != expiredAthlete
                && NTA.DOMAIN.Services.MembershipRules.EffectiveStatus(a.MembershipStatus, a.MembershipExpiryDate, t0) == MembershipStatuses.Expired)
            .Select(a => a.AthleteId).ToList();
    }
    Check(notActive.Count >= 4, $"{notActive.Count} more expired athletes for the next checks");
    var denied2 = deskAttendance.CheckIn(notActive[0]);
    deskAttendance.RequestOverride(denied2.Value!.AttendanceId, "Promises to pay next week");
    Check(new AttendanceService(demoDb, bAdmin).ReviewOverride(denied2.Value.AttendanceId, false, "Must renew first").Succeeded, "Admin rejects a request");
    using (var db = demoDb.Branch())
        Check(db.AttendanceRecords.Single(r => r.AttendanceId == denied2.Value.AttendanceId) is { OverrideStatus: OverrideStatuses.Rejected, LetIn: false }, "rejected: not let in");
    Check(new DashboardService(demoDb, bAdmin).Get().CheckInsToday!.Value == dashBefore + 1, "a rejected request is not counted as let in");
    Check(!new AttendanceService(demoDb, bAdmin).ReviewOverride(denied2.Value.AttendanceId, true, "changed mind").Succeeded, "a decided request can't be decided again");

    // Once a day for allowed athletes.
    var deskAtt = new AttendanceService(demoDb, bDesk);
    var free = new AthleteService(demoDb, bDesk).AthleteOptions().Select(o => (Guid)o.Value!)
        .Where(id => deskAtt.Preview(id).Value is { WillBeAllowed: true, CheckedInToday: null }).Take(3).ToList();
    Check(free.Count == 3, "3 active athletes not yet checked in today");
    var dashNow = new DashboardService(demoDb, bAdmin).Get().CheckInsToday!.Value;
    var firstIn = deskAtt.CheckIn(free[0]);
    var secondIn = deskAtt.CheckIn(free[0]);
    Check(firstIn.Succeeded && firstIn.Value!.IsAllowed && !secondIn.Succeeded && secondIn.ErrorText.Contains("already checked in today"),
        "once a day: a second check-in today is refused: " + secondIn.ErrorText);
    int RowsToday(Guid athlete) { using var db = demoDb.Branch(); var s0 = AppClock.StartOfDayUtc(Clock.Today); return db.AttendanceRecords.Count(r => r.AthleteId == athlete && r.CheckInDateTime >= s0); }
    Check(RowsToday(free[0]) == 1, "the refused attempt recorded nothing");
    Check(new DashboardService(demoDb, bAdmin).Get().CheckInsToday!.Value == dashNow + 1, "dashboard counts the athlete once");
    // Two desks at the same moment: exactly one check-in.
    var desk2 = As(demoAuth.Login("desk2@nta.local", Pw, demoLicence).Value!, "Basic");
    var both = await Task.WhenAll(new[] { bDesk, desk2 }.Select(u => Task.Run(() => new AttendanceService(demoDb, u).CheckIn(free[1]))));
    Check(both.Count(r => r.Succeeded) == 1 && both.Single(r => !r.Succeeded).ErrorText.Contains("once a day") && RowsToday(free[1]) == 1,
        "two desks at the same moment: exactly one check-in recorded");
    // The day lock: while another desk holds this athlete's day, a check-in waits for it.
    using (var holder = new SqlConnection(Cs("NTA_T_Demo")))
    {
        holder.Open();
        var htx = holder.BeginTransaction();
        var lockCmd = new SqlCommand("SELECT COUNT(*) FROM AttendanceRecords WITH (UPDLOCK, HOLDLOCK) WHERE AthleteId = @a AND CheckInDateTime >= @s AND CheckInDateTime < @e", holder, htx);
        lockCmd.Parameters.AddWithValue("@a", free[2]);
        lockCmd.Parameters.AddWithValue("@s", AppClock.StartOfDayUtc(Clock.Today));
        lockCmd.Parameters.AddWithValue("@e", AppClock.StartOfDayUtc(Clock.Today.AddDays(1)));
        lockCmd.ExecuteScalar();
        var waiting = Task.Run(() => new AttendanceService(demoDb, desk2).CheckIn(free[2]));
        await Task.Delay(2500);
        var waited = !waiting.IsCompleted;
        htx.Commit();
        var waitedResult = await waiting;
        Check(waited && waitedResult.Succeeded && waitedResult.Value!.IsAllowed, "day lock: the second desk waited for the first, then checked in");
    }
    // Denied earlier, renews, checks in: the earlier request can't be approved, and no new one can be asked.
    var renewer = notActive[1];
    var try1 = deskAtt.CheckIn(renewer);
    var try2 = deskAtt.CheckIn(renewer);
    Check(try1.Succeeded && !try1.Value!.IsAllowed && try2.Succeeded && !try2.Value!.IsAllowed, "a denied athlete may try again the same day (a denial is not a check-in)");
    Check(deskAtt.RequestOverride(try1.Value.AttendanceId, "Will renew now").Succeeded, "override requested for the first denied attempt");
    Check(deskAtt.Preview(renewer).Value!.DeniedEarlierToday?.Contains("waiting for an Admin") == true, "check-in form notes the earlier denial and the waiting request: " + deskAtt.Preview(renewer).Value!.DeniedEarlierToday);
    var secondRequest = deskAtt.RequestOverride(try2.Value!.AttendanceId, "asking again");
    Check(!secondRequest.Succeeded && secondRequest.ErrorText.Contains("already waiting"), "one waiting override request per athlete per day: " + secondRequest.ErrorText);
    var renewPay = new PaymentService(demoDb, bAdmin);
    var renewAmount = renewPay.GetContext(renewer).Value!.ChargeTypes.First(c => c.ChargeType == ChargeTypes.Membership).Price!.Value;
    Check(renewPay.RecordPayment(new PaymentFormModel { AthleteId = renewer, NewChargeType = ChargeTypes.Membership, NewChargeAmount = renewAmount, PaymentMethod = PaymentMethods.Cash, AmountTendered = renewAmount, PaymentDate = Clock.Today }).Succeeded,
        "the athlete renews at the desk");
    var try3 = deskAtt.CheckIn(renewer);
    Check(try3.Succeeded && try3.Value!.IsAllowed, "after renewing, the athlete checks in (allowed)");
    var lateApprove = new AttendanceService(demoDb, bAdmin).ReviewOverride(try1.Value.AttendanceId, true, "Renewed at the desk");
    Check(!lateApprove.Succeeded && lateApprove.ErrorText.Contains("Reject this request instead"), "the earlier request can't be approved any more: " + lateApprove.ErrorText);
    Check(!deskAtt.RequestOverride(try2.Value!.AttendanceId, "again").ErrorText.Contains("override (") && !deskAtt.RequestOverride(try2.Value.AttendanceId, "again").Succeeded,
        "no new override can be requested for a day the athlete was let in");
    Check(new AttendanceService(demoDb, bAdmin).ReviewOverride(try1.Value.AttendanceId, false, "Renewed and checked in").Succeeded, "the Admin rejects it instead");
    Check(NoDoubleLetIns(demoDb), "still no athlete let in twice on any day");
    Check(new AthleteService(demoDb, bDesk).AthleteOptions().Select(o => o.Label).Distinct().Count() == new AthleteService(demoDb, bDesk).AthleteOptions().Count, "athlete picker labels are unique (same-name athletes told apart)");

    // People
    var people = new PeopleService(demoDb, bAdmin);
    var coach = people.Save(new StaffFormModel { FullName = "Coach Lim", Email = "Coach.Lim@NTA.local", Role = UserRoles.Manager, Password = "Coach#2026" });
    Check(coach.Succeeded, "staff account added " + coach.ErrorText);
    Check(!people.Save(new StaffFormModel { FullName = "Dup", Email = "coach.lim@nta.local", Role = UserRoles.DeskStaff, Password = "Coach#2026" }).Succeeded, "duplicate email refused (any case)");
    Check(!people.Save(new StaffFormModel { FullName = "Short", Email = "short@nta.local", Role = UserRoles.DeskStaff, Password = "abc" }).Succeeded, "short password refused");
    var self = people.Get(bAdmin.UserId).Value!;
    self.IsActive = false;
    Check(!people.Save(self).Succeeded, "can't deactivate yourself");
    self.IsActive = true; self.Role = UserRoles.Manager;
    Check(!people.Save(self).Succeeded, "can't remove your own Admin role");
    var stale = new UserSession(coach.Value, "Coach Lim", UserRoles.Admin, bAdmin.BranchId, bAdmin.BranchName, true, bAdmin.CompanyName, Tier("Basic"));
    var onlyAdmin = new PeopleService(demoDb, stale).Get(bAdmin.UserId).Value!;
    onlyAdmin.IsActive = false;
    Check(new PeopleService(demoDb, stale).Save(onlyAdmin).ErrorText.Contains("only active Admin"), "the club's last active Admin can't be deactivated");
    Check(!new PeopleService(demoDb, bDesk).Save(new StaffFormModel { FullName = "X", Email = "x@nta.local", Role = UserRoles.DeskStaff, Password = "Longenough1" }).Succeeded, "Desk Staff can't manage staff");
    Check(people.ResetPassword(coach.Value, "NewCoach#99").Succeeded && demoAuth.Login("coach.lim@nta.local", "NewCoach#99", demoLicence).Succeeded, "password reset: new password signs in");
    Check(!demoAuth.Login("coach.lim@nta.local", "Coach#2026", demoLicence).Succeeded, "old password no longer works");
    var coachEdit = people.Get(coach.Value).Value!;
    coachEdit.IsActive = false;
    Check(people.Save(coachEdit).Succeeded && !demoAuth.Login("coach.lim@nta.local", "NewCoach#99", demoLicence).Succeeded, "deactivated account can't sign in");

    // Catalog
    var catalog = new CatalogService(demoDb, bAdmin);
    Check(catalog.List(CatalogKinds.Fees).Count == 1 && new CatalogService(demoDb, sAdmin).List(CatalogKinds.Fees).Count == 3, "fees: Basic lists Walk-in only, Standard all 3");
    var ages = catalog.List(CatalogKinds.AgeCategories);
    var firstAge = catalog.Get(CatalogKinds.AgeCategories, ages[0].Id).Value!;
    var overlap = catalog.Save(new CatalogItemModel { Kind = CatalogKinds.AgeCategories, Name = "Overlapper", Number1 = firstAge.Number1, Number2 = firstAge.Number1 });
    Check(!overlap.Succeeded && overlap.ErrorText.Contains("overlaps"), "overlapping age range refused: " + overlap.ErrorText);
    Guid movedAthleteId; Guid? oldWeightCat; CatalogItemModel weightCat;
    using (var db = demoDb.Branch())
    {
        var cats = db.WeightCategories.ToList();
        var a = db.Athletes.ToList().First(x => x.WeightCategoryId is { } w && cats.Single(c => c.WeightCategoryId == w).MinWeight < x.WeightKg);
        movedAthleteId = a.AthleteId; oldWeightCat = a.WeightCategoryId;
        weightCat = catalog.Get(CatalogKinds.WeightCategories, a.WeightCategoryId!.Value).Value!;
    }
    var oldMax = weightCat.Amount2;
    weightCat.Amount2 = weightCat.Amount;   // shrink the range to its minimum
    var shrink = catalog.Save(weightCat);
    using (var db = demoDb.Branch()) Check(shrink.Succeeded && shrink.Value!.Contains("athlete") && db.Athletes.Single(x => x.AthleteId == movedAthleteId).WeightCategoryId != oldWeightCat,
        "weight range change re-classifies athletes: " + (shrink.Succeeded ? shrink.Value : shrink.ErrorText));
    weightCat.Amount2 = oldMax;
    catalog.Save(weightCat);
    using (var db = demoDb.Branch()) Check(db.Athletes.Single(x => x.AthleteId == movedAthleteId).WeightCategoryId == oldWeightCat, "restoring the range moves them back");
    var topWeight = catalog.Get(CatalogKinds.WeightCategories, catalog.List(CatalogKinds.WeightCategories).Last().Id).Value!;
    Check(catalog.Save(topWeight).Succeeded, $"top weight class ({topWeight.Name} {topWeight.Amount}-{topWeight.Amount2} kg) can be edited");
    Check(catalog.ExistingSummary(CatalogKinds.BeltRanks, null).StartsWith("Existing: #1"), "editor lists the existing belts: " + catalog.ExistingSummary(CatalogKinds.BeltRanks, null)[..40]);
    var plan = catalog.Get(CatalogKinds.Plans, catalog.List(CatalogKinds.Plans)[0].Id).Value!;
    plan.Amount += 100;
    Check(catalog.Save(plan).Succeeded, "plan price changed");
    var activePlans = catalog.List(CatalogKinds.Plans).Where(p => p.IsActive).ToList();
    foreach (var p in activePlans.Skip(1)) catalog.SetActive(CatalogKinds.Plans, p.Id, false);
    Check(!catalog.SetActive(CatalogKinds.Plans, activePlans[0].Id, false).Succeeded, "the last active plan can't be switched off");
    foreach (var p in activePlans.Skip(1)) catalog.SetActive(CatalogKinds.Plans, p.Id, true);
    Check(catalog.List(CatalogKinds.Plans).Count(p => p.IsActive) == activePlans.Count, "plans switched back on");
    var other = catalog.List(CatalogKinds.InquiryReasons).Single(r => r.IsProtected);
    Check(!catalog.SetActive(CatalogKinds.InquiryReasons, other.Id, false).Succeeded, "'Other' inquiry reason can't be switched off");
    var belts = catalog.List(CatalogKinds.BeltRanks);
    var belt = catalog.Get(CatalogKinds.BeltRanks, belts[1].Id).Value!;
    belt.Number1 = 1;
    Check(catalog.Save(belt).ErrorText.Contains("already"), "belt order clash refused");
    // Renamed defaults stay renamed at the next start-up (start-up seeds the catalogs every time Main opens).
    string[] renameable = [CatalogKinds.BeltRanks, CatalogKinds.AgeCategories, CatalogKinds.WeightCategories, CatalogKinds.InquiryReasons, CatalogKinds.Plans, CatalogKinds.Promos];
    string Entries() => string.Join(" | ", renameable.Select(k => k + ": " + string.Join(", ", catalog.List(k).Select(r => r.Name).Order())));
    string StartUp() { try { return NTA.APPLICATION.Seeding.ClubCatalogSeeder.Seed(demoDb, "Main Branch", null).Summary; } catch (Exception ex) { return "FAILS: " + ex.GetBaseException().Message; } }
    Check(StartUp() == "Catalogs already up to date.", "start-up on an untouched catalog changes nothing");
    var originals = renameable.Select(k => catalog.Get(k, catalog.List(k)[0].Id).Value!).ToList();
    var renamedOk = originals.All(o => { var m = catalog.Get(o.Kind, o.Id!.Value).Value!; m.Name = o.Name + " X"; return catalog.Save(m).Succeeded; });
    var renamedEntries = Entries();
    var startUp = StartUp();
    Check(renamedOk && startUp == "Catalogs already up to date.", "a default renamed in all 6 lists: the next start-up works and changes nothing (" + startUp + ")");
    Check(Entries() == renamedEntries, "no renamed default is added back");
    Check(originals.All(o => catalog.Save(o).Succeeded), "renamed entries restored");
    using (var db = demoDb.Branch())
    {
        // As if seeded by an older release that didn't have this fee, trigger and email yet.
        db.Database.ExecuteSqlRaw("DELETE FROM ChargeFees WHERE ChargeType = 'Tournament'; DELETE FROM EmailTemplateConfigs WHERE TemplateType = 'AbsenceFollowUp'; DELETE FROM RiskRuleConfigs WHERE RuleType = 'NoAttendanceDays'");
        var topUp = StartUp();
        var absence = db.EmailTemplateConfigs.SingleOrDefault(t => t.TemplateType == EmailTemplateTypes.AbsenceFollowUp);
        Check(db.ChargeFees.Count() == 3 && absence?.TriggerRuleId is { } rid && db.RiskRuleConfigs.Single(r => r.RuleId == rid).RuleType == RiskRuleTypes.NoAttendanceDays,
            "system codes are still topped up (fee, trigger, email linked to its trigger): " + topUp);
    }
    Check(new CatalogService(demoDb, bDesk).List(CatalogKinds.Plans).Count == 0 && !new CatalogService(demoDb, bDesk).Save(plan).Succeeded, "Desk Staff can't see or change the catalog");

    // Configuration: automatic emails, each with its own trigger
    var config2 = new ConfigurationService(demoDb, bAdmin);
    var autoList = config2.List();
    Check(autoList.Count == 4 && autoList.Select(e => e.Trigger).Distinct().Count() == 4, "Basic: 4 built-in automatic emails: " + string.Join(" / ", autoList.Select(e => e.Trigger)));
    Check(config2.AvailableKinds().Count == 4, "Basic offers 4 triggers (trial, no-show, membership expiring, no attendance)");
    using (var db = demoDb.Branch())
    {
        var rules = db.RiskRuleConfigs.ToList();
        Check(EmailTemplates.BuiltIns.All(b => db.EmailTemplateConfigs.Single(t => t.TemplateType == b.TemplateType).TriggerRuleId is { } id && rules.Single(r => r.RuleId == id).RuleType == b.TriggerKind),
            "every built-in email is linked to its trigger");
    }
    // Decided 2026-11-24: Basic adds emails for leads only; athlete emails are added from Standard.
    var configS = new ConfigurationService(demoDb, sAdmin);
    var basicCustom = config2.New();
    basicCustom.Name = "Athlete email on Basic"; basicCustom.TriggerKind = RiskRuleTypes.MembershipExpiringDays; basicCustom.Days = 1; basicCustom.Subject = "x"; basicCustom.Body = "y";
    Check(!config2.Save(basicCustom).Succeeded && config2.CreatableKinds().All(k => k.ForLeads), "Basic can't add an athlete email (leads only)");
    var custom = configS.New();
    custom.Name = "Renewal reminder, 1 day before"; custom.TriggerKind = RiskRuleTypes.MembershipExpiringDays; custom.Days = 1;
    custom.Subject = "Tomorrow: your membership expires ({ExpiryDate})";
    var customSaved = configS.Save(custom);
    Check(customSaved.Succeeded && customSaved.Value!.StartsWith(EmailTemplates.CustomPrefix), "club adds its own email + trigger " + customSaved.ErrorText);
    Check(config2.List().Count == 5, "the new email is listed with its trigger");
    var dupName = configS.New(); dupName.Name = "renewal reminder, 1 DAY before";
    Check(!configS.Save(dupName).Succeeded, "duplicate email name refused");
    var wrongPh = configS.New(); wrongPh.Name = "Wrong placeholder"; wrongPh.Subject = "Trial at {TrialDateTime}";
    Check(!configS.Save(wrongPh).Succeeded, "a placeholder the trigger can't fill is refused");
    var tooEarly = configS.New(); tooEarly.Name = "Too early"; tooEarly.Days = 61;
    Check(!configS.Save(tooEarly).Succeeded, "days outside the trigger's range refused");
    var renewalTpl = config2.Get(EmailTemplateTypes.MembershipRenewal).Value!;
    renewalTpl.TriggerKind = RiskRuleTypes.NoAttendanceDays;
    Check(!config2.Save(renewalTpl).Succeeded, "a built-in email keeps its trigger kind");
    Check(!new ConfigurationService(demoDb, bDesk).Save(custom).Succeeded && new ConfigurationService(demoDb, bDesk).List().Count == 0, "Desk Staff can't see or change automatic emails");

    // Drafting: expiring memberships (consent respected), the club's own 1-day email, absences
    Guid reachable, optedOut, absentee;
    var optOutAt = Clock.UtcNow;
    using (var db = demoDb.Branch())
    {
        var t0 = Clock.Today;
        var all = db.Athletes.ToList();
        var actives = all.Where(a => NTA.DOMAIN.Services.MembershipRules.EffectiveStatus(a.MembershipStatus, a.MembershipExpiryDate, t0) == MembershipStatuses.Active).ToList();
        foreach (var a in all) a.EmailOptIn = false;   // start with nobody reachable
        var r1 = actives[0]; r1.Email = "r1@test.local"; r1.EmailOptIn = true; r1.MembershipExpiryDate = t0.AddDays(2);
        var r2 = actives[1]; r2.Email = "r2@test.local"; r2.EmailOptIn = false; r2.MembershipExpiryDate = t0.AddDays(2);
        // The absentee must not have been written to about an absence already: by design an earlier at-risk or
        // absence email covers the same absence, and the date-dependent demo data sometimes has one (2026-11-30).
        var writtenTo = db.EmailLogs.Where(e => e.RecipientType == EmailRecipientTypes.Athlete
                                                && (e.TemplateType == EmailTemplateTypes.AtRiskCheckIn || e.TemplateType == EmailTemplateTypes.AbsenceFollowUp))
            .Select(e => e.RecipientId).ToHashSet();
        var r3 = actives.Skip(2).First(a => !writtenTo.Contains(a.AthleteId)); r3.Email = "r3@test.local"; r3.EmailOptIn = true; r3.MembershipStartDate = t0.AddDays(-40); r3.MembershipExpiryDate = t0.AddDays(20);
        foreach (var rec in db.AttendanceRecords.Where(x => x.AthleteId == r3.AthleteId || x.AthleteId == r1.AthleteId).ToList())
            rec.CheckInDateTime = rec.AthleteId == r3.AthleteId ? rec.CheckInDateTime.AddDays(-40) : rec.CheckInDateTime;
        // r1 checked in today (only if not already: an athlete is let in once a day).
        var dayStart0 = AppClock.StartOfDayUtc(t0);
        if (!db.AttendanceRecords.Any(x => x.AthleteId == r1.AthleteId && x.CheckInDateTime >= dayStart0 && (x.Status == AttendanceStatuses.Allowed || x.OverrideStatus == OverrideStatuses.Approved)))
            db.AttendanceRecords.Add(new AttendanceRecord { AthleteId = r1.AthleteId, CheckInDateTime = Clock.UtcNow, Status = AttendanceStatuses.Allowed, RecordedBy = bDesk.UserId });
        reachable = r1.AthleteId; optedOut = r2.AthleteId; absentee = r3.AthleteId;
        db.SaveChanges();
    }
    var auto = new EmailAutomationService(demoDb, bAdmin);
    // The Standard demo covers a year, so these athletes may have older reminders: only this run's drafts count.
    var runStart = Clock.UtcNow.AddSeconds(-1);
    var expiringKey = $"expiring:{Clock.Today.AddDays(2):yyyyMMdd}";
    var firstRun = auto.GenerateDue();
    using (var db = demoDb.Branch())
    {
        Check(db.EmailLogs.Count(e => e.TemplateType == EmailTemplateTypes.MembershipRenewal && e.RecipientId == reachable && e.SourceKey == expiringKey) == 1, $"expiry reminder drafted 2 days before expiry (3-day trigger); this run drafted {firstRun}");
        Check(!db.EmailLogs.Any(e => e.RecipientId == optedOut && e.RecipientType == EmailRecipientTypes.Athlete && e.TemplateType == EmailTemplateTypes.MembershipRenewal && e.CreatedAt >= optOutAt), "nothing drafted for an athlete without email consent");
        Check(!db.EmailLogs.Any(e => e.TemplateType == customSaved.Value && e.RecipientId == reachable), "the club's 1-day reminder waits (2 days left)");
        var draft = db.EmailLogs.First(e => e.TemplateType == EmailTemplateTypes.MembershipRenewal && e.RecipientId == reachable && e.SourceKey == expiringKey);
        Check(draft.Subject!.Contains(NTA.APPLICATION.Common.AppClock.FormatDate(Clock.Today.AddDays(2))) && draft.Status == EmailStatuses.DraftPendingReview, "draft filled in, waiting for review: " + draft.Subject);
        Check(db.EmailLogs.Count(e => e.TemplateType == EmailTemplateTypes.AbsenceFollowUp && e.RecipientId == absentee) == 1, "absence email drafted after 7+ days without a check-in");
        Check(!db.EmailLogs.Any(e => e.TemplateType == EmailTemplateTypes.AbsenceFollowUp && e.RecipientId == reachable && e.CreatedAt >= runStart), "no absence email for someone who checked in today");
    }
    Check(auto.GenerateDue() == 0, "running again drafts nothing twice");
    using (var db = demoDb.Branch()) { db.Athletes.Single(a => a.AthleteId == reachable).MembershipExpiryDate = Clock.Today.AddDays(1); db.SaveChanges(); }
    auto.GenerateDue();
    using (var db = demoDb.Branch())
    {
        var mine = db.EmailLogs.Where(e => e.TemplateType == customSaved.Value && e.RecipientId == reachable).ToList();
        Check(mine.Count == 1 && mine[0].Subject!.StartsWith("Tomorrow:"), "the club's own 1-day reminder fires the day before: " + mine.FirstOrDefault()?.Subject);
    }
    Check(config2.SetActive(customSaved.Value!, false).Succeeded && config2.List().Single(e => e.TemplateType == customSaved.Value).Status == "Off", "an automatic email can be switched off");

    // Trial emails: timing + wording from the configuration
    var trialTpl = config2.Get(EmailTemplateTypes.TrialReminder).Value!;
    trialTpl.Subject = "{Foo} trial";
    Check(!config2.Save(trialTpl).Succeeded, "unknown placeholder refused");
    trialTpl.Subject = "See you on {TrialDateTime}, {FirstName}!";
    trialTpl.Days = 3;
    Check(config2.Save(trialTpl).Succeeded, "trial reminder reworded, timing 3 days");
    var leadsD = new LeadService(demoDb, bDesk);
    var lkD = leadsD.LoadLookups();
    var booked = leadsD.Save(new LeadFormModel
    {
        FirstName = "Tess", LastName = "Uy", ContactNumber = "09170000001", Email = "tess@example.com", Source = LeadSources.Facebook,
        InquiryReasonId = (Guid)lkD.InquiryReasonOptions()[0].Value!, AssignedTo = bDesk.UserId,
        ScheduleTrial = true, TrialScheduledAt = DateTime.Now.AddDays(2)
    });
    Check(booked.Succeeded, "lead with a trial in 2 days " + booked.ErrorText);
    Check(new TrialService(demoDb, bAdmin).GenerateDueReminders() >= 1, "reminder drafted (within the 3-day trigger)");
    using (var db = demoDb.Branch())
    {
        var draft = db.EmailLogs.Single(e => e.RecipientId == booked.Value && e.TemplateType == EmailTemplateTypes.TrialReminder);
        Check(draft.Subject!.StartsWith("See you on ") && draft.Subject.EndsWith(", Tess!"), "draft uses the club's wording: " + draft.Subject);
        Check(draft.Body!.Contains(bAdmin.CompanyName), "default body fills {ClubName}");
    }
    var trialReset = config2.Get(EmailTemplateTypes.TrialReminder).Value!;
    var kindDefault = EmailTemplates.Kind(RiskRuleTypes.TrialReminderLeadDays)!;
    trialReset.Subject = kindDefault.DefaultSubject; trialReset.Body = kindDefault.DefaultBody;
    Check(config2.Save(trialReset).Succeeded, "back to the default wording");
    using (var db = demoDb.Branch())
    {
        var stored = db.EmailTemplateConfigs.Single(t => t.TemplateType == EmailTemplateTypes.TrialReminder);
        Check(stored.Subject is null && stored.Body is null, "default wording stored as null (follows product updates)");
    }
    Check(config2.SetActive(EmailTemplateTypes.TrialNoShowFollowUp, false).Succeeded, "no-show follow-up switched off");
    var offLead = leadsD.Save(new LeadFormModel
    {
        FirstName = "Rico", LastName = "Off", ContactNumber = "09170000002", Email = "rico@example.com", Source = LeadSources.Facebook,
        InquiryReasonId = (Guid)lkD.InquiryReasonOptions()[0].Value!, AssignedTo = bDesk.UserId,
        ScheduleTrial = true, TrialScheduledAt = DateTime.Now.AddDays(5)
    });
    Guid offTrial;
    using (var db = demoDb.Branch()) offTrial = db.TrialSessions.Single(t => t.LeadId == offLead.Value).TrialId;
    Check(new TrialService(demoDb, bDesk).MarkNoShow(offTrial).Succeeded, "trial marked No-Show");
    using (var db = demoDb.Branch()) Check(!db.EmailLogs.Any(e => e.RecipientId == offLead.Value && e.TemplateType == EmailTemplateTypes.TrialNoShowFollowUp), "switched off: no follow-up drafted");
    Check(config2.SetActive(EmailTemplateTypes.TrialNoShowFollowUp, true).Succeeded, "no-show follow-up switched back on");
    var noShowLead = leadsD.Save(new LeadFormModel
    {
        FirstName = "Nina", LastName = "On", ContactNumber = "09170000003", Email = "nina@example.com", Source = LeadSources.Facebook,
        InquiryReasonId = (Guid)lkD.InquiryReasonOptions()[0].Value!, AssignedTo = bDesk.UserId,
        ScheduleTrial = true, TrialScheduledAt = DateTime.Now.AddDays(6)
    });
    using (var db = demoDb.Branch()) offTrial = db.TrialSessions.Single(t => t.LeadId == noShowLead.Value).TrialId;
    new TrialService(demoDb, bDesk).MarkNoShow(offTrial);
    using (var db = demoDb.Branch()) Check(db.EmailLogs.Any(e => e.RecipientId == noShowLead.Value && e.TemplateType == EmailTemplateTypes.TrialNoShowFollowUp), "switched on: follow-up drafted on No-Show");
    var tpl = config2.Get(EmailTemplateTypes.TrialReminder).Value!;
    tpl.Subject = "Your free trial at {ClubName}";
    config2.Save(tpl);

    // Audit logs
    var audit = new AuditLogService(demoDb, bAdmin);
    var allAudit = audit.List(new AuditFilter());
    var clubOnly = audit.List(new AuditFilter { Scope = AuditScopes.Club });
    Check(allAudit.Any(a => a.Scope == AuditScopes.Branch) && allAudit.Any(a => a.Scope == AuditScopes.Club), $"audit log merges branch + club-wide entries ({allAudit.Count})");
    Check(clubOnly.Count > 0 && clubOnly.All(a => a.Scope == AuditScopes.Club), "scope filter: club-wide only");
    Check(clubOnly.Any(a => a.Action == "Password reset") && clubOnly.Any(a => a.Record == "Membership Plan" && a.Details.Contains("Price")), "staff + catalog changes audited with details");
    var overrides = audit.List(new AuditFilter { Action = AuditActions.CheckInOverride });
    Check(overrides.Count > 0 && overrides.All(a => a.Action == "Override approved"), "action filter");
    Check(new AuditLogService(demoDb, bDesk).List(new AuditFilter()).Count == 0, "Desk Staff can't read the audit log");

    Console.WriteLine("14. Lab 1: new data syncs; an out-of-date cloud schema gets a clear message");
    var mAdmin = As(authSvc.Login("admin@nta.local", Pw, mainLic.LoadLocal()!).Value!, "Basic");
    var mPeople = new PeopleService(mainDb, mAdmin);
    var coach2 = mPeople.Save(new StaffFormModel { FullName = "Coach Sy", Email = "coach.sy@nta.local", Role = UserRoles.DeskStaff, Password = "Coach#2026" });
    Check(coach2.Succeeded && mPeople.ResetPassword(coach2.Value, "Coach#2027").Succeeded, "Main: staff added + password reset " + coach2.ErrorText);
    var mConfig = new ConfigurationService(mainDb, mAdmin);
    var mt = mConfig.Get(EmailTemplateTypes.TrialReminder).Value!;
    mt.Subject = "Your free trial at {ClubName}";
    Check(mConfig.Save(mt).Succeeded, "Main: email wording changed");
    var mainRun = await sync.PushAsync();
    Check(mainRun.State == SyncState.Synced && mainRun.Pending == 0, $"Main pushed {mainRun.Pushed} rows: {mainRun.Message}");
    using (var cdb = CrmsDbContextFactory.CreateBranchForSync(Cs("NTA_T_TenantCloud")))
    {
        Check(cdb.EmailTemplateConfigs.Single(t => t.TemplateType == EmailTemplateTypes.TrialReminder).Subject == "Your free trial at {ClubName}", "custom email wording reached the cloud");
        Check(cdb.TenantAuditLogs.Any(t => t.ActionType == AuditActions.PasswordReset), "club-wide audit rows reached the cloud");
        Check(cdb.Users.Any(u => u.Email == "coach.sy@nta.local"), "new staff account reached the cloud");
    }
    using (var cdb = CrmsDbContextFactory.CreateBranchForSync(Cs("NTA_T_TenantCloud")))
        Microsoft.EntityFrameworkCore.Infrastructure.AccessorExtensions.GetService<Microsoft.EntityFrameworkCore.Migrations.IMigrator>(cdb).Migrate("20261121051548_InitialBranch");
    async Task RestartApi()
    {
        api!.Kill(true); api.WaitForExit();
        api = Process.Start(psi)!;
        api.BeginOutputReadLine(); api.BeginErrorReadLine();
        using var http = new HttpClient();
        for (var i = 0; i < 40; i++)
        {
            try { if ((await http.GetAsync(Api)).IsSuccessStatusCode) break; } catch { }
            await Task.Delay(500);
        }
    }
    await RestartApi();
    var t2 = mConfig.Get(EmailTemplateTypes.TrialReminder).Value!;
    t2.Subject = "Changed again for {ClubName}";
    mConfig.Save(t2);
    var oldSchemaRun = await sync.PushAsync();
    Check(oldSchemaRun.State != SyncState.Synced && oldSchemaRun.Message.Contains("Apply cloud schema") && oldSchemaRun.Pending > 0,
        "old cloud schema: push refused with instructions, nothing lost: " + oldSchemaRun.Message);
    Check(tenants.ApplyCloudSchema(companyId).Succeeded, "provider applies the cloud schema");
    await RestartApi();
    var afterRun = await sync.PushAsync();
    Check(afterRun.State == SyncState.Synced && afterRun.Pending == 0, $"after the schema update the push succeeds: {afterRun.Message}");
    using (var cdb = CrmsDbContextFactory.CreateBranchForSync(Cs("NTA_T_TenantCloud")))
        Check(cdb.EmailTemplateConfigs.Single(t => t.TemplateType == EmailTemplateTypes.TrialReminder).Subject == "Changed again for {ClubName}", "the held-back change arrived");

    Console.WriteLine("15. Revenue: recorded, totalled, filtered (demo data)");
    // --- the RevenueTracking migration's backfill: roll the demo DB back one step, forward again.
    Guid changedAthlete = Guid.Empty, quarterlyId, annualId;
    using (var db = demoDb.Branch())
    {
        var plansNow = db.MembershipPlans.ToList();
        quarterlyId = plansNow.Single(p => p.Name == "Quarterly").PlanId;
        annualId = plansNow.Single(p => p.Name == "Annual").PlanId;
        // One athlete "switches" from Quarterly to Annual (their old charges were priced as Quarterly).
        changedAthlete = db.Charges.Where(c => c.ChargeType == ChargeTypes.Membership && c.Athlete!.MembershipPlanId == quarterlyId)
            .Select(c => c.AthleteId).FirstOrDefault();
        if (changedAthlete != Guid.Empty)
            db.Database.ExecuteSqlRaw("UPDATE Athletes SET MembershipPlanId = {0} WHERE AthleteId = {1}", annualId, changedAthlete);
    }
    using (var db = demoDb.Branch())
    {
        // Only a test rolls a database back: dismissed flags lose their notes on the way, so close them differently first.
        db.Database.ExecuteSqlRaw("UPDATE RetentionFlags SET Status = 'Resolved' WHERE Status = 'Dismissed'");
        Microsoft.EntityFrameworkCore.Infrastructure.AccessorExtensions.GetService<Microsoft.EntityFrameworkCore.Migrations.IMigrator>(db).Migrate("20261122102105_OverrideRequestsAndEmailAutomation");
    }
    demoDb.Migrate();
    using (var db = demoDb.Branch())
    {
        var memberships = db.Charges.Include(c => c.Athlete).Where(c => c.ChargeType == ChargeTypes.Membership).ToList();
        Check(memberships.Count > 0 && memberships.All(c => c.MembershipPlanId is not null), $"migration backfill: all {memberships.Count} membership charges got their plan");
        Check(memberships.Where(c => c.AthleteId != changedAthlete).All(c => c.MembershipPlanId == c.Athlete!.MembershipPlanId),
            "backfill: the athlete's plan (also where that plan's price was changed since)");
        var switched = memberships.Where(c => c.AthleteId == changedAthlete).ToList();
        Check(changedAthlete != Guid.Empty && switched.Count > 0 && switched.All(c => c.MembershipPlanId == quarterlyId),
            $"backfill: an athlete who switched plan keeps the plan actually paid for ({switched.Count} Quarterly charge(s))");
        Check(db.Charges.All(c => c.StandardPrice == null), "backfill: the catalog price of existing charges stays unknown (null)");
        if (changedAthlete != Guid.Empty)
            db.Database.ExecuteSqlRaw("UPDATE Athletes SET MembershipPlanId = {0} WHERE AthleteId = {1}", quarterlyId, changedAthlete);
    }

    // --- totals reconcile with the raw payment records
    var revenue = new RevenueService(demoDb, bAdmin);
    var allRev = revenue.Get(new RevenueFilter());
    using (var db = demoDb.Branch())
    {
        var live = db.Payments.Include(p => p.Charge).Where(p => !p.IsVoided).ToList();
        Check(allRev.Collected == live.Sum(p => p.AmountDue) && allRev.Payments == live.Count,
            $"all time: collected {AppClock.FormatMoney(allRev.Collected)} from {allRev.Payments} payments = the payment records");
        Check(allRev.Discounts == live.Sum(p => p.Charge!.DiscountAmount) && allRev.ListTotal == allRev.Collected + allRev.Discounts,
            $"discounts {AppClock.FormatMoney(allRev.Discounts)}; list price {AppClock.FormatMoney(allRev.ListTotal)} = collected + discounts");
        Check(live.Sum(p => p.AmountTendered - p.ChangeGiven) == allRev.Collected, "cash check: tendered − change = collected (change is never revenue)");
        var open = db.Charges.Where(c => c.Status == ChargeStatuses.Unpaid).ToList();
        Check(allRev.UnpaidNow == open.Sum(c => c.Amount) && allRev.UnpaidCharges == open.Count, $"unpaid now {AppClock.FormatMoney(allRev.UnpaidNow)} ({allRev.UnpaidCharges} open charges)");
    }
    var byType = allRev.Breakdown;
    Check(byType.Count > 1 && byType[^1].IsTotal && byType[^1].CollectedValue == allRev.Collected && byType.Where(r => !r.IsTotal).Sum(r => r.CollectedValue) == allRev.Collected,
        "by charge type: rows add up to the total: " + string.Join(", ", byType.Where(r => !r.IsTotal).Select(r => $"{r.Group} {r.Collected}")));
    Check(byType.Any(r => r.Group.StartsWith("Membership · ")) && byType.Where(r => !r.IsTotal && !r.Group.StartsWith("Membership")).All(r => !r.Group.Contains('·')),
        "membership is split by plan; other fees by type");
    foreach (var view in new[] { RevenueViews.ByMonth, RevenueViews.ByDay, RevenueViews.ByMethod, RevenueViews.ByStaff })
    {
        var r = revenue.Get(new RevenueFilter { View = view });
        Check(r.Breakdown.Where(x => !x.IsTotal).Sum(x => x.CollectedValue) == allRev.Collected && r.Breakdown.Where(x => !x.IsTotal).Sum(x => x.Payments) == allRev.Payments,
            $"view '{view}': {r.Breakdown.Count - 1} row(s) add up to the total");
    }
    var monthStart = new DateOnly(Clock.Today.Year, Clock.Today.Month, 1);
    var monthRev = revenue.Get(new RevenueFilter { From = monthStart, To = Clock.Today });
    var paidRows = new PaymentService(demoDb, bAdmin).List(new ChargeFilter { Status = ChargeStatuses.Paid, From = monthStart, To = Clock.Today });
    Check(monthRev.Collected == paidRows.Sum(r => r.AmountValue) && monthRev.Payments == paidRows.Count,
        $"this month: {AppClock.FormatMoney(monthRev.Collected)} = the Payments tab's paid total for the same dates");
    var cashRev = revenue.Get(new RevenueFilter { PaymentMethod = PaymentMethods.Cash });
    var otherRev = revenue.Get(new RevenueFilter { PaymentMethod = PaymentMethods.Other });
    Check(cashRev.Collected + otherRev.Collected == allRev.Collected, $"payment-type filter: cash {AppClock.FormatMoney(cashRev.Collected)} + other {AppClock.FormatMoney(otherRev.Collected)} = total");
    var staffOpts = revenue.StaffOptions();
    Check(staffOpts.Count > 1 && staffOpts.Sum(o => revenue.Get(new RevenueFilter { RecordedBy = (Guid)o.Value! }).Collected) == allRev.Collected,
        $"recorded-by filter: {staffOpts.Count} staff members add up to the total");
    var membershipOnly = revenue.Get(new RevenueFilter { ChargeType = ChargeTypes.Membership });
    Check(membershipOnly.Breakdown.Where(r => !r.IsTotal).All(r => r.Group.StartsWith("Membership")) && membershipOnly.Collected < allRev.Collected, "charge-type filter");
    var dashMoney = new DashboardService(demoDb, bAdmin).Get();
    Check(dashMoney.CollectedThisMonth?.Display == AppClock.FormatMoney(monthRev.Collected) && dashMoney.UnpaidBalances?.Display == AppClock.FormatMoney(allRev.UnpaidNow),
        $"dashboard money cards (Admin): {dashMoney.CollectedThisMonth?.Display} collected this month, {dashMoney.UnpaidBalances?.Display} unpaid ({dashMoney.CollectedThisMonth?.Note})");
    var deskDash = new DashboardService(demoDb, bDesk).Get();
    Check(deskDash.CollectedThisMonth is null && deskDash.UnpaidBalances is null && deskDash.CheckInsToday is not null, "Desk Staff dashboard: no money cards");
    Check(!new RevenueService(demoDb, bDesk).CanView && new RevenueService(demoDb, bDesk).Get(new RevenueFilter()).Payments == 0 && new RevenueService(demoDb, bDesk).StaffOptions().Count == 0,
        "Desk Staff can't read Revenue");

    // --- new payments: change not counted, a price change flagged, a void totalled separately
    var payB = new PaymentService(demoDb, bAdmin);
    var revAthlete = recList.First().AthleteId;
    var todayRev = new RevenueFilter { From = Clock.Today, To = Clock.Today, View = RevenueViews.Transactions };
    var before = revenue.Get(todayRev);
    var walkInFee = payB.LoadLookups().FeeFor(ChargeTypes.WalkIn)!.Value;
    var atClub = payB.RecordPayment(new PaymentFormModel { AthleteId = revAthlete, NewChargeType = ChargeTypes.WalkIn, NewChargeAmount = walkInFee, PaymentMethod = PaymentMethods.Cash, AmountTendered = 1000, PaymentDate = Clock.Today });
    var cheaper = payB.RecordPayment(new PaymentFormModel { AthleteId = revAthlete, NewChargeType = ChargeTypes.WalkIn, NewChargeAmount = walkInFee - 50, PaymentMethod = PaymentMethods.Other, AmountTendered = walkInFee - 50, PaymentDate = Clock.Today });
    Check(atClub.Succeeded && cheaper.Succeeded && atClub.Value!.ChangeGiven == 1000 - walkInFee, $"two walk-ins: one at the club price (change {AppClock.FormatMoney(atClub.Value?.ChangeGiven)}), one ₱50 cheaper");
    var afterTwo = revenue.Get(todayRev);
    Check(afterTwo.Collected == before.Collected + walkInFee + (walkInFee - 50) && afterTwo.Payments == before.Payments + 2, "today's collected rose by exactly the two amounts due (change not counted)");
    Check(afterTwo.PriceChanges == before.PriceChanges + 1 && afterTwo.PriceChangeDifference == before.PriceChangeDifference - 50, "price change counted: −₱50 against the club price");
    Check(afterTwo.Transactions.Single(x => x.PaymentId == cheaper.Value!.PaymentId).Notes.Contains("Price changed")
          && !afterTwo.Transactions.Single(x => x.PaymentId == atClub.Value!.PaymentId).Notes.Contains("Price changed"), "transactions: the cheaper walk-in is flagged, the other is not");
    using (var db = demoDb.Branch())
    {
        var priceAudit = db.AuditLogs.Where(a => a.ActionType == AuditActions.PriceChange).Select(a => a.Details).ToList();
        Check(priceAudit.Count == 1 && priceAudit[0]!.Contains("charged"), "price change written to the audit log: " + priceAudit.FirstOrDefault());
        var cheapCharge = db.Payments.Include(p => p.Charge).Single(p => p.PaymentId == cheaper.Value!.PaymentId).Charge!;
        Check(cheapCharge.StandardPrice == walkInFee && cheapCharge.MembershipPlanId is null, "walk-in charge keeps the club price, no plan");
    }
    Check(payB.VoidPayment(atClub.Value!.PaymentId, "test void").Succeeded, "Admin voids one walk-in");
    var afterVoid = revenue.Get(todayRev);
    Check(afterVoid.Collected == afterTwo.Collected - walkInFee && afterVoid.Voided == before.Voided + walkInFee && afterVoid.VoidedPayments == before.VoidedPayments + 1,
        "void: no longer collected, totalled under Voided");
    Check(afterVoid.Transactions.Single(x => x.PaymentId == atClub.Value!.PaymentId) is { IsVoided: true } voidedRow && voidedRow.Notes.Contains("test void"),
        "transactions keep the voided payment, with its reason");
    Check(revenue.Get(new RevenueFilter()).UnpaidNow == allRev.UnpaidNow + walkInFee, "the voided walk-in's charge is unpaid again");

    // --- plan locks: Basic raises only membership + walk-in charges
    var payS = new PaymentService(demoDb, sAdmin);
    Check(payB.ChargeableTypes().SequenceEqual([ChargeTypes.Membership, ChargeTypes.WalkIn]) && payS.ChargeableTypes().SequenceEqual(payB.ChargeableTypes()),
        "new charges: membership + walk-in on every plan (event fees come from their events, from Standard)");
    var ctxB = payB.GetContext(revAthlete).Value!;
    Check(ctxB.ChargeTypes.All(c => c.ChargeType is ChargeTypes.Membership or ChargeTypes.WalkIn) && !ctxB.FeeAmounts.ContainsKey(ChargeTypes.PromotionTest),
        "Basic payment form offers no promotion-test / tournament fee");
    var promoFee = payS.LoadLookups().FeeFor(ChargeTypes.PromotionTest)!.Value;
    var refused = payB.RecordPayment(new PaymentFormModel { AthleteId = revAthlete, NewChargeType = ChargeTypes.PromotionTest, NewChargeAmount = promoFee, PaymentMethod = PaymentMethods.Cash, AmountTendered = promoFee, PaymentDate = Clock.Today });
    Check(!refused.Succeeded && refused.ErrorText.Contains("added to the event"), "Basic: a new promotion-test fee is refused: " + refused.ErrorText);
    Check(!payS.RecordPayment(new PaymentFormModel { AthleteId = revAthlete, NewChargeType = ChargeTypes.PromotionTest, NewChargeAmount = promoFee, PaymentMethod = PaymentMethods.Cash, AmountTendered = promoFee, PaymentDate = Clock.Today }).Succeeded,
        "Standard: it is raised by the event, not here");
    // A fee charge with no event (recorded before events existed).
    using (var db = demoDb.Branch()) { db.Charges.Add(new Charge { AthleteId = revAthlete, ChargeType = ChargeTypes.PromotionTest, Amount = promoFee, Status = ChargeStatuses.Unpaid, DueDate = Clock.Today }); db.SaveChanges(); }
    var openPromo = payB.GetContext(revAthlete).Value!.OpenCharges.Single(c => c.Label.StartsWith("Promotion Test"));
    Check(payB.RecordPayment(new PaymentFormModel { AthleteId = revAthlete, ExistingChargeId = openPromo.ChargeId, PaymentMethod = PaymentMethods.Cash, AmountTendered = promoFee, PaymentDate = Clock.Today }).Succeeded,
        "Basic (e.g. after a downgrade): an open promotion-test charge can still be paid");
    Check(payB.ChargeTypeFilterOptions().Any(o => (string)o.Value! == ChargeTypes.PromotionTest) && new PaymentService(demoDb, bDesk).ChargeTypeFilterOptions().Count >= 2,
        "Basic charge-type filter still lists promotion tests already on record");

    // --- renewal records its plan and the club price; the profile totals the athlete's payments
    var renewPrice = payB.GetContext(revAthlete).Value!.ChargeTypes.First(c => c.ChargeType == ChargeTypes.Membership).Price!.Value;
    var renewed = payB.RecordPayment(new PaymentFormModel { AthleteId = revAthlete, NewChargeType = ChargeTypes.Membership, NewChargeAmount = renewPrice, PaymentMethod = PaymentMethods.Cash, AmountTendered = renewPrice, PaymentDate = Clock.Today });
    using (var db = demoDb.Branch())
    {
        var ch = db.Payments.Include(p => p.Charge).ThenInclude(c => c!.Athlete).Single(p => p.PaymentId == renewed.Value!.PaymentId).Charge!;
        Check(renewed.Succeeded && ch.MembershipPlanId == ch.Athlete!.MembershipPlanId && ch.StandardPrice == renewPrice, "renewal records its plan and the club price");
        var paidSum = db.Payments.Where(p => !p.IsVoided && p.Charge!.AthleteId == revAthlete).Select(p => p.AmountDue).ToList().Sum();
        var prof = new AthleteRecordService(demoDb, bAdmin).Profile(revAthlete).Value!;
        Check(prof.PaidToDate!.StartsWith(AppClock.FormatMoney(paidSum)), "athlete profile: paid to date " + prof.PaidToDate);
    }

    // --- registration + sync: the new charge columns reach the cloud
    using (var db = mainDb.Branch())
        Check(db.Charges.Where(c => c.ChargeType == ChargeTypes.Membership).All(c => c.MembershipPlanId != null && c.StandardPrice != null),
            "Main: registrations recorded their plan and club price");
    var mPay = new PaymentService(mainDb, mAdmin);
    var mAthleteId = (Guid)new AthleteService(mainDb, mAdmin).AthleteOptions()[0].Value!;
    var mPrice = mPay.GetContext(mAthleteId).Value!.ChargeTypes.First(c => c.ChargeType == ChargeTypes.Membership).Price!.Value;
    var mRenew = mPay.RecordPayment(new PaymentFormModel { AthleteId = mAthleteId, NewChargeType = ChargeTypes.Membership, NewChargeAmount = mPrice, PaymentMethod = PaymentMethods.Cash, AmountTendered = mPrice, PaymentDate = Clock.Today });
    var mRun = await sync.PushAsync();
    using (var cdb = CrmsDbContextFactory.CreateBranchForSync(Cs("NTA_T_TenantCloud")))
    {
        var cloudCharge = cdb.Payments.Include(p => p.Charge).Single(p => p.PaymentId == mRenew.Value!.PaymentId).Charge!;
        Check(mRenew.Succeeded && mRun.State == SyncState.Synced && cloudCharge.MembershipPlanId is not null && cloudCharge.StandardPrice == mPrice,
            "Main renewal synced: plan and club price reached the cloud");
    }

    Console.WriteLine("16. Overrides shown as allowed; renewal on another plan (stacked); every payment audited; void restores");
    // --- an approved override is displayed as allowed everywhere; only a refused/unreviewed denial says Denied
    var attB = new AttendanceService(demoDb, bAdmin);
    var allAtt = attB.List(new AttendanceFilter());
    Check(allAtt.Single(r => r.AttendanceId == deniedIn.Value!.AttendanceId).Status == AttendanceDisplayStatuses.AllowedByOverride, "approved override listed as 'Allowed (override)'");
    Check(allAtt.Single(r => r.AttendanceId == denied2.Value!.AttendanceId).Status == AttendanceDisplayStatuses.Denied, "rejected request stays 'Denied'");
    // An athlete who is still expired and not in today. notActive[2] used to be taken blindly, but the revenue checks above
    // renew recList's first athlete, which is the same person on some days' demo data (2026-12-15: let in, so nothing to override).
    var deskPreview = new AttendanceService(demoDb, bDesk);
    var pendingAthlete = notActive.Skip(2).First(id => id != notActive[3] && deskPreview.Preview(id).Value is { WillBeAllowed: false, CheckedInToday: null });
    if (pendingAthlete != notActive[2])
        Console.WriteLine($"      (the third expired athlete was {(deskPreview.Preview(notActive[2]).Value!.WillBeAllowed ? "renewed meanwhile" : "in already today")}; another one is used)");
    var pendingIn = new AttendanceService(demoDb, bDesk).CheckIn(pendingAthlete);
    var pendingAsk = pendingIn.Succeeded ? new AttendanceService(demoDb, bDesk).RequestOverride(pendingIn.Value!.AttendanceId, "will pay") : null;
    Check(pendingIn.Succeeded && pendingAsk!.Succeeded, "a new request is waiting" + (pendingIn.Succeeded ? pendingAsk!.Succeeded ? "" : ": override refused: " + pendingAsk.ErrorText : ": check-in refused: " + pendingIn.ErrorText));
    Check(attB.List(new AttendanceFilter()).Single(r => r.AttendanceId == pendingIn.Value!.AttendanceId).Status == AttendanceDisplayStatuses.OverridePending, "waiting request listed as 'Override pending'");
    Check(new OperationsService(demoDb, bAdmin).Queue().DeniedCheckIns.Any(r => r.AttendanceId == pendingIn.Value!.AttendanceId), "Operations still lists the waiting request");
    // Within the last 30 days: the list shows at most the newest 1,000 check-ins, and the Standard demo has a year of them.
    // (60 days held 670 to 1,000 allowed check-ins depending on the day's demo data, so the check failed now and then at the cap.)
    var since = Clock.Today.AddDays(-30);
    var deniedFilter = attB.List(new AttendanceFilter { From = since, Status = AttendanceDisplayStatuses.Denied });
    var overrideFilter = attB.List(new AttendanceFilter { From = since, Status = AttendanceDisplayStatuses.AllowedByOverride });
    var pendingFilter = attB.List(new AttendanceFilter { From = since, Status = AttendanceDisplayStatuses.OverridePending });
    var allowedFilter = attB.List(new AttendanceFilter { From = since, Status = AttendanceDisplayStatuses.Allowed });
    Check(deniedFilter.All(r => r.Status == AttendanceDisplayStatuses.Denied) && overrideFilter.All(r => r.Status == AttendanceDisplayStatuses.AllowedByOverride)
          && pendingFilter.All(r => r.Status == AttendanceDisplayStatuses.OverridePending) && allowedFilter.All(r => r.Status == AttendanceDisplayStatuses.Allowed)
          && deniedFilter.Count + overrideFilter.Count + pendingFilter.Count + allowedFilter.Count == attB.List(new AttendanceFilter { From = since }).Count && allowedFilter.Count < 1000,
        $"status filter matches what is shown: {allowedFilter.Count} allowed, {overrideFilter.Count} by override, {pendingFilter.Count} pending, {deniedFilter.Count} denied");
    var overrideProfile = new AthleteRecordService(demoDb, bAdmin).Profile(expiredAthlete).Value!;
    Check(overrideProfile.RecentCheckIns.Count > 0 && overrideProfile.RecentCheckIns[0].Status == AttendanceDisplayStatuses.AllowedByOverride && overrideProfile.SessionsAttended > 0,
        "athlete profile history shows the override as 'Allowed (override)': " + overrideProfile.RecentCheckIns[0].Note);
    Check(new DashboardService(demoDb, bAdmin).Get().RecentCheckIns.Any(r => r.Status == AttendanceDisplayStatuses.AllowedByOverride), "dashboard recent check-ins show 'Allowed (override)'");

    // --- renewal on another plan while the current one is active: stacks and switches the plan
    var payA = new PaymentService(demoDb, bAdmin);
    var lk16 = payA.LoadLookups();
    Guid monthlyId, annualPlanId; decimal annualPrice; int activePlanCount;
    using (var db = demoDb.Branch())
    {
        var plansAll = db.MembershipPlans.ToList();
        monthlyId = plansAll.Single(p => p.Name == "Monthly").PlanId;
        annualPlanId = plansAll.Single(p => p.Name == "Annual").PlanId;
        annualPrice = plansAll.Single(p => p.Name == "Annual").Price!.Value;
        activePlanCount = plansAll.Count(p => p.IsActive);
    }
    Guid stacker; DateOnly stackFrom;
    using (var db = demoDb.Branch())
    {
        var t0 = Clock.Today;
        // Not one of the athletes whose dates the email checks set by hand: the migration replay in section 15
        // keeps their hand-set expiry in their latest charge, so their periods aren't plain plan lengths.
        var handSet = new[] { reachable, optedOut, absentee };
        var a0 = db.Athletes.ToList().First(a => !handSet.Contains(a.AthleteId) && a.MembershipPlanId == monthlyId && a.MembershipExpiryDate > t0 && a.MembershipStatus != MembershipStatuses.Suspended);
        (stacker, stackFrom) = (a0.AthleteId, a0.MembershipExpiryDate!.Value);
    }
    var ctx = payA.GetContext(stacker).Value!;
    var planOptions = ctx.ChargeTypes.Where(t => t.ChargeType == ChargeTypes.Membership).ToList();
    Check(planOptions.Count == activePlanCount && planOptions[0].IsCurrentPlan && planOptions[0].PlanId == monthlyId && planOptions.Select(m => m.Key).Distinct().Count() == planOptions.Count,
        "payment form offers every plan, current plan first: " + string.Join(" | ", planOptions.Select(m => m.Label)));
    var annualOption = planOptions.Single(m => m.PlanId == annualPlanId);
    Check(annualOption.Label.Contains("switch from Monthly") && annualOption.Price == annualPrice, "the Annual option: " + annualOption.Label);
    var auditsBefore = 0;
    using (var db = demoDb.Branch()) auditsBefore = db.AuditLogs.Count(a => a.ActionType == AuditActions.PaymentRecord);
    var annualPaid = payA.RecordPayment(new PaymentFormModel { AthleteId = stacker, NewChargeType = ChargeTypes.Membership, MembershipPlanId = annualPlanId,
        NewChargeAmount = annualPrice, PaymentMethod = PaymentMethods.Cash, AmountTendered = annualPrice, PaymentDate = Clock.Today });
    Check(annualPaid.Succeeded && annualPaid.Value!.MembershipExtendedTo == stackFrom.AddMonths(12) && annualPaid.Value.PlanChangedTo == "Annual",
        $"Annual bought on an active Monthly plan: stacked onto {AppClock.FormatDate(stackFrom)}, now until {AppClock.FormatDate(annualPaid.Value?.MembershipExtendedTo)} " + annualPaid.ErrorText);
    using (var db = demoDb.Branch())
    {
        var a1 = db.Athletes.Single(a => a.AthleteId == stacker);
        Check(a1.MembershipPlanId == annualPlanId && a1.MembershipStartDate == stackFrom && a1.MembershipExpiryDate == stackFrom.AddMonths(12)
              && NTA.DOMAIN.Services.MembershipRules.EffectiveStatus(a1.MembershipStatus, a1.MembershipExpiryDate, Clock.Today) == MembershipStatuses.Active,
            "athlete now on Annual: latest period starts at the old expiry, still Active today");
        var ch1 = db.Payments.Include(p => p.Charge).Single(p => p.PaymentId == annualPaid.Value!.PaymentId).Charge!;
        Check(ch1.MembershipPlanId == annualPlanId && ch1.DueDate == stackFrom && ch1.StandardPrice == annualPrice, "the charge records the Annual plan, its period start and the club price");
        var audit1 = db.AuditLogs.Where(a => a.ActionType == AuditActions.PaymentRecord && a.EntityId == annualPaid.Value!.PaymentId).Select(a => a.Details).ToList();
        Check(audit1.Count == 1 && audit1[0]!.Contains("plan changed from Monthly to Annual") && audit1[0]!.Contains("Membership · Annual"),
            "audit log: " + audit1.FirstOrDefault());
    }
    Check(new AthleteRecordService(demoDb, bAdmin).Profile(stacker).Value!.MembershipPeriod.Contains("renewed ahead"), "profile explains the renewal paid ahead: " + new AthleteRecordService(demoDb, bAdmin).Profile(stacker).Value!.MembershipPeriod);
    var athletesB = new AthleteService(demoDb, bAdmin);
    var editModel = athletesB.Get(stacker).Value!;
    editModel.ContactNumber = "09171112222";
    Check(athletesB.Update(editModel).Succeeded, "athlete edited (phone number)");
    using (var db = demoDb.Branch())
        Check(db.Athletes.Single(a => a.AthleteId == stacker).MembershipExpiryDate == stackFrom.AddMonths(12), "the edit keeps the paid expiry");
    Check(payA.GetContext(stacker).Value!.ChargeTypes.First().PlanId == annualPlanId, "next renewal defaults to the new current plan (Annual)");

    // --- void the Annual renewal: plan, start and expiry return to the Monthly period; an edit can't re-grant it
    DateOnly previousStart;
    using (var db = demoDb.Branch())
        previousStart = db.Charges.Where(c => c.AthleteId == stacker && c.ChargeType == ChargeTypes.Membership && c.Status != ChargeStatuses.Void
                                              && c.MembershipPlanId != annualPlanId && c.DueDate <= stackFrom).Max(c => c.DueDate)!.Value;
    var expectedExpiry = previousStart.AddMonths(1) < stackFrom ? previousStart.AddMonths(1) : stackFrom;
    Check(payA.VoidPayment(annualPaid.Value!.PaymentId, "wrong plan").Succeeded, "Admin voids the Annual payment");
    var annualCharge = payA.GetContext(stacker).Value!.OpenCharges.Single(c => c.Label.StartsWith("Membership"));
    Check(payA.VoidCharge(annualCharge.ChargeId, "wrong plan").Succeeded, "...and the charge");
    using (var db = demoDb.Branch())
    {
        var a2 = db.Athletes.Single(a => a.AthleteId == stacker);
        Check(a2.MembershipPlanId == monthlyId && a2.MembershipExpiryDate == expectedExpiry && a2.MembershipStartDate == previousStart,
            $"void restored the Monthly period: {AppClock.FormatDate(a2.MembershipStartDate)} – {AppClock.FormatDate(a2.MembershipExpiryDate)}");
    }
    var editAgain = athletesB.Get(stacker).Value!;
    editAgain.ContactNumber = "09173334444";
    Check(athletesB.Update(editAgain).Succeeded, "athlete edited again");
    using (var db = demoDb.Branch())
        Check(db.Athletes.Single(a => a.AthleteId == stacker).MembershipExpiryDate == expectedExpiry, "the edit does not re-grant the voided period");

    // --- after a lapse, a renewal on another plan starts on the received-at date
    var lapsed = notActive[3];
    var quarterly = payA.GetContext(lapsed).Value!.ChargeTypes.Single(t => t.PlanName == "Quarterly");
    var lapsedPaid = payA.RecordPayment(new PaymentFormModel { AthleteId = lapsed, NewChargeType = ChargeTypes.Membership, MembershipPlanId = quarterly.PlanId,
        NewChargeAmount = quarterly.Price, PaymentMethod = PaymentMethods.Cash, AmountTendered = quarterly.Price, PaymentDate = Clock.Today });
    Check(lapsedPaid.Succeeded && lapsedPaid.Value!.MembershipExtendedTo == Clock.Today.AddMonths(3), $"lapsed athlete renews on Quarterly: starts today, until {AppClock.FormatDate(lapsedPaid.Value?.MembershipExtendedTo)}");
    var offPlan = payA.RecordPayment(new PaymentFormModel { AthleteId = lapsed, NewChargeType = ChargeTypes.Membership, MembershipPlanId = Guid.NewGuid(),
        NewChargeAmount = 100, PaymentMethod = PaymentMethods.Cash, AmountTendered = 100, PaymentDate = Clock.Today });
    Check(!offPlan.Succeeded && offPlan.ErrorText.Contains("plan was not found"), "an unknown plan is refused");

    // --- every payment is in the audit log: renewal, fee, open charge, enrollment
    var walkIn = payA.RecordPayment(new PaymentFormModel { AthleteId = lapsed, NewChargeType = ChargeTypes.WalkIn, NewChargeAmount = lk16.FeeFor(ChargeTypes.WalkIn), PaymentMethod = PaymentMethods.Other, AmountTendered = 300, PaymentDate = Clock.Today });
    var regModel = athletesB.NewAthlete(athletesB.LoadLookups());
    regModel.FirstName = "Audit"; regModel.LastName = "Enrollee"; regModel.Birthdate = new DateOnly(2010, 5, 5); regModel.Gender = Genders.Female;
    regModel.WeightKg = 40; regModel.Specialization = "Poomsae"; regModel.EmergencyContact = "Mom 09170000000";
    regModel.GuardianName = "Mom Enrollee"; regModel.GuardianContactNumber = "09170000000";
    regModel.MembershipPlanId = monthlyId; regModel.PaymentMethod = PaymentMethods.Cash; regModel.PaymentDate = Clock.Today;
    regModel.AmountTendered = AthleteService.Derive(regModel, athletesB.LoadLookups()).AmountDue;
    var enrolled = athletesB.Register(regModel);
    Check(walkIn.Succeeded && enrolled.Succeeded, "a walk-in and an enrollment recorded " + walkIn.ErrorText + enrolled.ErrorText);
    using (var db = demoDb.Branch())
    {
        var paymentAudits = db.AuditLogs.Where(a => a.ActionType == AuditActions.PaymentRecord).ToList();
        Check(paymentAudits.Count == auditsBefore + 4, $"4 payments since -> 4 'Payment recorded' entries ({paymentAudits.Count - auditsBefore})");
        Check(paymentAudits.Any(a => a.EntityId == walkIn.Value!.PaymentId && a.Details!.Contains("Walk-in for") && a.Details.Contains("other") && a.Details.Contains("change ₱50.00")),
            "walk-in audited with amount, payment type, tendered and change");
        Check(paymentAudits.Any(a => a.Details!.Contains("Audit Enrollee") && a.Details.Contains("enrollment")), "enrollment payment audited: " + paymentAudits.FirstOrDefault(a => a.Details!.Contains("Audit Enrollee"))?.Details);
        var voidAudits = db.AuditLogs.Count(a => a.EntityId == annualPaid.Value!.PaymentId);
        Check(voidAudits == 2, "the voided Annual payment has both entries: recorded + voided");
    }
    Check(new AuditLogService(demoDb, bAdmin).ActionOptions().Any(o => o.Label == "Payment recorded")
          && new AuditLogService(demoDb, bAdmin).List(new AuditFilter { Action = AuditActions.PaymentRecord }).Count >= 4, "Audit Logs: 'Payment recorded' filter works");
    Check(NoDoubleLetIns(demoDb), "still no athlete let in twice on any day");

    Console.WriteLine("12. Pure entitlement rules");
    var granted = Features.DefaultCodesFor("Premium").ToHashSet();
    var basic = Features.DefaultCodesFor("Basic").ToHashSet();
    var today = new DateOnly(2026, 11, 21);
    LicenceSnapshot L(DateOnly? end, bool susp = false) => new("Premium", end, susp, granted, basic);
    Check(Entitlements.Access(L(null), Features.Catalog, false, today) == FeatureAccess.None, "Main-only feature hidden at a non-main branch");
    Check(Entitlements.Access(L(today.AddDays(-15)), Features.Leads, false, today) == FeatureAccess.ReadOnly, "lapsed: non-main branch read-only even for Basic features");
    Check(Entitlements.Access(L(today.AddDays(-14)), Features.Consolidation, true, today) == FeatureAccess.Full, "day 14 of grace still Full");
    Check(Entitlements.Access(L(today.AddDays(-15)), Features.Consolidation, true, today) == FeatureAccess.ReadOnly, "day 15 lapsed: paid feature read-only");
}
catch (Exception ex)
{
    fail++;
    Console.WriteLine("  [FAIL] exception: " + ex);
}
finally
{
    try { api?.Kill(true); } catch { }
    SqlConnection.ClearAllPools();
    Drop();
    Console.WriteLine($"\nRESULT: {pass} passed, {fail} failed (throwaway databases dropped)");
}

sealed class FakeProtector : ISecretProtector
{
    public string Protect(string secret) => "P:" + Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(secret));
    public string Unprotect(string p) => System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(p[2..]));
}
