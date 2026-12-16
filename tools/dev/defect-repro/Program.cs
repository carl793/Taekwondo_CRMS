// Reproduces handover claims on a THROWAWAY LocalDB database (dropped at the end). Nothing else is touched.
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA.APPLICATION.Seeding;
using NTA.APPLICATION.Services;
using NTA.DOMAIN.Common;
using NTA.DOMAIN.Entities.Branch;
using NTA.DOMAIN.Licensing;
using NTA.INFRASTRUCTURE.data;

const string Server = @"(localdb)\MSSQLLocalDB";
const string Name = "NTA_T_Repro";
string Cs(string d) => $"Server={Server};Database={d};Integrated Security=true;TrustServerCertificate=true;Connect Timeout=120;Command Timeout=120";
void Drop() { using var c = new SqlConnection(Cs("master")); c.Open(); new SqlCommand($"IF DB_ID('{Name}') IS NOT NULL BEGIN ALTER DATABASE [{Name}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{Name}]; END", c).ExecuteNonQuery(); }
Drop();
try
{
    var dbs = new CrmsDatabases(Cs(Name));
    dbs.Migrate();
    var branch = Guid.NewGuid();
    dbs.UseIdentity(new BranchIdentity(branch, true));
    Console.WriteLine("seed #1: " + ClubCatalogSeeder.Seed(dbs, "Main Branch", "Probe#1234").Summary.Split(',')[0] + ", ...");
    Guid adminId; using (var db = dbs.Branch()) adminId = db.Users.First(u => u.Role == UserRoles.Admin).UserId;
    LicenceSnapshot Snap(string t) => new(t, null, false, Features.DefaultCodesFor(t).ToHashSet(), Features.DefaultCodesFor("Basic").ToHashSet());
    var admin = new UserSession(adminId, "Admin", UserRoles.Admin, branch, "Main Branch", true, "Probe Club", Snap("Standard"));
    var manager = new UserSession(adminId, "Manager", UserRoles.Manager, branch, "Main Branch", true, "Probe Club", Snap("Standard"));

    // an athlete, registered through the real service
    var svc = new AthleteService(dbs, admin);
    var m = svc.NewAthlete(svc.LoadLookups());
    m.FirstName = "Sample"; m.LastName = "Athlete"; m.Birthdate = new DateOnly(2000, 1, 1); m.Gender = Genders.Female; m.WeightKg = 50; m.Specialization = Specializations.All[0];
    m.EmergencyContact = "Mom 0917 123 4567"; m.Email = "sample@example.com"; m.EmailOptIn = true;
    m.MembershipPlanId = (Guid)svc.LoadLookups().MembershipPlanOptions()[0].Value!; m.PaymentMethod = PaymentMethods.Cash; m.PaymentDate = AppClock.Today;
    m.AmountTendered = AthleteService.Derive(m, svc.LoadLookups()).AmountDue;
    var id = svc.Register(m).Value;

    // D7: a Manager changes the belt in the normal edit form
    var edit = svc.Get(id).Value!;
    using (var db = dbs.Branch()) edit.BeltRankId = db.BeltRanks.Single(b => b.Name == "Black").BeltRankId;
    var d7 = new AthleteService(dbs, manager).Update(edit);
    using (var db = dbs.Branch())
        Console.WriteLine($"D7  Manager set belt White -> Black in the edit form: saved={d7.Succeeded}, belt now {db.BeltRanks.Single(b => b.BeltRankId == db.Athletes.Where(a => a.AthleteId == id).Select(a => a.BeltRankId).Single()).Name} (should be White), promotion records={db.BeltPromotionRecords.Count()}, audit details='{db.AuditLogs.Where(a => a.ActionType == AuditActions.Update).Select(a => a.Details).FirstOrDefault()}'");

    // D3: an overdue tournament fee on an active member
    var att = new AttendanceService(dbs, admin);
    var beforeFee = att.Preview(id).Value!.WillBeAllowed;
    using (var db = dbs.Branch()) { db.Charges.Add(new Charge { AthleteId = id, ChargeType = ChargeTypes.Tournament, Amount = 1500, Status = ChargeStatuses.Unpaid, DueDate = AppClock.Today.AddDays(-1) }); db.SaveChanges(); }
    var afterFee = att.Preview(id).Value!;
    Console.WriteLine($"D3  active member, check-in allowed before: {beforeFee}; after an overdue tournament fee: {afterFee.WillBeAllowed} ({afterFee.DenialReason})");

    // D4: renewed ahead (period starts in the future) with a 60-day expiry reminder
    using (var db = dbs.Branch())
    {
        var a = db.Athletes.Single(x => x.AthleteId == id);
        a.MembershipStartDate = AppClock.Today.AddDays(10); a.MembershipExpiryDate = AppClock.Today.AddDays(40);
        foreach (var r in db.RiskRuleConfigs.Where(r => r.RuleType == RiskRuleTypes.MembershipExpiringDays)) r.ThresholdValue = 60;
        db.SaveChanges();
    }
    var eng = new EmailAutomationService(dbs, admin);
    int Drafts() { using var db = dbs.Branch(); return db.EmailLogs.Count(e => e.TemplateType == EmailTemplateTypes.MembershipRenewal); }
    for (var i = 0; i < 3; i++) eng.GenerateDue();
    Console.WriteLine($"D4  expiry reminder for one renewed-ahead athlete after 3 sign-ins: {Drafts()} drafts (should be 1)");

    // D5: normal membership, two PCs signing in at the same moment
    using (var db = dbs.Branch())
    {
        var a = db.Athletes.Single(x => x.AthleteId == id);
        a.MembershipStartDate = AppClock.Today.AddDays(-20); a.MembershipExpiryDate = AppClock.Today.AddDays(10);
        db.SaveChanges();
        db.Database.ExecuteSqlRaw("DELETE FROM EmailLogs");
    }
    var gate = new ManualResetEventSlim();
    var pcs = Enumerable.Range(0, 6).Select(_ => Task.Run(() => { gate.Wait(); new EmailAutomationService(dbs, admin).GenerateDue(); })).ToArray();
    gate.Set(); Task.WaitAll(pcs);
    Console.WriteLine($"D5  same reminder, 6 PCs signing in together: {Drafts()} drafts (should be 1)");

    // D1: rename a default through the real Catalog service, then open Main again
    const string Nothing = "Catalogs already up to date.";
    string StartUp()
    {
        try { return ClubCatalogSeeder.Seed(dbs, "Main Branch", null).Summary; }
        catch (Exception ex) { return "FAILS: " + ex.GetBaseException().Message.Split('\n')[0].Trim(); }
    }
    void D1(string what, string expected) { var got = StartUp(); Console.WriteLine($"    {(got == expected ? "ok   " : "WRONG")} {what}: next start-up says '{got}' (should be '{expected}')"); }
    Console.WriteLine("D1  start-up after catalog changes");
    D1("nothing changed", Nothing);
    var cat = new CatalogService(dbs, admin);
    foreach (var kind in new[] { CatalogKinds.BeltRanks, CatalogKinds.AgeCategories, CatalogKinds.WeightCategories, CatalogKinds.InquiryReasons, CatalogKinds.Plans, CatalogKinds.Promos })
    {
        var before = cat.List(kind).Count;
        var entry = cat.Get(kind, cat.List(kind).First().Id).Value!;
        var oldName = entry.Name;
        entry.Name = oldName + " (renamed)";
        var saved = cat.Save(entry);
        D1($"{kind}: '{oldName}' renamed (saved={saved.Succeeded})", Nothing);
        Console.WriteLine($"          {kind}: {before} entries before, {cat.List(kind).Count} now (should be equal)");
    }
    void Sql(string sql) { using var db = dbs.Branch(); db.Database.ExecuteSqlRaw(sql); }
    Sql("UPDATE BeltRanks SET IsDeleted = 1 WHERE SortOrder = 8");
    D1("one belt soft-deleted", Nothing);
    Sql("UPDATE Promos SET IsDeleted = 1");
    D1("every promo soft-deleted", Nothing);
    Sql("UPDATE ChargeFees SET IsDeleted = 1 WHERE ChargeType = 'WalkIn'");
    D1("a fee soft-deleted", Nothing);
    Sql("UPDATE EmailTemplateConfigs SET IsDeleted = 1 WHERE TemplateType = 'LeadFollowUp'");
    D1("an email template soft-deleted", Nothing);
    Sql("DELETE FROM ChargeFees WHERE ChargeType = 'Tournament'; DELETE FROM EmailTemplateConfigs WHERE TemplateType = 'AbsenceFollowUp'; DELETE FROM RiskRuleConfigs WHERE RuleType = 'NoAttendanceDays'");
    D1("club set up by an older release (fee, trigger and email missing)", "ChargeFee: +1, RiskRuleConfig: +1, EmailTemplateConfig: +1");
    using (var db = dbs.Branch())
    {
        var t = db.EmailTemplateConfigs.Include(x => x.TriggerRule).Single(x => x.TemplateType == EmailTemplateTypes.AbsenceFollowUp);
        Console.WriteLine($"          the added email's trigger: {t.TriggerRule?.RuleType ?? "none"} (should be {RiskRuleTypes.NoAttendanceDays})");
    }
    D1("opened once more", Nothing);
}
catch (Exception ex) { Console.WriteLine("PROBE ERROR: " + ex.GetBaseException().Message); }
finally { SqlConnection.ClearAllPools(); Drop(); Console.WriteLine("throwaway database dropped"); }
