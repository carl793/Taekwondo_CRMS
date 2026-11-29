using Microsoft.EntityFrameworkCore;
using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA.APPLICATION.Security;
using NTA.DOMAIN.Common;
using NTA.DOMAIN.Entities.Club;
using NTA.DOMAIN.Licensing;
using NTA.DOMAIN.Services;
using NTA.INFRASTRUCTURE.data;

namespace NTA.APPLICATION.Services;

/// <summary>
/// Business Management → People (Admin, Main branch only): the club's staff accounts.
/// Accounts are deactivated, never deleted (their names stay on the records they made).
/// Guards: you can't deactivate or demote yourself, and the club always keeps one active Admin.
/// Every change is written to the club-wide audit log.
/// </summary>
public sealed class PeopleService : ServiceBase
{
    public const int MinPasswordLength = 8;

    public PeopleService(CrmsDatabases databases, UserSession session) : base(databases, session) { }

    public List<StaffListItem> List(StaffFilter filter)
    {
        if (!CanReadAsAdmin(Features.People)) return new();
        using var db = Databases.Branch();
        var branches = db.Branches.AsNoTracking().ToDictionary(b => b.BranchId, b => b.BranchName);
        var query = db.Users.AsNoTracking().AsQueryable();
        if (Clean(filter.Search) is { } q) query = query.Where(u => u.FullName.Contains(q) || u.Email.Contains(q));
        if (filter.Role is { } role) query = query.Where(u => u.Role == role);
        if (filter.Active is { } active) query = query.Where(u => u.IsActive == active);

        return query.OrderByDescending(u => u.IsActive).ThenBy(u => u.FullName).ToList().Select(u => new StaffListItem
        {
            UserId = u.UserId,
            IsActive = u.IsActive,
            IsSelf = u.UserId == Session.UserId,
            Name = u.FullName + (u.UserId == Session.UserId ? " (you)" : ""),
            Email = u.Email,
            Role = Labels.Role(u.Role),
            HomeBranch = u.BranchId is { } b ? branches.GetValueOrDefault(b, "(unknown branch)") : "Any branch",
            Status = u.IsActive ? "Active" : "Inactive",
            LastSignIn = AppClock.FormatDateTime(u.LastLoginAt)
        }).ToList();
    }

    /// <summary>"Any branch" (null) plus the club's active branches.</summary>
    public List<ListOption> BranchOptions()
    {
        using var db = Databases.Branch();
        var options = new List<ListOption> { new(null, "Any branch") };
        options.AddRange(db.Branches.AsNoTracking().Where(b => b.IsActive).OrderByDescending(b => b.IsMainBranch).ThenBy(b => b.BranchName)
            .Select(b => new ListOption(b.BranchId, b.BranchName + (b.IsMainBranch ? " (Main)" : ""))).ToList());
        return options;
    }

    public StaffFormModel New() => new() { Role = UserRoles.DeskStaff, IsActive = true };

    public OperationResult<StaffFormModel> Get(Guid userId)
    {
        if (!CanReadAsAdmin(Features.People)) return OperationResult<StaffFormModel>.Fail("Only an Admin at the Main branch can manage staff.");
        using var db = Databases.Branch();
        var u = db.Users.AsNoTracking().FirstOrDefault(x => x.UserId == userId);
        if (u is null) return OperationResult<StaffFormModel>.Fail("Staff account not found.");
        return OperationResult<StaffFormModel>.Ok(new StaffFormModel
        {
            UserId = u.UserId,
            FullName = u.FullName,
            Email = u.Email,
            Role = u.Role,
            BranchId = u.BranchId,
            IsActive = u.IsActive,
            IsSelf = u.UserId == Session.UserId
        });
    }

    public OperationResult<Guid> Save(StaffFormModel m)
    {
        if (DenyAdminWrite<Guid>(Features.People, "manage staff accounts") is { } denied) return denied;
        using var db = Databases.Branch();
        var isNew = m.UserId is null;
        var user = isNew ? new User() : db.Users.FirstOrDefault(u => u.UserId == m.UserId);
        if (user is null) return OperationResult<Guid>.Fail("Staff account not found.");

        var errors = new List<string>();
        var name = CleanRequired(m.FullName);
        var email = CleanRequired(m.Email).ToLowerInvariant();
        if (name.Length == 0) errors.Add("Full name is required.");
        else if (name.Length > 150) errors.Add("Full name: at most 150 characters.");
        if (!ContactRules.IsValidEmail(email)) errors.Add("A valid email address is required (it is the sign-in name).");
        else if (email.Length > 200) errors.Add("Email: at most 200 characters.");
        else if (db.Users.IgnoreQueryFilters().Any(u => u.Email == email && u.UserId != user.UserId))
            errors.Add("Another staff account already uses this email.");
        if (m.Role is not (UserRoles.Admin or UserRoles.Manager or UserRoles.DeskStaff)) errors.Add("Choose a role.");
        if (m.BranchId is { } branchId && !db.Branches.Any(b => b.BranchId == branchId && b.IsActive))
            errors.Add("Choose an active branch, or \"Any branch\".");
        if (isNew)
        {
            if ((m.Password ?? "").Length < MinPasswordLength) errors.Add($"Password: at least {MinPasswordLength} characters.");
        }
        else
        {
            var self = user.UserId == Session.UserId;
            if (self && !m.IsActive) errors.Add("You can't deactivate your own account.");
            if (self && m.Role != UserRoles.Admin) errors.Add("You can't remove your own Admin role. Ask another Admin.");
            var losesAdmin = user.Role == UserRoles.Admin && user.IsActive && (m.Role != UserRoles.Admin || !m.IsActive);
            if (losesAdmin && !db.Users.Any(u => u.UserId != user.UserId && u.Role == UserRoles.Admin && u.IsActive))
                errors.Add("This is the club's only active Admin. Make another account an Admin first.");
        }
        if (errors.Count > 0) return OperationResult<Guid>.Fail(errors);

        var changes = new List<string>();
        void Track(string field, string? before, string? after)
        {
            if (!isNew && before != after) changes.Add($"{field}: {before ?? "—"} → {after ?? "—"}");
        }
        var branchNames = db.Branches.AsNoTracking().ToDictionary(b => b.BranchId, b => b.BranchName);
        string BranchLabel(Guid? id) => id is { } g ? branchNames.GetValueOrDefault(g, "?") : "Any branch";
        Track("Name", user.FullName, name);
        Track("Email", user.Email, email);
        Track("Role", Labels.Role(user.Role), Labels.Role(m.Role!));
        Track("Signs in at", BranchLabel(user.BranchId), BranchLabel(m.BranchId));
        var activeChanged = !isNew && user.IsActive != m.IsActive;

        user.FullName = name;
        user.Email = email;
        user.Role = m.Role!;
        user.BranchId = m.BranchId;
        user.IsActive = m.IsActive;
        if (isNew)
        {
            user.PasswordHash = PasswordHasher.Hash(m.Password!);
            db.Users.Add(user);
            ClubAudit(db, AuditActions.Create, nameof(User), user.UserId, $"{name} ({Labels.Role(user.Role)}, {email})");
        }
        else
        {
            if (changes.Count > 0) ClubAudit(db, AuditActions.Update, nameof(User), user.UserId, $"{name}: " + string.Join("; ", changes));
            if (activeChanged)
                ClubAudit(db, m.IsActive ? AuditActions.Activate : AuditActions.Deactivate, nameof(User), user.UserId, name);
        }
        db.SaveChanges();
        return OperationResult<Guid>.Ok(user.UserId);
    }

    /// <summary>Sets a new password (the staff member should change it after signing in).</summary>
    public OperationResult ResetPassword(Guid userId, string newPassword)
    {
        if (DenyAdminWrite(Features.People, "reset passwords") is { } denied) return denied;
        if ((newPassword ?? "").Length < MinPasswordLength)
            return OperationResult.Fail($"Password: at least {MinPasswordLength} characters.");
        using var db = Databases.Branch();
        var user = db.Users.FirstOrDefault(u => u.UserId == userId);
        if (user is null) return OperationResult.Fail("Staff account not found.");
        user.PasswordHash = PasswordHasher.Hash(newPassword!);
        ClubAudit(db, AuditActions.PasswordReset, nameof(User), user.UserId, user.FullName);
        db.SaveChanges();
        return OperationResult.Ok();
    }
}
