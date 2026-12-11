using NTA.APPLICATION.Cloud;
using NTA.APPLICATION.Common;
using NTA.APPLICATION.Licensing;
using NTA.APPLICATION.Seeding;
using NTA.APPLICATION.Services;
using NTA.APPLICATION.Sync;
using NTA.DOMAIN.Entities.Branch;
using NTA.INFRASTRUCTURE.data;
using NTA_CRMS.UI;

namespace NTA_CRMS.Infrastructure;

/// <summary>
/// One branch workstation: its local database plus the services bound to it. Start-up runs in
/// the background while the login screen is shown:
///   1. create / migrate the branch database (the app applies its own schema);
///   2. read this database's identity + cached licence (BranchLicense);
///   3. at the Main branch, seed the default catalogs (each list once; the club's edits are kept)
///      and, on the demo laptop only (Seed:DemoData), fill an empty database with demo transactions;
///   4. refresh the athletes' age categories (birthdays), give a check-in QR code to this branch's athletes
///      registered before codes existed, then warm up the screens' queries.
/// </summary>
internal sealed class Workstation
{
    public Workstation(WorkstationProfile profile, CloudApi cloud, ISecretProtector protector)
    {
        Profile = profile;
        Cloud = cloud;
        Databases = new CrmsDatabases(profile.ConnectionString);
        Licences = new LicenceService(Databases, cloud, protector);
        Auth = new AuthService(Databases);
        Sync = new CloudSyncService(Databases, cloud, Licences);
        Startup = Task.Run(Prepare);
    }

    public WorkstationProfile Profile { get; }
    public CloudApi Cloud { get; }
    public CrmsDatabases Databases { get; }
    public LicenceService Licences { get; }
    public AuthService Auth { get; }
    public CloudSyncService Sync { get; }
    public Task Startup { get; }

    /// <summary>Null until the workstation has been activated.</summary>
    public BranchLicense? Licence { get; private set; }

    private void Prepare()
    {
        Databases.Migrate();
        using (var db = Databases.Branch()) DatabaseTuning.EnsureAlwaysOpen(db);
        Licence = Licences.LoadLocal();
        if (Licence is { IsMainBranch: true })
            ClubCatalogSeeder.Seed(Databases, Licence.BranchName, AppConfig.DevUserPassword);
        SeedDemoIfRequested();
        if (Licence is null) return;
        // Best effort: neither may stop the workstation from opening, but a failure is written to errors.log.
        try { AthleteService.RefreshCategories(Databases); }   // birthdays move athletes between age categories
        catch (Exception ex) { ErrorLog.Write(ex); }
        try { AthleteQr.IssueMissing(Databases); }   // athletes from before the QR update (they sync with the next backup); the profile and the welcome email issue a missing code too
        catch (Exception ex) { ErrorLog.Write(ex); }
        try { AthleteQr.ReplaceUnreadable(Databases); }   // once per branch: codes from before 2026-12-07 the scanner can't read (audited)
        catch (Exception ex) { ErrorLog.Write(ex); }
        StartWarmup();
    }

    /// <summary>Result of the demo-data run on this start-up, if one ran (shown on the sign-in screen).</summary>
    public string? DemoNotice { get; private set; }

    private void SeedDemoIfRequested()
    {
        if (!AppConfig.DemoData || Licence is not { } licence || !DemoDataSeeder.IsEmpty(Databases)) return;
        var result = DemoDataSeeder.Seed(Databases, licence);
        DemoNotice = result.Succeeded
            ? $"Demo data created: {result.Value!.Transactions} transactions ({result.Value.Summary})."
            : "Demo data not created: " + result.ErrorText;
    }

    public async Task<OperationResult<BranchLicense>> ActivateAsync(string key)
    {
        await Startup;
        var result = await Licences.ActivateAsync(key, AppConfig.DevUserPassword);
        if (result.Succeeded)
        {
            Licence = result.Value;
            await Task.Run(SeedDemoIfRequested);
            StartWarmup();
        }
        return result;
    }

    /// <summary>LOGIN → MASTER: confirm the licence online (bounded wait); offline keeps the cached one.</summary>
    public async Task<LicenceRefresh> RefreshLicenceAsync()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(8));
        var refresh = await Licences.RefreshAsync(timeout.Token);
        Licence = Licences.LoadLocal();
        return refresh;
    }

    private void StartWarmup()
    {
        var licence = Licence!;
        _ = Task.Run(() => Warmup.Run(Databases, licence));
    }
}
