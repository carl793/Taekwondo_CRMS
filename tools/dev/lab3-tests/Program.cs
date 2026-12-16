// Lab 3 (Premium, branching) end to end, on THROWAWAY databases (NTA_T_L3_*) on LocalDB by default
// (or NTA_TEST_SERVER). Starts the real NTA.API (Debug build) on port 5097 against the throwaway cloud.
//   Phase 1: data between branches (download route, non-Main activation, branch scope at Main)
//   Phase 2: branch requests (club → API → cloud Master → Provider approve/decline)
//   Phase 3: consolidated reports and revenue at Main
//   Phase 4 (9.37): adding branches the standard way, again and again: request → approve → the workstation appears →
//            key (database created only then) → set-up with the branch's own Admin → Main takes it in; rehearsal reset
using System.Diagnostics;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using NTA.APPLICATION.Cloud;
using NTA.APPLICATION.Common;
using NTA.APPLICATION.Licensing;
using NTA.APPLICATION.Models;
using NTA.APPLICATION.Provider;
using NTA.APPLICATION.Services;
using NTA.APPLICATION.Sync;
using NTA.DOMAIN.Common;
using NTA.DOMAIN.Entities.Branch;
using NTA.DOMAIN.Licensing;
using NTA.INFRASTRUCTURE.data;
using NTA.INFRASTRUCTURE.sync;
using NTA.Tools.RemoveDemoBranch;

var Server = Environment.GetEnvironmentVariable("NTA_TEST_SERVER") is { Length: > 0 } testServer ? testServer : @"(localdb)\MSSQLLocalDB";
string Cs(string db) => $"Server={Server};Database={db};Integrated Security=true;TrustServerCertificate=true;Connect Timeout=90;Command Timeout=300";
string[] names = ["NTA_T_L3_MasterLocal", "NTA_T_L3_MasterCloud", "NTA_T_L3_Cloud", "NTA_T_L3_Main", "NTA_T_L3_B2", "NTA_T_L3_B3"];
const string Api = "http://localhost:5097";
const string Pw = "Test#12345";

int pass = 0, fail = 0;
void Check(bool ok, string what)
{
    if (ok) pass++; else fail++;
    Console.WriteLine($"  [{(ok ? "PASS" : "FAIL")}] {what}");
}
void Section(string s) => Console.WriteLine(s);
void Drop()
{
    using var c = new SqlConnection(Cs("master"));
    c.Open();
    // The fixed ones, plus every branch database phase 4 creates (NTA_T_L3_<branch>).
    var all = names.ToList();
    using (var r = new SqlCommand("SELECT name FROM sys.databases WHERE name LIKE 'NTA[_]T[_]L3[_]%'", c).ExecuteReader())
        while (r.Read()) all.Add(r.GetString(0));
    foreach (var d in all.Distinct())
        new SqlCommand($"IF DB_ID('{d}') IS NOT NULL BEGIN ALTER DATABASE [{d}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{d}]; END", c).ExecuteNonQuery();
}
var listFile = Path.Combine(Path.GetTempPath(), "nta-l3-branch-workstations.json");
if (File.Exists(listFile)) File.Delete(listFile);

Drop();
Process? api = null;
try
{
    // ------------------------------------------------------------------ provider set-up
    Section("1. Provider: a Premium club with its Main branch");
    var config = new Dictionary<string, string>
    {
        ["MasterLocal"] = Cs("NTA_T_L3_MasterLocal"),
        ["MasterCloud"] = Cs("NTA_T_L3_MasterCloud"),
        ["CloudL3"] = Cs("NTA_T_L3_Cloud"),
    };
    var master = new MasterDatabases(k => config.GetValueOrDefault(k));
    master.MigrateLocal();
    MasterSeeder.Seed(master);
    var auth = new ProviderAuthService(master);
    auth.CreateFirstAdmin("owner@nta.dev", "Gym#Key2468", "Gym#Key2468");
    var provider = auth.Login("owner@nta.dev", "Gym#Key2468").Value!;
    var tenants = new TenantAdminService(master, provider);
    var created = tenants.Create(new NewTenantModel
    {
        Code = "tenant-l3", Name = "Branch Club", ContactEmail = "club@test.ph", Tier = "Premium",
        PaidUntil = Clock.Today.AddMonths(2), MainBranchName = "Main Branch", CloudCredentialKey = "CloudL3"
    });
    Check(created.Succeeded, "Premium club created " + created.ErrorText);
    var companyId = created.Value;
    var mainId = tenants.Get(companyId).Value!.Branches.Single(b => b.IsMain).BranchId;
    var mainKey = tenants.IssueKey(mainId).Value!.Key;
    Check(tenants.ApplyCloudSchema(companyId).Succeeded, "cloud schema applied");
    var masterSync = new MasterSyncService(master);
    Check(masterSync.PushToCloud().Succeeded, "Master synced to cloud");

    Section("2. NTA.API against the throwaway cloud");
    var psi = new ProcessStartInfo("dotnet", $@"bin\Debug\net10.0\NTA.API.dll --urls {Api}")
    { WorkingDirectory = @"C:\Users\63960\source\repos\NTA.API", UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
    psi.Environment["ConnectionStrings__MasterCloud"] = config["MasterCloud"];
    psi.Environment["ConnectionStrings__CloudL3"] = config["CloudL3"];
    psi.Environment["ASPNETCORE_ENVIRONMENT"] = "Production";
    api = Process.Start(psi)!;
    api.OutputDataReceived += (_, e) => { if (e.Data?.Contains("fail", StringComparison.OrdinalIgnoreCase) == true) Console.WriteLine("   API: " + e.Data); };
    api.ErrorDataReceived += (_, e) => { if (!string.IsNullOrEmpty(e.Data)) Console.WriteLine("   API ERR: " + e.Data); };
    api.BeginOutputReadLine(); api.BeginErrorReadLine();
    var up = false;
    using (var http = new HttpClient())
        for (var i = 0; i < 60 && !up; i++)
        {
            try { up = (await http.GetAsync(Api)).IsSuccessStatusCode; } catch { }
            if (!up) await Task.Delay(500);
        }
    Check(up, "API is up");
    var cloud = new CloudApi(Api);
    var protector = new FakeProtector();

    // ------------------------------------------------------------------ Phase 1
    Section("3. Main: activation, records, first sync");
    var mainDb = new CrmsDatabases(Cs("NTA_T_L3_Main"));
    mainDb.Migrate();
    var mainLic = new LicenceService(mainDb, cloud, protector);
    Check((await mainLic.ActivateAsync(mainKey, Pw)).Succeeded, "Main activated");
    var mainAuth = new AuthService(mainDb);
    UserSession MainAs(string email) => mainAuth.Login(email, Pw, mainLic.LoadLocal()!).Value!;
    var mainAdmin = MainAs("admin@nta.local");
    var mainDesk = MainAs("desk@nta.local");
    Guid Register(CrmsDatabases dbs, UserSession who, string first, string last)
    {
        var svc = new AthleteService(dbs, who);
        var lk = svc.LoadLookups();
        var m = svc.NewAthlete(lk);
        m.FirstName = first; m.LastName = last; m.Birthdate = new DateOnly(2000, 3, 1); m.Gender = Genders.Male; m.WeightKg = 70;
        m.Specialization = Specializations.Sparring; m.EmergencyContact = "Mom 0917 123 4567";
        m.MembershipPlanId = (Guid)lk.MembershipPlanOptions()[0].Value!;
        m.PaymentMethod = PaymentMethods.Cash; m.PaymentDate = AppClock.Today; m.AmountTendered = AthleteService.Derive(m, lk).AmountDue;
        var r = svc.Register(m);
        if (!r.Succeeded) throw new Exception("register: " + r.ErrorText);
        return r.Value;
    }
    // Plan prices start empty (never assumed): Main's Admin sets them first.
    var catalog = new CatalogService(mainDb, mainAdmin);
    foreach (var plan in catalog.List(CatalogKinds.Plans))
    {
        var item = catalog.Get(CatalogKinds.Plans, plan.Id).Value!;
        item.Amount = 1500;
        catalog.Save(item);
    }
    var mainAthlete = Register(mainDb, mainDesk, "Mara", "Main");
    var mainSync = new CloudSyncService(mainDb, cloud, mainLic);
    var run = await mainSync.SyncAsync();
    Check(run.State == SyncState.Synced && run.Pushed > 0 && run.Downloaded == 0 && run.Pending == 0, $"Main synced: {run.Pushed} pushed, {run.Downloaded} downloaded ({run.Message})");

    Section("4. The provider adds Branch 2; Main's branch list follows Master");
    var b2Id = tenants.AddBranch(companyId, "Branch 2", "Toril").Value;
    var b2Key = tenants.IssueKey(b2Id).Value!.Key;
    masterSync.PushToCloud();
    run = await mainSync.SyncAsync();
    using (var db = mainDb.Branch())
        Check(db.Branches.Count() == 2 && db.Branches.Any(b => b.BranchId == b2Id && !b.IsMainBranch && b.BranchName == "Branch 2"), "Main's Branch table now lists Branch 2 (from the licence answer)");
    using (var cdb = CrmsDbContextFactory.CreateBranchForSync(Cs("NTA_T_L3_Cloud")))
        Check(cdb.Branches.Any(b => b.BranchId == b2Id), "...and backed it up in the same sync (Main is the single writer of the branch list)");

    Section("5. Branch 2: activation downloads the club's staff and catalogs");
    var b2Db = new CrmsDatabases(Cs("NTA_T_L3_B2"));
    b2Db.Migrate();
    var b2Lic = new LicenceService(b2Db, cloud, protector);
    var b2Act = await b2Lic.ActivateAsync(b2Key, Pw);
    Check(b2Act.Succeeded && b2Act.Value is { IsMainBranch: false } && b2Db.Identity is { IsMainBranch: false }, "Branch 2 activated " + b2Act.ErrorText);
    using (var db = b2Db.Branch())
    {
        Check(db.Users.Count() == 4 && db.MembershipPlans.Count() == 4 && db.MembershipPlans.All(p => p.Price == 1500) && db.Branches.Count() == 2 && db.BeltRanks.Any(),
              $"downloaded: {db.Users.Count()} staff, {db.MembershipPlans.Count()} plans (Main's prices), {db.Branches.Count()} branches, belts");
        Check(!db.Athletes.Any(), "no Main records at a branch");
        Check(db.SyncCursors.Count() >= 5, "download cursors kept per table");
    }
    var b2Auth = new AuthService(b2Db);
    // 9.37: a new branch is set up (its own Admin) before anyone signs in, even the club's Admin.
    var notYet = b2Auth.Login("admin@nta.local", Pw, b2Lic.LoadLocal()!);
    Check(!notYet.Succeeded && notYet.ErrorText.Contains("not set up yet") && BranchOnboardingService.IsRequired(b2Db, b2Lic.LoadLocal()),
          "a new branch: nobody signs in before its set-up: " + notYet.ErrorText);
    var b2Setup = await new BranchOnboardingService(b2Db, cloud, b2Lic).CreateAdminAsync(
        new BranchAdminModel { FullName = "Bea Admin", Email = "bea.admin@test.ph", Password = Pw, ConfirmPassword = Pw });
    Check(b2Setup.Succeeded && !BranchOnboardingService.IsRequired(b2Db, b2Lic.LoadLocal()), "Branch 2's set-up creates its own Admin " + b2Setup.ErrorText);
    var b2Admin = b2Auth.Login("admin@nta.local", Pw, b2Lic.LoadLocal()!);
    Check(b2Admin.Succeeded, "the club Admin (any branch) signs in at Branch 2");
    Check(!b2Auth.Login("desk@nta.local", Pw, b2Lic.LoadLocal()!).Succeeded, "Main's desk staff can't sign in at Branch 2 (their home branch)");
    var admin2 = b2Admin.Value!;
    Check(admin2.Access(Features.Catalog) == FeatureAccess.None && admin2.Access(Features.Configuration) == FeatureAccess.None
          && admin2.Access(Features.People) == FeatureAccess.None && admin2.Access(Features.Consolidation) == FeatureAccess.None
          && admin2.Access(Features.BranchManagement) == FeatureAccess.None,
          "Branch 2: no Catalog, Configuration, People, Branch Management or Consolidation (Main decides those)");
    Check(admin2.Access(Features.Registration) == FeatureAccess.Full && admin2.Access(Features.Reports) == FeatureAccess.Full
          && admin2.Access(Features.RetentionActions) == FeatureAccess.Full && admin2.Access(Features.Revenue) == FeatureAccess.Full,
          "Branch 2: the day-to-day modules and its own Reports and Revenue, as at Main");
    using (var db = b2Db.Branch())
    {
        db.MembershipPlans.First().Price = 1;
        try { db.SaveChanges(); Check(false, "a branch can't change club data"); }
        catch (SingleWriterViolationException) { Check(true, "a branch can't change club data"); }
    }

    Section("6. Branch 2 records its own day-to-day data and syncs");
    var b2Athlete = Register(b2Db, admin2, "Bea", "Branch");
    var b2Lead = new LeadService(b2Db, admin2);
    var lk2 = b2Lead.LoadLookups();
    var leadSaved = b2Lead.Save(new LeadFormModel
    {
        FirstName = "Lito", LastName = "Lead", ContactNumber = "09170000000", Source = LeadSources.WalkIn,
        InquiryReasonId = (Guid)lk2.InquiryReasonOptions()[0].Value!, AssignedTo = admin2.UserId, Status = LeadStatuses.New
    });
    Check(leadSaved.Succeeded, "Branch 2 lead saved " + leadSaved.ErrorText);
    using (var db = b2Db.Branch())
        Check(db.Athletes.Single().BranchId == b2Id && db.Payments.All(p => p.BranchId == b2Id), "stamped with Branch 2's id");
    var b2Sync = new CloudSyncService(b2Db, cloud, b2Lic);
    var b2Run = await b2Sync.SyncAsync();
    Check(b2Run.State == SyncState.Synced && b2Run.Pushed > 0 && b2Run.Pending == 0, $"Branch 2 synced: {b2Run.Pushed} pushed, {b2Run.Downloaded} downloaded ({b2Run.Message})");
    try
    {
        await cloud.PullAsync(b2Key, "Athlete", DateTime.MinValue, 0);
        Check(false, "a branch can't download day-to-day rows");
    }
    catch (CloudApiException ex) { Check(ex.Message.Contains("never another branch"), "a branch can't download day-to-day rows: " + ex.Message); }

    Section("7. Main receives Branch 2's records as read-only copies");
    run = await mainSync.SyncAsync();
    Check(run.State == SyncState.Synced && run.Downloaded > 0 && run.Pending == 0, $"Main downloaded {run.Downloaded} rows; nothing to push back (pending {run.Pending})");
    using (var db = mainDb.BranchForSync())
        Check(db.Athletes.Count() == 2 && db.Athletes.Any(a => a.AthleteId == b2Athlete && a.BranchId == b2Id), "Main's database holds both branches' athletes");
    var mainRecords = new AthleteRecordService(mainDb, mainAdmin).List(new AthleteRecordFilter());
    Check(mainRecords.Count == 1 && mainRecords[0].AthleteId == mainAthlete, "Main's own screens show only Main's athletes (branch scope, D9)");
    Check(new LeadService(mainDb, mainAdmin).List(new LeadFilter()).Count == 0, "...and only Main's leads");
    using (var db = mainDb.Branch([mainId, b2Id]))
        Check(db.Athletes.Count() == 2 && db.Leads.Count() == 1, "a consolidated context (Main + Branch 2) sees both");
    using (var db = mainDb.Branch())
    {
        var copy = db.Athletes.IgnoreQueryFilters().Single(a => a.AthleteId == b2Athlete);
        copy.FirstName = "Changed";
        try { db.SaveChanges(); Check(false, "Main can't edit a branch's copy"); }
        catch (SingleWriterViolationException) { Check(true, "Main can't edit a branch's copy"); }
    }
    var again = await mainSync.SyncAsync();
    using (var db = mainDb.BranchForSync())
        Check(again.State == SyncState.Synced && db.Athletes.Count() == 2 && again.Pending == 0, $"syncing again is harmless ({again.Downloaded} re-received within the overlap)");

    Section("8. Changes and deletions travel both ways");
    using (var db = b2Db.Branch())
    {
        db.Remove(db.Leads.Single());
        db.SaveChanges();
    }
    await b2Sync.SyncAsync();
    await mainSync.SyncAsync();
    using (var db = mainDb.BranchForSync())
        Check(db.Leads.IgnoreQueryFilters().Single().IsDeleted, "Branch 2's deletion reached Main's copy");
    var planRow = catalog.List(CatalogKinds.Plans)[0];
    var planItem = catalog.Get(CatalogKinds.Plans, planRow.Id).Value!;
    planItem.Amount = 1750;
    Check(catalog.Save(planItem).Succeeded, "Main changes a plan price");
    await mainSync.SyncAsync();
    var b2Again = await b2Sync.SyncAsync();
    using (var db = b2Db.Branch())
        Check(db.MembershipPlans.Any(p => p.PlanId == planRow.Id && p.Price == 1750), $"Branch 2 receives Main's new price on its next sync ({b2Again.Downloaded} rows)");

    Section("9. No consolidation without the plan");
    Check(tenants.SetBranchActive(b2Id, false).Succeeded && tenants.ChangeSubscription(companyId, "Standard", Clock.Today, Clock.Today.AddMonths(1)).Succeeded, "club moved to Standard (Branch 2 switched off)");
    masterSync.PushToCloud();
    try
    {
        await cloud.PullAsync(mainKey, "Athlete", DateTime.MinValue, 0);
        Check(false, "Standard: Main can't download branch records");
    }
    catch (CloudApiException ex) { Check(ex.Message.Contains("consolidation"), "Standard: Main can't download branch records: " + ex.Message); }
    var standardRun = await mainSync.SyncAsync();
    Check(standardRun.State == SyncState.Synced && standardRun.Downloaded == 0, "Main's sync on Standard just backs up (downloads nothing)");
    using (var db = mainDb.Branch())
        Check(db.Branches.Single(b => b.BranchId == b2Id).IsActive == false, "the switched-off branch is marked inactive at Main");
    Check(tenants.ChangeSubscription(companyId, "Premium", Clock.Today, Clock.Today.AddMonths(2)).Succeeded && tenants.SetBranchActive(b2Id, true).Succeeded, "back to Premium, Branch 2 on again");
    masterSync.PushToCloud();
    await mainSync.SyncAsync();

    // ------------------------------------------------------------------ Phase 2
    Section("10. Branch requests: the club asks, the provider decides");
    var branchesSvc = new BranchManagementService(mainDb, mainAdmin, cloud, mainLic);
    var view = await branchesSvc.LoadAsync();
    Check(view.Online && view.Branches.Count == 2 && view.Branches.Single(b => b.BranchId == b2Id).LastSync != "Not yet" && view.CannotRequest is null,
          $"Main's Admin sees both branches live, with Branch 2's last backup ({view.Branches.Single(b => b.BranchId == b2Id).LastSync}); requests allowed");
    Check(!(await new BranchManagementService(mainDb, mainDesk, cloud, mainLic).RequestAsync(new BranchRequestModel { BranchName = "X", Reason = "x" })).Succeeded,
          "Desk Staff can't request a branch");
    Check(!(await branchesSvc.RequestAsync(new BranchRequestModel { BranchName = "Branch 3", Reason = " " })).Succeeded, "a request needs a reason");
    var asked = await branchesSvc.RequestAsync(new BranchRequestModel { BranchName = "Branch 3", Address = "Calinan", ContactNumber = "0917 111 2222", Reason = "Many members travel from Calinan." });
    Check(asked.Succeeded, "Main's Admin requests Branch 3 " + asked.ErrorText);
    Check(!(await branchesSvc.RequestAsync(new BranchRequestModel { BranchName = "branch 3", Reason = "again" })).Succeeded, "the same branch can't be asked for twice while waiting");
    Check(!(await branchesSvc.RequestAsync(new BranchRequestModel { BranchName = "Branch 2", Reason = "exists" })).Succeeded, "nor a branch the club already has");
    try
    {
        await cloud.RequestBranchAsync(b2Key, new BranchRequestCreate { BranchName = "Rogue", Reason = "x", RequestedBy = "x" });
        Check(false, "only Main can request");
    }
    catch (CloudApiException ex) { Check(ex.Message.Contains("Main branch"), "only Main can request: " + ex.Message); }
    using (var db = mainDb.Branch())
        Check(db.TenantAuditLogs.Any(a => a.ActionType == AuditActions.BranchRequest && a.Details!.StartsWith("Branch 3")), "the request is in the club's audit log");

    var inbox = new BranchRequestService(master, provider);
    var pendingList = inbox.List(pendingOnly: true);
    Check(pendingList.Succeeded && pendingList.Value!.Count == 1 && pendingList.Value[0].BranchName == "Branch 3" && pendingList.Value[0].Details.Contains("Calinan"),
          "the provider's inbox shows the request with its reason " + pendingList.ErrorText);
    var approved = inbox.Approve(pendingList.Value![0].RequestId, "Welcome, Calinan!");
    Check(approved.Succeeded && approved.Value!.BranchName == "Branch 3" && approved.Value.Key.StartsWith("nta_"), "approving creates the branch and returns its key once " + approved.ErrorText);
    Check(!inbox.Approve(pendingList.Value[0].RequestId, null).Succeeded, "a decided request can't be approved again");
    view = await branchesSvc.LoadAsync();
    var b3Row = view.Branches.SingleOrDefault(b => b.Branch == "Branch 3");
    Check(b3Row is not null && view.Requests.Single(r => r.Branch == "Branch 3").Status == BranchRequestStatuses.Approved
          && view.Requests.Single(r => r.Branch == "Branch 3").Answer == "Welcome, Calinan!", "the club sees Branch 3 and the approval at once (no Sync needed)");
    await mainSync.SyncAsync();
    using (var db = mainDb.Branch())
        Check(db.Branches.Any(b => b.BranchName == "Branch 3" && b.IsActive), "Main's next sync adds Branch 3 to its branch list (People can assign staff to it)");

    var b3Db = new CrmsDatabases(Cs("NTA_T_L3_B3"));
    b3Db.Migrate();
    var b3Act = await new LicenceService(b3Db, cloud, protector).ActivateAsync(approved.Value!.Key, Pw);
    Check(b3Act.Succeeded && b3Act.Value!.BranchName == "Branch 3", "the key from the approval activates Branch 3's PC " + b3Act.ErrorText);
    using (var db = b3Db.Branch())
        Check(db.Users.Any() && db.MembershipPlans.Any() && db.Branches.Count() == 3, "...which downloads the club's staff, catalogs and the 3 branches");

    Check((await branchesSvc.RequestAsync(new BranchRequestModel { BranchName = "Branch 4", Reason = "Second gym in Tagum" })).Succeeded, "another request");
    var b4 = inbox.List(pendingOnly: true).Value!.Single();
    Check(!inbox.Decline(b4.RequestId, " ").Succeeded && inbox.Decline(b4.RequestId, "Tagum is outside our service area this year.").Succeeded, "declining needs a reason");
    view = await branchesSvc.LoadAsync();
    Check(view.Requests.Single(r => r.Branch == "Branch 4") is { Status: "Declined" } declined && declined.Answer.Contains("outside our service area")
          && view.Branches.All(b => b.Branch != "Branch 4"), "the club sees the decline and its reason; no branch was created");

    Check((await branchesSvc.RequestAsync(new BranchRequestModel { BranchName = "Branch 5", Reason = "Maybe later" })).Succeeded, "a request the club then withdraws");
    var b5 = (await branchesSvc.LoadAsync()).Requests.Single(r => r.Branch == "Branch 5");
    Check((await branchesSvc.CancelAsync(b5.RequestId, b5.Branch)).Succeeded && (await branchesSvc.LoadAsync()).Requests.Single(r => r.Branch == "Branch 5").Status == "Cancelled"
          && inbox.List(pendingOnly: true).Value!.Count == 0, "withdrawn: it leaves the provider's inbox");
    var masterPending = new MasterSyncService(master).CountPending();
    Check(new MasterSyncService(master).PushToCloud().Succeeded, $"Sync Master to cloud never overwrites the requests (cloud-only); {masterPending} local change(s) published");
    Check(inbox.List(pendingOnly: false).Value!.Count == 3, "...all 3 decided requests are still there");

    // ------------------------------------------------------------------ Phase 3
    Section("11. Consolidated reports and revenue at Main");
    await b2Sync.SyncAsync();
    await mainSync.SyncAsync();
    var reports = new ReportService(mainDb, mainAdmin);
    var options = reports.ConsolidationOptions();
    Check(options.Select(o => o.Label).SequenceEqual(["This branch", "All branches", "Branch 2", "Branch 3"]), "Main's branch selector: " + string.Join(" / ", options.Select(o => o.Label)));
    var period = new ReportFilter { From = AppClock.Today.AddMonths(-1), To = AppClock.Today };
    decimal Active(ReportFilter f) => reports.Get(f).Value!.Kpis.Single(k => k.Name == "Active members today").Number;
    ReportFilter With(List<Guid>? branches) => new() { From = period.From, To = period.To, Branches = branches };
    var allIds = reports.ConsolidationBranches(ServiceBase.AllBranches)!;
    Check(Active(With(null)) == 1 && Active(With([b2Id])) == 1 && Active(With(allIds)) == 2, "active members: Main 1, Branch 2 1, all branches 2");
    var allReport = reports.Get(With(allIds)).Value!;
    Check(allReport.Branch.Contains("Main Branch") && allReport.Branch.Contains("Branch 2") && allReport.Scope.Contains("last sync"), "a consolidated report names its branches and when their data arrived: " + allReport.Scope);
    var revenue = new RevenueService(mainDb, mainAdmin);
    decimal Collected(List<Guid>? b) => revenue.Get(new RevenueFilter { From = period.From, To = period.To, Branches = b }).Collected;
    Check(Collected(allIds) == Collected(null) + Collected([b2Id]) && Collected([b2Id]) > 0, $"revenue: all branches {Collected(allIds):#,##0} = Main {Collected(null):#,##0} + Branch 2 {Collected([b2Id]):#,##0}");
    var reportCollected = allReport.Kpis.Single(k => k.Name == "Collected").Number;
    Check(reportCollected == Collected(allIds), "Reports and Revenue agree on the consolidated money");
    var breakdown = reports.Breakdown("Active members today", With(allIds));
    Check(breakdown.Succeeded && breakdown.Value!.Sections.First().Rows.Sum(r => decimal.Parse(new string(r.Value.Split(' ')[0].Where(char.IsDigit).ToArray()))) == 2, "a figure's breakdown follows the branch choice");
    var compare = reports.Compare(period);
    var activeRow = compare.Value?.Rows.Single(r => r.Figure == "Active members today");
    Check(compare.Succeeded && compare.Value!.Columns.SequenceEqual(["Main Branch", "Branch 2", "Branch 3", "All branches"]) && activeRow!.Values.SequenceEqual(["1", "1", "0", "2"]),
          "Branch Consolidation: side by side " + string.Join(", ", compare.Value?.Columns.Zip(activeRow?.Values ?? []).Select(x => $"{x.First} {x.Second}") ?? []));
    var b2Reports = new ReportService(b2Db, admin2);
    Check(b2Reports.ConsolidationOptions().Count == 0 && !b2Reports.Compare(period).Succeeded, "Branch 2: no branch selector, no consolidation");
    Check(b2Reports.Get(new ReportFilter { From = period.From, To = period.To, Branches = [mainId, b2Id] }).Value!.Kpis.Single(k => k.Name == "Active members today").Number == 1,
          "Branch 2 asking for Main's figures still gets only its own");

    // ------------------------------------------------------------------ Phase 4 (9.37)
    Section("12. A new branch's workstation is named after Main's");
    Check(BranchWorkstations.ProfileName("Tenant C - Main", "Toril") == "Tenant C - Toril" && BranchWorkstations.ProfileName("Club Main Branch", "Toril") == "Club - Toril",
          "workstation names: Tenant C - Main → Tenant C - Toril");
    var someId = Guid.NewGuid();
    Check(BranchWorkstations.DatabaseName("NTA_TenantC_Main", "San Pedro St.", someId, new HashSet<string>()) == "NTA_TenantC_SanPedroSt"
          && BranchWorkstations.DatabaseName("NTA_TenantC_Main", "Toril", someId, new HashSet<string>(["NTA_TenantC_Toril"])) == "NTA_TenantC_Toril_" + someId.ToString("N")[..7],
          "database names: NTA_TenantC_Main → NTA_TenantC_Toril (a taken name gets the branch id added)");
    List<ConfiguredWorkstation> configured =
    [
        new("Club - Main", Cs("NTA_T_L3_Main")), new("Club - Branch 2", Cs("NTA_T_L3_B2")), new("Club - Branch 3", Cs("NTA_T_L3_B3"))
    ];
    var finder = new BranchWorkstations(listFile, cloud, protector);
    var firstLook = await finder.FindAsync(configured);
    Check(firstLook.All.Count == 0 && firstLook.Added.Count == 0 && firstLook.Problems.Count == 0,
          "branches that already have a configured workstation are never added twice " + string.Join("; ", firstLook.Problems));

    var mainPeople = new PeopleService(mainDb, mainAdmin);
    async Task<(Guid BranchId, string Email)> AddBranch(string name, int round, bool deep)
    {
        Section($"13.{round} {name}: request, approval, the workstation appears, key, set-up");
        var asked = await branchesSvc.RequestAsync(new BranchRequestModel { BranchName = name, Address = name + " area", Reason = "Members travel from " + name + "." });
        Check(asked.Succeeded, $"Main's Admin requests {name} " + asked.ErrorText);
        var request = inbox.List(pendingOnly: true).Value!.Single(r => r.BranchName == name);
        var issued = inbox.Approve(request.RequestId, null);
        Check(issued.Succeeded, "the provider approves it and the key is shown once " + issued.ErrorText);

        var look = await finder.FindAsync(configured);
        var ws = look.All.SingleOrDefault(w => w.BranchName == name);
        Check(look.Added.SequenceEqual([$"Club - {name}"]) && ws is not null && new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(ws.ConnectionString).InitialCatalog == $"NTA_T_L3_{name}",
              $"the sign-in list now offers \"Club - {name}\" (database NTA_T_L3_{name}); nothing else changed");
        var dbs = new CrmsDatabases(ws!.ConnectionString);
        Check(!dbs.Exists(), "...and its database doesn't exist yet");
        var lic = new LicenceService(dbs, cloud, protector);
        var steps = new List<string>();
        var options = new ActivationOptions
        {
            ExpectedBranchId = ws.BranchId, ExpectedBranchName = name, CreateDatabase = true, Progress = new SyncProgress(steps)
        };
        var wrong = await lic.ActivateAsync(b2Key, Pw, options);
        Check(!wrong.Succeeded && wrong.ErrorText.Contains("not " + name) && !dbs.Exists(), "another branch's key is refused before anything is created: " + wrong.ErrorText);
        var act = await lic.ActivateAsync(issued.Value!.Key, Pw, options);
        Check(act.Succeeded && act.Value!.BranchId == ws.BranchId && !act.Value.IsMainBranch && dbs.Exists(), $"{name}'s key creates its database and activates it " + act.ErrorText);
        Check(steps.Any(x => x.StartsWith("Creating the branch database")) && steps.Any(x => x.StartsWith("Downloading the club's set-up")),
              "the window shows each step: " + string.Join(" → ", steps.Distinct()));
        using (var db = dbs.BranchForSync())
            Check(db.MembershipPlans.Count() == 4 && db.BeltRanks.Any() && db.AgeCategories.Any() && db.WeightCategories.Any() && db.EmailTemplateConfigs.Any()
                  && !db.Athletes.Any() && !db.Leads.Any() && !db.Payments.Any() && !db.AttendanceRecords.Any(),
                  "it received the club's catalogs and settings, and has no records at all");
        var onboarding = new BranchOnboardingService(dbs, cloud, lic);
        var summary = onboarding.Summary();
        Check(BranchOnboardingService.IsRequired(dbs, lic.LoadLocal()) && summary.Records == 0 && summary.Received.Single(r => r.What == "Membership plans").Count == 4,
              "set-up required; its first page lists what came from Main: " + string.Join(", ", summary.Received.Select(r => $"{r.What} {r.Count}")));
        var auth = new AuthService(dbs);
        Check(!auth.Login("admin@nta.local", Pw, lic.LoadLocal()!).Succeeded, "not even the club's Admin signs in before the set-up");

        var email = $"admin.{name.ToLowerInvariant()}@test.ph";
        var model = new BranchAdminModel { FullName = name + " Admin", Email = email, Password = Pw, ConfirmPassword = Pw };
        if (deep)
        {
            Check(!(await onboarding.CreateAdminAsync(new BranchAdminModel { FullName = "X", Email = email, Password = "short", ConfirmPassword = "short" })).Succeeded
                  && !(await onboarding.CreateAdminAsync(new BranchAdminModel { FullName = "X", Email = email, Password = Pw, ConfirmPassword = Pw + "x" })).Succeeded,
                  "the password needs 8 characters and must be typed the same twice");
            var taken = await onboarding.CreateAdminAsync(new BranchAdminModel { FullName = "Branch Admin", Email = "desk@nta.local", Password = Pw, ConfirmPassword = Pw });
            Check(!taken.Succeeded && taken.ErrorText.Contains("already uses"), "an email another club account uses is refused: " + taken.ErrorText);
        }
        var created = await onboarding.CreateAdminAsync(model);
        Check(created.Succeeded && created.Value == email && !BranchOnboardingService.IsRequired(dbs, lic.LoadLocal()), $"the set-up creates {email} " + created.ErrorText);
        if (deep)
        {
            Check((await onboarding.CreateAdminAsync(model)).Succeeded, "pressing Create again (lost answer) is harmless: same account");
            var second = await onboarding.CreateAdminAsync(new BranchAdminModel { FullName = "Second", Email = "second." + email, Password = Pw, ConfirmPassword = Pw });
            Check(!second.Succeeded && second.ErrorText.Contains("set up before"), "a second set-up admin is refused by the cloud: " + second.ErrorText);
            try
            {
                await cloud.CreateBranchAdminAsync(mainKey, new BranchAdminCreate { UserId = Guid.NewGuid(), FullName = "x", Email = "x@test.ph", PasswordHash = new string('x', 40) });
                Check(false, "Main can't use the set-up door");
            }
            catch (CloudApiException ex) { Check(ex.Message.Contains("Main branch"), "Main can't use the set-up door: " + ex.Message); }
        }
        var session = auth.Login(email, Pw, lic.LoadLocal()!);
        Check(session.Succeeded && session.Value!.Role == UserRoles.Admin && !session.Value.IsMainBranch && session.Value.Access(Features.People) == FeatureAccess.None,
              $"{name}'s Admin signs in there (Admin of the branch; staff stay Main's to manage) " + session.ErrorText);
        using (var db = dbs.Branch())
            Check(db.AuditLogs.Any(a => a.ActionType == AuditActions.Create && a.Details!.Contains(email)), "the set-up is in the branch's audit log");

        var mainRun = await mainSync.SyncAsync();
        var row = mainPeople.List(new StaffFilter()).SingleOrDefault(p => p.Email == email);
        Check(mainRun.State == SyncState.Synced && mainRun.Message.Contains("added to People") && row is not null && row.HomeBranch == name,
              $"Main's next Sync takes the account into People (\"Signs in at {row?.HomeBranch}\"): {mainRun.Message}");
        var atMain = mainAuth.Login(email, Pw, mainLic.LoadLocal()!);
        Check(!atMain.Succeeded && atMain.ErrorText.Contains("belongs to the " + name), "...and it can't sign in at Main: " + atMain.ErrorText);
        if (deep)
        {
            var lsync = new CloudSyncService(dbs, cloud, lic);
            Check(mainPeople.ResetPassword(row!.UserId, "Changed#123").Succeeded, "Main's Admin resets its password (Main manages it from now on)");
            await mainSync.SyncAsync();
            var branchRun = await lsync.SyncAsync();
            Check(branchRun.State == SyncState.Synced && auth.Login(email, "Changed#123", lic.LoadLocal()!).Succeeded, "...and the new password works at the branch after its Sync");
            Register(dbs, session.Value!, "Nina", name);
            await lsync.SyncAsync();
            await mainSync.SyncAsync();
            using var db = mainDb.BranchForSync();
            Check(db.Athletes.Count(a => a.BranchId == ws.BranchId) == 1, $"{name}'s first athlete reaches Main's consolidated copy");
        }
        return (ws.BranchId, email);
    }

    var toril = await AddBranch("Toril", 1, deep: true);
    await AddBranch("Calinan", 2, deep: false);
    await AddBranch("Mintal", 3, deep: false);
    var lastLook = await finder.FindAsync(configured);
    Check(lastLook.Added.Count == 0 && lastLook.All.Select(w => w.Name).SequenceEqual(["Club - Toril", "Club - Calinan", "Club - Mintal"]),
          "three rounds, three workstations, in the order added: " + string.Join(", ", lastLook.All.Select(w => w.Name)));
    using (var db = mainDb.Branch())
        Check(db.Branches.Count() == 6 && db.Users.IgnoreQueryFilters().Count(u => u.BranchId != null && u.BranchId != mainId) >= 4,
              $"Main's lists: {db.Branches.Count()} branches, every new branch's Admin among the staff");
    Check(new BranchOnboardingService(b2Db, cloud, b2Lic) is not null && !BranchOnboardingService.IsRequired(b2Db, b2Lic.LoadLocal()),
          "a branch already in use is never asked to set up again");

    Section("14. Rehearsal reset: remove a branch completely, then add it again");
    var remover = new DemoBranchRemover(master, configured, finder);
    Check(remover.Plan("tenant-l3", "Main Branch").Refused?.Contains("Main branch") == true, "Main is never removed");
    Check(remover.Plan("tenant-l3", "Branch 2").Refused?.Contains("configured workstation") == true, "a branch with a configured workstation is never removed");
    var removal = remover.Plan("tenant-l3", "toril");
    await b2Sync.SyncAsync();   // Branch 2 holds a copy of Toril's Admin and branch row now
    using (var db = b2Db.BranchForSync())
        Check(db.Users.Any(u => u.BranchId == toril.BranchId), "Branch 2 downloaded Toril's Admin (club-wide staff list)");
    Check(removal.Refused is null && removal.BranchDatabase == "NTA_T_L3_Toril" && removal.Lines.Count == 5 && removal.OtherCopies.Count == 4, "the removal for Toril:\n      " + string.Join("\n      ", removal.Lines));
    foreach (var step in remover.Execute(removal)) Console.WriteLine("      done: " + step);
    using (var lm = master.Local())
    using (var cm = master.CloudForSync())
        Check(!lm.BranchDirectories.Any(b => b.BranchId == toril.BranchId) && !cm.BranchDirectories.Any(b => b.BranchId == toril.BranchId)
              && !cm.CompanySyncCredentials.Any(k => k.BranchId == toril.BranchId) && !cm.BranchRequests.Any(r => r.CreatedBranchId == toril.BranchId),
              "gone from both Masters: branch, keys, the request that made it");
    using (var cdb = CrmsDbContextFactory.CreateBranchForSync(Cs("NTA_T_L3_Cloud")))
    using (var mdb = mainDb.BranchForSync())
        Check(!cdb.Branches.Any(b => b.BranchId == toril.BranchId) && !cdb.Users.IgnoreQueryFilters().Any(u => u.BranchId == toril.BranchId) && !cdb.Athletes.IgnoreQueryFilters().Any(a => a.BranchId == toril.BranchId)
              && !mdb.Branches.Any(b => b.BranchId == toril.BranchId) && !mdb.Users.IgnoreQueryFilters().Any(u => u.BranchId == toril.BranchId) && !mdb.Athletes.IgnoreQueryFilters().Any(a => a.BranchId == toril.BranchId),
              "gone from the club's cloud database and Main's copy: records, its Admin, its branch row");
    Check(!new CrmsDatabases(Cs("NTA_T_L3_Toril")).Exists() && finder.Entries().All(e => e.BranchName != "Toril"), "its database is dropped and its workstation is off the list");
    var afterReset = await mainSync.SyncAsync();
    using (var db = mainDb.Branch())
        Check(afterReset.State == SyncState.Synced && !db.Branches.Any(b => b.BranchName == "Toril"), "Main's next Sync doesn't bring it back");
    using (var db = b2Db.BranchForSync())
        Check(!db.Users.IgnoreQueryFilters().Any(u => u.BranchId == toril.BranchId) && !db.Branches.Any(b => b.BranchId == toril.BranchId), "...and from Branch 2's copy");
    var torilAgain = await AddBranch("Toril", 4, deep: false);
    Check(torilAgain.Email == toril.Email && torilAgain.BranchId != toril.BranchId, "the same rehearsal runs again: Toril, same database name, same Admin email, a new branch id");
    var b2After = await b2Sync.SyncAsync();
    using (var db = b2Db.BranchForSync())
        Check(b2After.State == SyncState.Synced && db.Users.Count(u => u.Email == toril.Email) == 1, "Branch 2's next download takes the new Toril Admin without a clash " + b2After.Message);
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
    if (File.Exists(listFile)) File.Delete(listFile);
    Console.WriteLine($"\nRESULT: {pass} passed, {fail} failed (throwaway databases dropped)");
}

sealed class SyncProgress(List<string> steps) : IProgress<string>
{
    public void Report(string value) => steps.Add(value);
}

sealed class FakeProtector : ISecretProtector
{
    public string Protect(string secret) => "P:" + Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(secret));
    public string Unprotect(string p) => System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(p[2..]));
}
