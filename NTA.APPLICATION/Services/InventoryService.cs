using Microsoft.EntityFrameworkCore;
using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA.DOMAIN.Common;
using NTA.DOMAIN.Entities.Branch;
using NTA.DOMAIN.Licensing;
using NTA.DOMAIN.Services;
using NTA.INFRASTRUCTURE.data;

namespace NTA.APPLICATION.Services;

/// <summary>
/// Development &amp; Retention → Inventory (Standard, Manager and up). Stock on hand is always the sum
/// of an item's movements; it is never typed. A movement that would make it negative is refused
/// under a lock, so two PCs can't both take the last item. Items are switched off, never deleted.
/// </summary>
public sealed class InventoryService : ServiceBase
{
    private const int MaxQuantity = 100_000;

    public InventoryService(CrmsDatabases databases, UserSession session) : base(databases, session) { }

    public bool CanView => CanReadAsManager(Features.Inventory);
    public bool CanWrite => CanView && Session.CanWrite(Features.Inventory);

    public List<InventoryItemRow> List(InventoryFilter filter)
    {
        if (!CanView) return new();
        using var db = Databases.Branch();
        var query = db.EquipmentItems.AsNoTracking();
        if (!filter.IncludeInactive) query = query.Where(i => i.IsActive);
        if (filter.Category is { } category) query = query.Where(i => i.Category == category);
        if (Clean(filter.Search) is { } q) query = query.Where(i => i.ItemName.Contains(q) || (i.Category != null && i.Category.Contains(q)));
        return query.Select(i => new
            {
                i.ItemId, i.ItemName, i.Category, i.ReorderThreshold, i.IsActive,
                Stock = i.Movements.Sum(m => (int?)m.Quantity) ?? 0,
                Last = i.Movements.Max(m => (DateOnly?)m.MovementDate)
            }).ToList()
            .Select(i => (Row: i, Low: i.IsActive && StockRules.IsLow(i.Stock, i.ReorderThreshold)))
            .Where(x => !filter.LowOnly || x.Low)
            .OrderByDescending(x => x.Low).ThenBy(x => x.Row.ItemName)
            .Select(x => new InventoryItemRow
            {
                ItemId = x.Row.ItemId,
                IsActive = x.Row.IsActive,
                IsLow = x.Low,
                StockValue = x.Row.Stock,
                Item = x.Row.ItemName,
                Category = x.Row.Category ?? "—",
                Stock = x.Row.Stock.ToString("#,##0"),
                Threshold = x.Row.ReorderThreshold.ToString("#,##0"),
                Notice = !x.Row.IsActive ? "Switched off" : x.Row.Stock == 0 ? "Out of stock" : x.Low ? "Reorder needed" : "",
                LastMovement = AppClock.FormatDate(x.Row.Last)
            }).ToList();
    }

    public List<ListOption> Categories()
    {
        if (!CanView) return new();
        using var db = Databases.Branch();
        return db.EquipmentItems.AsNoTracking().Where(i => i.Category != null).Select(i => i.Category!).Distinct().OrderBy(c => c).ToList()
            .Select(c => new ListOption(c, c)).ToList();
    }

    public int LowStockCount()
    {
        if (!CanView) return 0;
        using var db = Databases.Branch();
        return db.EquipmentItems.AsNoTracking().Count(i => i.IsActive && (i.Movements.Sum(m => (int?)m.Quantity) ?? 0) <= i.ReorderThreshold);
    }

    public OperationResult<InventoryItemModel> Get(Guid itemId)
    {
        if (!CanView) return OperationResult<InventoryItemModel>.Fail("Inventory is for Managers and Admins, from the Standard plan.");
        using var db = Databases.Branch();
        var i = db.EquipmentItems.AsNoTracking().FirstOrDefault(x => x.ItemId == itemId);
        return i is null
            ? OperationResult<InventoryItemModel>.Fail("Item not found.")
            : OperationResult<InventoryItemModel>.Ok(new InventoryItemModel { ItemId = i.ItemId, Name = i.ItemName, Category = i.Category, ReorderThreshold = i.ReorderThreshold });
    }

    /// <summary>The item's movements, newest first, with the stock after each one.</summary>
    public List<StockMovementRow> Movements(Guid itemId)
    {
        if (!CanView) return new();
        var lookups = LoadLookups();
        using var db = Databases.Branch();
        var rows = db.EquipmentMovements.AsNoTracking().Where(m => m.ItemId == itemId)
            .OrderBy(m => m.MovementDate).ThenBy(m => m.CreatedAt).ToList();
        var stock = 0;
        return rows.Select(m =>
            {
                stock += m.Quantity;
                return new StockMovementRow
                {
                    Date = AppClock.FormatDate(m.MovementDate),
                    Type = Labels.MovementType(m.MovementType),
                    Quantity = m.Quantity > 0 ? $"+{m.Quantity:#,##0}" : m.Quantity.ToString("#,##0"),
                    StockAfter = stock.ToString("#,##0"),
                    Reason = m.Reason ?? "",
                    RecordedBy = lookups.UserName(m.RecordedBy)
                };
            }).Reverse().ToList();
    }

    public OperationResult<Guid> Save(InventoryItemModel m)
    {
        if (DenyManagerWrite<Guid>(Features.Inventory, "change the inventory") is { } denied) return denied;
        var name = CleanRequired(m.Name);
        var errors = new List<string>();
        if (name.Length == 0) errors.Add("Item name is required.");
        else if (name.Length > 200) errors.Add("Item name: at most 200 characters.");
        if (Clean(m.Category) is { Length: > 100 }) errors.Add("Category: at most 100 characters.");
        if (m.ReorderThreshold < 0 || m.ReorderThreshold > MaxQuantity) errors.Add("Reorder level: 0 to 100,000.");
        if (m.ItemId is null && (m.OpeningStock < 0 || m.OpeningStock > MaxQuantity)) errors.Add("Opening stock: 0 to 100,000.");
        using var db = Databases.Branch();
        if (errors.Count == 0 && db.EquipmentItems.Any(i => i.ItemName == name && i.ItemId != (m.ItemId ?? Guid.Empty))) errors.Add("Another item already has this name.");
        if (errors.Count > 0) return OperationResult<Guid>.Fail(errors);

        var item = m.ItemId is { } id ? db.EquipmentItems.FirstOrDefault(i => i.ItemId == id) : new EquipmentItem();
        if (item is null) return OperationResult<Guid>.Fail("Item not found.");
        var before = $"{item.ItemName}, {item.Category ?? "no category"}, reorder at {item.ReorderThreshold}";
        item.ItemName = name;
        item.Category = Clean(m.Category);
        item.ReorderThreshold = m.ReorderThreshold;
        var after = $"{item.ItemName}, {item.Category ?? "no category"}, reorder at {item.ReorderThreshold}";
        if (m.ItemId is null)
        {
            db.EquipmentItems.Add(item);
            Audit(db, AuditActions.Create, nameof(EquipmentItem), item.ItemId, after + (m.OpeningStock > 0 ? $", opening stock {m.OpeningStock}" : ""));
            if (m.OpeningStock > 0)
                db.EquipmentMovements.Add(new EquipmentMovement
                {
                    ItemId = item.ItemId, MovementType = EquipmentMovementTypes.In, Quantity = m.OpeningStock, Reason = "Opening stock",
                    MovementDate = AppClock.Today, RecordedBy = Session.UserId
                });
        }
        else if (before != after) Audit(db, AuditActions.Update, nameof(EquipmentItem), item.ItemId, $"{before} → {after}");
        db.SaveChanges();
        return OperationResult<Guid>.Ok(item.ItemId);
    }

    public OperationResult SetActive(Guid itemId, bool active)
    {
        if (DenyManagerWrite(Features.Inventory, "change the inventory") is { } denied) return denied;
        using var db = Databases.Branch();
        var item = db.EquipmentItems.FirstOrDefault(i => i.ItemId == itemId);
        if (item is null) return OperationResult.Fail("Item not found.");
        if (item.IsActive == active) return OperationResult.Ok();
        item.IsActive = active;
        Audit(db, active ? AuditActions.Activate : AuditActions.Deactivate, nameof(EquipmentItem), itemId, item.ItemName);
        db.SaveChanges();
        return OperationResult.Ok();
    }

    /// <summary>Records a stock movement. The stock is re-counted under a lock on the item, and can never become negative.</summary>
    public OperationResult<int> Move(StockMovementModel m)
    {
        if (DenyManagerWrite<int>(Features.Inventory, "record a stock movement") is { } denied) return denied;
        var errors = new List<string>();
        var type = m.MovementType ?? "";
        if (!EquipmentMovementTypes.All.Contains(type)) errors.Add("Choose a movement type.");
        if (m.Quantity == 0 || Math.Abs(m.Quantity) > MaxQuantity) errors.Add("Quantity: from 1 to 100,000 (a minus sign takes stock away in an adjustment or correction).");
        else if (type is EquipmentMovementTypes.In or EquipmentMovementTypes.Discard && m.Quantity < 0) errors.Add("Enter how many, without a minus sign.");
        var reason = Clean(m.Reason);
        if (StockRules.NeedsReason(type) && reason is null) errors.Add("A reason is required for this movement.");
        if (reason is { Length: > 500 }) errors.Add("Reason: at most 500 characters.");
        if (m.MovementDate == default || m.MovementDate > AppClock.Today) errors.Add("The date can't be in the future.");
        if (errors.Count > 0) return OperationResult<int>.Fail(errors);

        OperationResult<int> result = OperationResult<int>.Fail("The movement could not be saved. Please try again.");
        using var db = Databases.Branch();
        InTransaction(db, () =>
        {
            db.Database.ExecuteSqlRaw("SELECT COUNT(*) FROM EquipmentItems WITH (UPDLOCK, HOLDLOCK) WHERE ItemId = {0}", m.ItemId);
            var item = db.EquipmentItems.FirstOrDefault(i => i.ItemId == m.ItemId);
            if (item is null) { result = OperationResult<int>.Fail("Item not found."); return false; }
            if (!item.IsActive) { result = OperationResult<int>.Fail("This item is switched off."); return false; }
            var stock = db.EquipmentMovements.Where(x => x.ItemId == m.ItemId).Sum(x => (int?)x.Quantity) ?? 0;
            var signed = StockRules.Signed(type, m.Quantity);
            if (stock + signed < 0) { result = OperationResult<int>.Fail($"Only {stock} in stock, so {-signed} can't be taken."); return false; }
            var movement = new EquipmentMovement
            {
                ItemId = m.ItemId, MovementType = type, Quantity = signed, Reason = reason, MovementDate = m.MovementDate, RecordedBy = Session.UserId
            };
            db.EquipmentMovements.Add(movement);
            Audit(db, AuditActions.StockMove, nameof(EquipmentItem), m.ItemId,
                $"{item.ItemName}: {Labels.MovementType(type).ToLowerInvariant()} {(signed > 0 ? "+" : "")}{signed}, stock {stock} → {stock + signed}" + (reason is null ? "" : $". {reason}"));
            db.SaveChanges();
            result = OperationResult<int>.Ok(stock + signed);
            return true;
        });
        return result;
    }
}
