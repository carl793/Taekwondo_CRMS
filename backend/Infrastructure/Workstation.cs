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
/// Lab 3, a workstation added for a newly approved branch (demo laptop): start-up only checks whether its database
/// exists. It is created at activation, once the provider has accepted the branch's key, and never gets demo data
/// (a new branch starts with no records). After activation the branch is set up (BranchOnboardingService) before
/// anyone can sign in.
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
        Onboarding = new BranchOnboardingService(Databases, cloud, Licences);
        Startup = Task.Run(Prepare);
    }

    public WorkstationProfile Profile { get; }
    public CloudApi Cloud { get; }
    public CrmsDatabases Databases { get; }
    public LicenceService Licences { get; }
    public AuthService Auth { get; }
    public CloudSyncService Sync { get; }
    public BranchOnboardingService Onboarding { get; }
    public Task Startup { get; }

    /// <summary>Lab 3: added for a new branch and its database isn't created yet (that happens at activation).</summary>
    public bool Pending { get; private set; }

    /// <summary>Lab 3: a new branch that must be set up (its Admin account) before anyone signs in.</summary>
    public bool NeedsOnboarding { get; private set; }

    /// <summary>Null until the workstation has been activated.</summary>
    public BranchLicense? Licence { get; private set; }

    private void Prepare()
    {
        if (Profile.IsAdded && !Databases.Exists())
        {
            Pending = true;   // created at activation, once the key is accepted
            return;
        }
        Databases.Migrate();
        using (var db = Databases.Branch()) DatabaseTuning.EnsureAlwaysOpen(db);
        Licence = Licences.LoadLocal();
        if (Profile.BranchId is { } expected && Licence is { } held && held.BranchId != expected)
            throw new InvalidOperationException(
                $"The database {new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(Profile.ConnectionString).InitialCatalog} belongs to " +
                $"{held.CompanyName} — {held.BranchName}, not {Profile.BranchName}. Remove the old branch with remove-demo-branch.cmd, then pick it again.");
        NeedsOnboarding = BranchOnboardingService.IsRequired(Databases, Licence);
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
        // A branch added after the provider approved it starts empty: its records are its own, from day one.
        if (!AppConfig.DemoData || Profile.IsAdded || Licence is not { } licence || !DemoDataSeeder.IsEmpty(Databases)) return;
        var result = DemoDataSeeder.Seed(Databases, licence);
        DemoNotice = result.Succeeded
            ? $"Demo data created: {result.Value!.Transactions} transactions ({result.Value.Summary})."
            : "Demo data not created: " + result.ErrorText;
    }

    public async Task<OperationResult<BranchLicense>> ActivateAsync(string key, IProgress<string>? progress = null)
    {
        await Startup;
        var options = new ActivationOptions
        {
            ExpectedBranchId = Profile.BranchId, ExpectedBranchName = Profile.BranchName, CreateDatabase = Pending, Progress = progress
        };
        var result = await Licences.ActivateAsync(key, AppConfig.DevUserPassword, options);
        if (result.Succeeded)
        {
            if (Pending)
            {
                Pending = false;
                await Task.Run(() => { using var db = Databases.Branch(); DatabaseTuning.EnsureAlwaysOpen(db); });
            }
            Licence = result.Value;
            await Task.Run(SeedDemoIfRequested);
            await RefreshOnboardingAsync();
            StartWarmup();
        }
        return result;
    }

    /// <summary>Reads again whether this branch still needs its set-up (after activation, or after the set-up ran).</summary>
    public async Task RefreshOnboardingAsync() =>
        NeedsOnboarding = await Task.Run(() => BranchOnboardingService.IsRequired(Databases, Licence));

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
