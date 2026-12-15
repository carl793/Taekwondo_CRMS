// Development only (HANDOVER 9.37): removes a branch created while rehearsing "add a branch", so the rehearsal can be
// run again with the same name. Shows what would be removed; changes nothing without --yes.
//   remove-demo-branch --club TENANT-C --branch Toril          what would be removed
//   remove-demo-branch --club TENANT-C --branch Toril --yes    remove it
//   remove-demo-branch --list                                  the branch workstations added on this PC
// Reads the same configuration as the apps (User Secrets id nta-crms-dev): MasterLocal, MasterCloud, the clubs'
// cloud connection strings and the Workstations list. Never prints a connection string or key.
using System.Diagnostics;
using Microsoft.Extensions.Configuration;
using NTA.APPLICATION.Cloud;
using NTA.APPLICATION.Licensing;
using NTA.APPLICATION.Provider;
using NTA.Tools.RemoveDemoBranch;

var config = new ConfigurationBuilder().AddUserSecrets("nta-crms-dev").AddEnvironmentVariables("NTA_").Build();
string? Arg(string name) => args.SkipWhile(a => !a.Equals(name, StringComparison.OrdinalIgnoreCase)).Skip(1).FirstOrDefault();
var configured = config.GetSection("Workstations").GetChildren()
    .Select(c => new ConfiguredWorkstation(c["Name"] ?? c.Key, c["ConnectionString"] ?? ""))
    .Where(w => w.ConnectionString.Length > 0).ToList();
var list = new BranchWorkstations(BranchWorkstations.DefaultFilePath, new CloudApi(null), new NoProtector());

if (args.Contains("--list", StringComparer.OrdinalIgnoreCase))
{
    var entries = list.Entries();
    Console.WriteLine(entries.Count == 0 ? "No branch workstations have been added on this PC." : "Branch workstations added on this PC:");
    foreach (var e in entries) Console.WriteLine($"  {e.Name}  (branch {e.BranchName}, database {e.Database}, added {e.AddedUtc.ToLocalTime():MMM d, yyyy h:mm tt})");
    return 0;
}

var club = Arg("--club");
var branch = Arg("--branch");
if (string.IsNullOrWhiteSpace(club) || string.IsNullOrWhiteSpace(branch))
{
    Console.WriteLine("Usage: remove-demo-branch --club <club code, e.g. TENANT-C> --branch <branch name> [--yes]   |   --list");
    return 2;
}

var master = new MasterDatabases(k => config.GetConnectionString(k));
var remover = new DemoBranchRemover(master, configured, list);
var plan = remover.Plan(club, branch);
if (plan.Refused is not null)
{
    Console.WriteLine("Not removed: " + plan.Refused);
    return 1;
}
Console.WriteLine($"{plan.CompanyName}: removing the branch {plan.BranchName} would touch:");
foreach (var line in plan.Lines) Console.WriteLine("  - " + line);

if (!args.Contains("--yes", StringComparer.OrdinalIgnoreCase))
{
    Console.WriteLine("\nNothing was changed. Add --yes to remove it.");
    return 0;
}
// The apps keep databases open and cache the workstation list: they must be closed, and this tool never closes them.
var running = Process.GetProcesses().Where(p => p.ProcessName is "NTA_CRMS" or "NTA_Provider").Select(p => p.ProcessName).Distinct().ToList();
if (running.Count > 0)
{
    Console.WriteLine($"\nNot removed: close {string.Join(" and ", running.Select(n => n == "NTA_CRMS" ? "the CRMS app" : "the Provider Console"))} first, then run this again.");
    return 1;
}
try
{
    foreach (var step in remover.Execute(plan)) Console.WriteLine("  done: " + step);
    Console.WriteLine($"\n{plan.BranchName} is removed. It can be requested, approved and set up again under the same name.");
    return 0;
}
catch (Exception ex)
{
    Console.WriteLine("\nStopped: " + ex.GetBaseException().Message + "\nWhat was done stays done; run the same command again to finish.");
    return 1;
}

/// <summary>The tool never needs a key: it only reads which branch each workstation is.</summary>
sealed class NoProtector : ISecretProtector
{
    public string Protect(string secret) => throw new NotSupportedException();
    public string Unprotect(string protectedSecret) => throw new NotSupportedException();
}
