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
    ("This PC only", "Never synced.", ["BranchLicense", "SyncCursor"])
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

// ---------------------------------------------------------------- complete diagrams (9.37 documentation)
// docs/erd/: one Mermaid diagram per database with EVERY column (draw.io: Arrange > Insert > Advanced > Mermaid),
// and a native draw.io file (File > Open, or Import) with editable tables and one line per foreign key.
var erdDir = Path.Combine(Path.GetDirectoryName(Target)!, "erd");
Directory.CreateDirectory(erdDir);
var branchOrder = groups.SelectMany(g => g.Entities).Distinct().ToList();

string Full(Dictionary<string, IEntityType> model, IEnumerable<string> names, string title)
{
    var list = names.ToList();
    var set = list.ToHashSet();
    var sb = new StringBuilder();
    sb.AppendLine("---").AppendLine($"title: {title}").AppendLine("---").AppendLine("erDiagram");
    foreach (var n in list)
    {
        var e = model[n];
        sb.AppendLine($"    {n} {{");
        foreach (var p in Columns(e))
        {
            var key = p.IsPrimaryKey() ? " PK" : p.IsForeignKey() ? " FK" : IsUnique(e, p) ? " UK" : "";
            var note = p.IsNullable ? "optional" : "";
            sb.AppendLine($"        {TypeOf(p)} {p.Name}{key}{(note.Length > 0 ? $" \"{note}\"" : "")}");
        }
        sb.AppendLine("    }");
    }
    foreach (var n in list)
        foreach (var fk in model[n].GetForeignKeys())
        {
            var parent = fk.PrincipalEntityType.ClrType.Name;
            if (!set.Contains(parent)) continue;
            sb.AppendLine($"    {parent} {(fk.IsRequired ? "||" : "|o")}--{(fk.IsUnique ? "o|" : "o{")} {n} : \"{string.Join(", ", fk.Properties.Select(p => p.Name))}\"");
        }
    return sb.ToString();
}

IEnumerable<IProperty> Columns(IEntityType e) =>
    e.GetProperties().OrderBy(p => !p.IsPrimaryKey())
        .ThenBy(p => p.PropertyInfo is null ? 999 : Array.IndexOf(e.ClrType.GetProperties(), e.ClrType.GetProperty(p.Name)));

bool IsUnique(IEntityType e, IProperty p) => e.GetIndexes().Any(i => i.IsUnique && i.Properties.Count == 1 && i.Properties[0] == p && i.GetFilter() is null);

File.WriteAllText(Path.Combine(erdDir, "branch-database.mmd"),
    Full(branch, branchOrder, $"NTA CRMS - branch database (every branch's local DB and each club's cloud DB), {branch.Count} tables"), new UTF8Encoding(false));
File.WriteAllText(Path.Combine(erdDir, "master-database.mmd"),
    Full(master, masterNames, $"NTA CRMS - Master database (provider, local and cloud), {masterNames.Length} tables"), new UTF8Encoding(false));

// draw.io: one column of tables per group, the Master to the right; rows are separate cells so each line
// joins the foreign-key column to the parent's key.
string X(string s) => System.Security.SecurityElement.Escape(s)!;
var cells = new StringBuilder();
var rowIds = new Dictionary<(string Db, string Table, string Column), string>();
var tableIds = new Dictionary<(string Db, string Table), string>();
var nextId = 2;
const int Width = 250, Head = 30, Row = 22, Gap = 40, ColumnGap = 120;
var columnX = 0;
void Place(string db, Dictionary<string, IEntityType> model, IEnumerable<string> names, string header, string colour)
{
    var y = 0;
    cells.AppendLine($"<mxCell id=\"{nextId++}\" value=\"{X(header)}\" style=\"text;html=1;fontSize=16;fontStyle=1;align=left;verticalAlign=middle;\" vertex=\"1\" parent=\"1\"><mxGeometry x=\"{columnX}\" y=\"-50\" width=\"{Width + 60}\" height=\"30\" as=\"geometry\"/></mxCell>");
    foreach (var n in names)
    {
        if (tableIds.ContainsKey((db, n))) continue;
        var e = model[n];
        var cols = Columns(e).ToList();
        var id = $"{db}-{n}";
        tableIds[(db, n)] = id;
        cells.AppendLine($"<mxCell id=\"{id}\" value=\"{X(n)}\" style=\"swimlane;fontStyle=1;childLayout=stackLayout;horizontal=1;startSize={Head};horizontalStack=0;resizeParent=1;resizeParentMax=0;resizeLast=0;collapsible=1;marginBottom=0;html=1;fillColor={colour};rounded=1;arcSize=6;\" vertex=\"1\" parent=\"1\"><mxGeometry x=\"{columnX}\" y=\"{y}\" width=\"{Width}\" height=\"{Head + Row * cols.Count}\" as=\"geometry\"/></mxCell>");
        var r = 0;
        foreach (var p in cols)
        {
            var key = p.IsPrimaryKey() ? "PK " : p.IsForeignKey() ? "FK " : IsUnique(e, p) ? "UK " : "";
            var text = $"{key}{p.Name} : {TypeOf(p)}{(p.IsNullable ? " ?" : "")}";
            var rid = $"{id}-{p.Name}";
            rowIds[(db, n, p.Name)] = rid;
            var bold = p.IsPrimaryKey() ? "fontStyle=1;" : p.IsForeignKey() ? "fontStyle=2;" : "";
            cells.AppendLine($"<mxCell id=\"{rid}\" value=\"{X(text)}\" style=\"text;strokeColor=none;fillColor=none;align=left;verticalAlign=middle;spacingLeft=6;html=1;{bold}portConstraint=eastwest;\" vertex=\"1\" parent=\"{id}\"><mxGeometry y=\"{Head + Row * r++}\" width=\"{Width}\" height=\"{Row}\" as=\"geometry\"/></mxCell>");
        }
        y += Head + Row * cols.Count + Gap;
    }
    columnX += Width + ColumnGap;
}
var colours = new[] { "#dae8fc", "#d5e8d4", "#fff2cc", "#e1d5e7", "#f8cecc", "#f5f5f5" };
for (var g = 0; g < groups.Length; g++) Place("branch", branch, groups[g].Entities, $"{g + 1}. {groups[g].Title}", colours[g]);
columnX += ColumnGap;
Place("master", master, masterNames, "Master database (provider)", "#ffe6cc");
void Lines(string db, Dictionary<string, IEntityType> model, IEnumerable<string> names)
{
    foreach (var n in names)
        foreach (var fk in model[n].GetForeignKeys())
        {
            var parent = fk.PrincipalEntityType.ClrType.Name;
            if (!tableIds.ContainsKey((db, parent))) continue;
            var source = rowIds[(db, parent, fk.PrincipalKey.Properties[0].Name)];
            var target = rowIds[(db, n, fk.Properties[0].Name)];
            var start = "ERmandOne";
            var end = fk.IsUnique ? (fk.IsRequired ? "ERmandOne" : "ERzeroToOne") : (fk.IsRequired ? "ERoneToMany" : "ERzeroToMany");
            cells.AppendLine($"<mxCell id=\"{nextId++}\" value=\"\" style=\"edgeStyle=entityRelationEdgeStyle;html=1;endArrow={end};startArrow={start};endFill=0;startFill=0;rounded=1;strokeColor=#6c8ebf;\" edge=\"1\" parent=\"1\" source=\"{source}\" target=\"{target}\"><mxGeometry relative=\"1\" as=\"geometry\"/></mxCell>");
        }
}
Lines("branch", branch, branchOrder);
Lines("master", master, masterNames);
var drawio = new StringBuilder();
drawio.AppendLine("<mxfile host=\"app.diagrams.net\">");
drawio.AppendLine("  <diagram id=\"nta-crms-erd\" name=\"NTA CRMS ERD\">");
drawio.AppendLine("    <mxGraphModel dx=\"1600\" dy=\"900\" grid=\"1\" gridSize=\"10\" guides=\"1\" tooltips=\"1\" connect=\"1\" arrows=\"1\" fold=\"1\" page=\"0\" pageScale=\"1\" math=\"0\" shadow=\"0\">");
drawio.AppendLine("      <root>");
drawio.AppendLine("<mxCell id=\"0\"/>");
drawio.AppendLine("<mxCell id=\"1\" parent=\"0\"/>");
drawio.Append(cells);
drawio.AppendLine("      </root>").AppendLine("    </mxGraphModel>").AppendLine("  </diagram>").AppendLine("</mxfile>");
File.WriteAllText(Path.Combine(erdDir, "NTA_CRMS_ERD.drawio"), drawio.ToString(), new UTF8Encoding(false));
Console.WriteLine($"written: {erdDir} (branch-database.mmd, master-database.mmd, NTA_CRMS_ERD.drawio: {tableIds.Count} tables, {nextId} cells)");
return 0;
