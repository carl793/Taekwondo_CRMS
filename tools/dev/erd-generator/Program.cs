using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using NTA.INFRASTRUCTURE.data;

// Writes docs/ERD_v6.md from the code's own database model (no database is opened), so the diagram
// can't drift from the tables. Run it after every migration: dotnet run
const string Target = @"C:\Users\63960\source\repos\docs\ERD_v6.md";
const string NoDb = @"Server=.;Database=none;Integrated Security=true";
using var branchDb = new BranchDbContext(new DbContextOptionsBuilder<BranchDbContext>().UseSqlServer(NoDb).Options);
using var masterDb = new MasterCrmDbContext(new DbContextOptionsBuilder<MasterCrmDbContext>().UseSqlServer(NoDb).Options);
var branch = branchDb.Model.GetEntityTypes().Where(e => !e.IsOwned()).ToDictionary(e => e.ClrType.Name);
var master = masterDb.Model.GetEntityTypes().Where(e => !e.IsOwned()).ToDictionary(e => e.ClrType.Name);

string[] common = ["CreatedAt", "UpdatedAt", "IsDeleted", "SyncedAt", "BranchId"];
var groups = new (string Title, string Note, string[] Entities)[]
{
    ("Club-wide: staff, branches and catalogs", "Written only by the Main branch.", ["User", "Branch", "MembershipPlan", "Promo", "ChargeFee", "BeltRank", "AgeCategory", "WeightCategory", "InquiryReasonType", "RiskRuleConfig", "EmailTemplateConfig", "TenantAuditLog"]),
    ("Front desk: leads, athletes, check-ins, emails, feedback", "Written by the branch that owns the row.", ["Lead", "TrialSession", "Athlete", "AttendanceRecord", "EmailLog", "FeedbackComplaint", "AuditLog"]),
    ("Money", "Written by the branch that owns the row. A payment is never edited; a refund is its own row.", ["Athlete", "Charge", "Payment", "Refund"]),
    ("Development: promotion tests and tournaments", "Written by the branch that owns the row. Each entry has at most one fee charge.", ["Athlete", "Charge", "PromotionTestEvent", "PromotionTestParticipant", "BeltPromotionRecord", "TournamentEvent", "TournamentRoster"]),
    ("Retention and inventory", "Written by the branch that owns the row.", ["Athlete", "RetentionFlag", "RetentionAction", "Campaign", "CampaignTarget", "EquipmentItem", "EquipmentMovement"]),
    ("This PC only", "Never synced.", ["BranchLicense"])
};
var covered = groups.SelectMany(g => g.Entities).ToHashSet();
var masterNames = master.Keys.Where(k => master[k].ClrType.Namespace!.StartsWith("NTA.DOMAIN") && !k.StartsWith("Identity") && !k.Contains("SuperAdmin") && !k.Contains("ProviderUser")).ToArray();
var missing = branch.Keys.Where(k => !covered.Contains(k)).ToList();
if (missing.Count > 0) { Console.WriteLine("Not in any group: " + string.Join(", ", missing)); return 1; }

string TypeOf(IProperty p)
{
    var t = Nullable.GetUnderlyingType(p.ClrType) ?? p.ClrType;
    return t == typeof(Guid) ? "guid" : t == typeof(string) ? p.GetMaxLength() is { } n ? $"nvarchar_{n}" : "nvarchar_max" : t == typeof(decimal) ? "decimal" : t == typeof(DateOnly) ? "date"
        : t == typeof(DateTime) ? "datetime" : t == typeof(TimeOnly) ? "time" : t == typeof(bool) ? "bool" : t == typeof(int) ? "int" : t == typeof(long) ? "bigint" : t.Name.ToLowerInvariant();
}

void Entity(StringBuilder sb, IEntityType e, bool full, ISet<string> inGroup)
{
    sb.AppendLine($"    {e.ClrType.Name} {{");
    foreach (var p in e.GetProperties().OrderBy(p => !p.IsPrimaryKey()).ThenBy(p => p.PropertyInfo is null ? 999 : Array.IndexOf(e.ClrType.GetProperties(), e.ClrType.GetProperty(p.Name))))
    {
        var keepBranch = e.ClrType.Name is "User" or "BranchLicense" or "CompanySyncCredential" or "SystemLog";
        if (common.Contains(p.Name) && !p.IsPrimaryKey() && !(p.Name == "BranchId" && keepBranch)) continue;
        if (!full && !p.IsPrimaryKey()) continue;
        var key = p.IsPrimaryKey() ? " PK" : p.IsForeignKey() ? " FK" : "";
        var note = p.IsNullable ? "optional" : "";
        if (p.IsForeignKey() && p.GetContainingForeignKeys().FirstOrDefault() is { } fk && !inGroup.Contains(fk.PrincipalEntityType.ClrType.Name)) note = (note.Length > 0 ? note + ", " : "") + "to " + fk.PrincipalEntityType.ClrType.Name;
        if (key.Length == 0 && TypeOf(p) == "guid") note = (note.Length > 0 ? note + ", " : "") + "plain id, checked in services";
        sb.AppendLine($"        {TypeOf(p)} {p.Name}{key}{(note.Length > 0 ? $" \"{note}\"" : "")}");
    }
    sb.AppendLine("    }");
}

int Diagram(StringBuilder sb, Dictionary<string, IEntityType> model, string[] names, HashSet<string> drawn)
{
    var inGroup = names.ToHashSet();
    sb.AppendLine("```mermaid").AppendLine("erDiagram");
    foreach (var n in names) { Entity(sb, model[n], !drawn.Contains(n), inGroup); drawn.Add(n); }
    var lines = 0;
    foreach (var n in names)
        foreach (var fk in model[n].GetForeignKeys())
        {
            var parent = fk.PrincipalEntityType.ClrType.Name;
            if (!inGroup.Contains(parent)) continue;
            var left = fk.IsRequired ? "||" : "|o";
            var right = fk.IsUnique ? "o|" : "o{";
            sb.AppendLine($"    {parent} {left}--{right} {n} : \"{string.Join(", ", fk.Properties.Select(p => p.Name))}\"");
            lines++;
        }
    sb.AppendLine("```").AppendLine();
    return lines;
}

string Uniques(IEnumerable<IEntityType> types)
{
    var rows = types.SelectMany(e => e.GetIndexes().Where(i => i.IsUnique).Select(i => $"- **{e.ClrType.Name}**: {string.Join(" + ", i.Properties.Select(p => p.Name))}{(i.GetFilter() is { } f ? $" (where {f.Replace("[", "").Replace("]", "")})" : "")}"));
    return string.Join("\n", rows);
}

var o = new StringBuilder();
o.AppendLine("# NTA Athlete CRMS: ERD v6").AppendLine();
o.AppendLine($"Generated from the code's database model by `tools/dev/erd-generator` ({branch.Count} branch tables, {masterNames.Length} Master tables). It replaces `NTA_CRMS_ERD (6).md`. Don't edit it by hand; run the generator after a migration.").AppendLine();
o.AppendLine("- **Branch design**: every branch's local database and every club's cloud database. **Master design**: the provider's local and cloud Master.");
o.AppendLine("- Not drawn, on every synced table: `CreatedAt`, `UpdatedAt`, `IsDeleted`, `SyncedAt`; and `BranchId` on every day-to-day table (stamped automatically).");
o.AppendLine("- Keys are GUIDs. Money is decimal(10,2). Times are stored in UTC. `nvarchar_100` means at most 100 characters.");
o.AppendLine("- \"plain id, checked in services\": the column names a row of another table but is not a database foreign key (club-wide catalogs and staff).");
o.AppendLine("- A table drawn a second time shows only its key.").AppendLine();
var drawnBranch = new HashSet<string>();
var i = 1;
foreach (var g in groups)
{
    o.AppendLine($"## {i++}. {g.Title}").AppendLine().AppendLine(g.Note).AppendLine();
    Diagram(o, branch, g.Entities, drawnBranch);
}
o.AppendLine($"## {i++}. Master database").AppendLine().AppendLine("Clubs, plans, features, branches and keys. Super-admin sign-in tables are local only and not drawn.").AppendLine();
Diagram(o, master, masterNames, new HashSet<string>());
o.AppendLine($"## {i}. Unique rules").AppendLine().AppendLine("These are enforced by the database itself:").AppendLine();
o.AppendLine(Uniques(branch.Values)).AppendLine();
o.AppendLine("Master:").AppendLine().AppendLine(Uniques(masterNames.Select(n => master[n])));
File.WriteAllText(Target, o.ToString().Replace("\r\n", "\n"), new UTF8Encoding(false));
Console.WriteLine($"written: {Target}, {branch.Count} + {masterNames.Length} tables");
return 0;
