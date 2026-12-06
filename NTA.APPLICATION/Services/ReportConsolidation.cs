using Microsoft.EntityFrameworkCore;
using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;

namespace NTA.APPLICATION.Services;

/// <summary>
/// Lab 3 (D4): Reports → Branch Consolidation, at the Main branch of a Premium club. The same key figures as Reports,
/// worked out with the same rules for each branch alone and for all branches together, from Main's read-only copies
/// of the other branches' records (as received at Main's last sync).
/// </summary>
public sealed partial class ReportService
{
    public OperationResult<BranchComparison> Compare(ReportFilter filter)
    {
        if (!CanView || !CanConsolidate) return OperationResult<BranchComparison>.Fail("Branch consolidation is for the Main branch's Admins, on the Premium plan.");
        List<(Guid Id, string Name)> branches;
        using (var db = Databases.Branch())
            branches = db.Branches.AsNoTracking().OrderByDescending(b => b.IsMainBranch).ThenBy(b => b.BranchName)
                .Select(b => new { b.BranchId, b.BranchName, b.IsActive }).ToList()
                .Select(b => (b.BranchId, b.BranchName + (b.IsActive ? "" : " (inactive)"))).ToList();
        var columns = new List<(string Name, ReportData Data)>();
        foreach (var (id, name) in branches)
        {
            var one = Get(new ReportFilter { From = filter.From, To = filter.To, Branches = [id] });
            if (!one.Succeeded) return OperationResult<BranchComparison>.Fail(one.Errors);
            columns.Add((name, one.Value!));
        }
        var all = Get(new ReportFilter { From = filter.From, To = filter.To, Branches = branches.Select(b => b.Id).ToList() });
        if (!all.Succeeded) return OperationResult<BranchComparison>.Fail(all.Errors);
        columns.Add(("All branches", all.Value!));

        var first = all.Value!;
        return OperationResult<BranchComparison>.Ok(new BranchComparison
        {
            Columns = columns.Select(c => c.Name).ToList(),
            Rows = first.Kpis.Select((k, i) => new BranchComparisonRow(k.Group, k.Name,
                columns.Select(c => c.Data.Kpis.Count > i ? c.Data.Kpis[i].Value : "—").ToList(), k.Definition)).ToList(),
            Period = first.Period,
            Note = "Other branches as received at Main's last sync" + (ReceivedAt() is { } at ? $": {AppClock.FormatDateTime(at)}." : ": nothing received yet.") +
                   " Each branch's figures are counted with the same rules as Reports; rates for all branches are worked out from all the records, not averaged."
        });
    }

    private DateTime? ReceivedAt()
    {
        using var db = Databases.Branch();
        return db.SyncCursors.AsNoTracking().Select(c => (DateTime?)c.UpdatedAt).Max();
    }
}
