using System.Net.Mail;
using System.Text.Json;
using System.Text.RegularExpressions;
using HTTTHD.Api.Data;
using HTTTHD.Api.Identity.Authentication;
using HTTTHD.Api.Identity.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace HTTTHD.Api.Identity.Accounts;

/// <summary>
/// T07 + T12.1: list, create, reset password, lock and unlock ordinary accounts.
/// Every write changes data, revokes sessions (when required) and writes the audit record in one
/// database transaction. Audit details never contain passwords, hashes or tokens (AC-17).
/// Admin accounts and the actor's own account are never managed here (US-ADMIN-01, AC-18).
/// There is deliberately no "edit account" operation (US-ACC-02, AC-22).
/// </summary>
public sealed class AccountAdminService(AppDbContext db, IPasswordHashService passwords, TimeProvider clock)
{
    private const int MaxPageSize = 100;
    private const int MaxReasonLength = 500;
    private const string AdminRoleCode = "ADMIN";
    private static readonly Regex UserNameFormat = new(@"^[^\s@]+$", RegexOptions.Compiled);
    private static readonly Regex CitizenIdFormat = new("^[0-9]{12}$", RegexOptions.Compiled);
    private static readonly Regex PhoneFormat = new("^[0-9]{10}$", RegexOptions.Compiled);

    public async Task<UserPage> ListAsync(UserListQuery query, CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, MaxPageSize);
        var accounts = db.UserAccounts.AsNoTracking().AsQueryable();

        var search = query.Search?.Trim();
        if (!string.IsNullOrEmpty(search))
        {
            var pattern = "%" + EscapeLike(search) + "%";
            accounts = accounts.Where(account =>
                EF.Functions.ILike(account.UserName, pattern) || EF.Functions.ILike(account.Email, pattern) ||
                EF.Functions.ILike(account.FullName, pattern) || EF.Functions.ILike(account.CitizenId, pattern) ||
                EF.Functions.ILike(account.PhoneNumber, pattern));
        }

        if (string.Equals(query.Status, "locked", StringComparison.OrdinalIgnoreCase))
            accounts = accounts.Where(account => account.IsLocked);
        else if (string.Equals(query.Status, "active", StringComparison.OrdinalIgnoreCase))
            accounts = accounts.Where(account => !account.IsLocked);

        if (!string.IsNullOrWhiteSpace(query.RoleCode))
        {
            var roleCode = query.RoleCode.Trim();
            accounts = accounts.Where(account => db.UserRoles.Any(userRole =>
                userRole.UserAccountId == account.Id &&
                db.Roles.Any(role => role.Id == userRole.RoleId && role.Code == roleCode)));
        }

        var total = await accounts.CountAsync(cancellationToken);
        var offset = ((long)page - 1) * pageSize;
        if (offset >= total) return new UserPage([], page, pageSize, total);
        var rows = await accounts.OrderByDescending(account => account.CreatedAtUtc)
            .ThenBy(account => account.UserName)
            .Skip((int)offset).Take(pageSize).ToListAsync(cancellationToken);

        var ids = rows.Select(account => account.Id).ToList();
        var roleRows = await (
            from userRole in db.UserRoles.AsNoTracking()
            join role in db.Roles.AsNoTracking() on userRole.RoleId equals role.Id
            where ids.Contains(userRole.UserAccountId)
            select new { userRole.UserAccountId, role.Code }).ToListAsync(cancellationToken);
        var rolesByAccount = roleRows.GroupBy(row => row.UserAccountId)
            .ToDictionary(group => group.Key, group => group.Select(row => row.Code).OrderBy(code => code).ToList());

        var items = rows.Select(account =>
        {
            var roles = rolesByAccount.TryGetValue(account.Id, out var codes) ? codes : [];
            return ToItem(account, roles, account.IsBootstrapAdmin || roles.Contains(AdminRoleCode));
        }).ToList();
        return new UserPage(items, page, pageSize, total);
    }

    public async Task<AccountResult<UserListItem>> CreateAsync(Guid actorId, CreateUserCommand command,
        CancellationToken cancellationToken = default)
    {
        var userName = command.UserName?.Trim() ?? string.Empty;
        var email = command.Email?.Trim() ?? string.Empty;
        var fullName = command.FullName?.Trim() ?? string.Empty;
        var citizenId = command.CitizenId?.Trim() ?? string.Empty;
        var phone = command.PhoneNumber?.Trim() ?? string.Empty;

        var errors = new Dictionary<string, string>();
        if (userName.Length == 0) errors["userName"] = "REQUIRED";
        else if (userName.Length > 100) errors["userName"] = "TOO_LONG";
        else if (!UserNameFormat.IsMatch(userName)) errors["userName"] = "INVALID_FORMAT";
        if (email.Length == 0) errors["email"] = "REQUIRED";
        else if (email.Length > 254) errors["email"] = "TOO_LONG";
        else if (!IsValidEmail(email)) errors["email"] = "INVALID_FORMAT";
        if (fullName.Length == 0) errors["fullName"] = "REQUIRED";
        else if (fullName.Length > 200) errors["fullName"] = "TOO_LONG";
        if (citizenId.Length == 0) errors["citizenId"] = "REQUIRED";
        else if (!CitizenIdFormat.IsMatch(citizenId)) errors["citizenId"] = "INVALID_FORMAT";
        if (phone.Length == 0) errors["phoneNumber"] = "REQUIRED";
        else if (!PhoneFormat.IsMatch(phone)) errors["phoneNumber"] = "INVALID_FORMAT";
        if (string.IsNullOrEmpty(command.Password)) errors["password"] = "REQUIRED";
        else if (!PasswordPolicy.IsValid(command.Password)) errors["password"] = "WEAK_PASSWORD";
        if (errors.Count > 0) return new(AccountStatus.InvalidInput, null, errors);

        var duplicates = await FindDuplicatesAsync(userName, email, citizenId, phone, cancellationToken);
        if (duplicates.Count > 0) return new(AccountStatus.Duplicate, null, duplicates);

        var now = clock.GetUtcNow();
        var account = new UserAccount
        {
            Id = Guid.NewGuid(), UserName = userName, Email = email, FullName = fullName,
            CitizenId = citizenId, PhoneNumber = phone, PasswordHash = passwords.Hash(command.Password!),
            IsLocked = false, RequiresPasswordChange = true, IsBootstrapAdmin = false, CreatedAtUtc = now
        };
        db.UserAccounts.Add(account);
        db.AuditRecords.Add(NewAudit(actorId, account.Id, "USER_CREATE", now, null, new
        {
            userName, email, fullName, status = "Active", requiresPasswordChange = true
        }, null));

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation
        } violation)
        {
            // A concurrent request took the same identifier between the check and the insert.
            db.ChangeTracker.Clear();
            return new(AccountStatus.Duplicate, null, new Dictionary<string, string>
            {
                [FieldOfConstraint(violation.ConstraintName)] = "DUPLICATE"
            });
        }

        return new(AccountStatus.Success, ToItem(account, [], false));
    }

    public async Task<AccountResult> ResetPasswordAsync(Guid actorId, Guid targetId, string? newPassword,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(newPassword))
            return new(AccountStatus.InvalidInput, new Dictionary<string, string> { ["newPassword"] = "REQUIRED" });
        if (!PasswordPolicy.IsValid(newPassword))
            return new(AccountStatus.InvalidInput,
                new Dictionary<string, string> { ["newPassword"] = "WEAK_PASSWORD" });

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var target = await LockAccountAsync(targetId, cancellationToken);
        var rejected = await CheckTargetAsync(actorId, target, cancellationToken);
        if (rejected is not null) return new(rejected.Value);

        var now = clock.GetUtcNow();
        var before = new { status = target!.IsLocked ? "Locked" : "Active", requiresPasswordChange = target.RequiresPasswordChange };
        target.PasswordHash = passwords.Hash(newPassword);
        target.RequiresPasswordChange = true;
        target.IsLocked = false;
        await RevokeAllSessionsAsync(target.Id, now, cancellationToken);
        db.AuditRecords.Add(NewAudit(actorId, target.Id, "USER_RESET_PASSWORD", now, before,
            new { status = "Active", requiresPasswordChange = true }, null));
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new(AccountStatus.Success);
    }

    public async Task<AccountResult> LockAsync(Guid actorId, Guid targetId, string? reason,
        CancellationToken cancellationToken = default)
    {
        reason = reason?.Trim();
        if (string.IsNullOrEmpty(reason))
            return new(AccountStatus.InvalidInput, new Dictionary<string, string> { ["reason"] = "REQUIRED" });
        if (reason.Length > MaxReasonLength)
            return new(AccountStatus.InvalidInput, new Dictionary<string, string> { ["reason"] = "TOO_LONG" });

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var target = await LockAccountAsync(targetId, cancellationToken);
        var rejected = await CheckTargetAsync(actorId, target, cancellationToken);
        if (rejected is not null) return new(rejected.Value);
        if (target!.IsLocked) return new(AccountStatus.StateConflict);

        var now = clock.GetUtcNow();
        target.IsLocked = true;
        await RevokeAllSessionsAsync(target.Id, now, cancellationToken);
        db.AuditRecords.Add(NewAudit(actorId, target.Id, "USER_LOCK", now,
            new { status = "Active" }, new { status = "Locked" }, reason));
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new(AccountStatus.Success);
    }

    public async Task<AccountResult> UnlockAsync(Guid actorId, Guid targetId, string? reason,
        CancellationToken cancellationToken = default)
    {
        reason = reason?.Trim();
        if (reason is { Length: > MaxReasonLength })
            return new(AccountStatus.InvalidInput, new Dictionary<string, string> { ["reason"] = "TOO_LONG" });

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var target = await LockAccountAsync(targetId, cancellationToken);
        var rejected = await CheckTargetAsync(actorId, target, cancellationToken);
        if (rejected is not null) return new(rejected.Value);
        if (!target!.IsLocked) return new(AccountStatus.StateConflict);

        // Unlocking only allows new sign-ins. Sessions revoked by the lock stay revoked.
        target.IsLocked = false;
        db.AuditRecords.Add(NewAudit(actorId, target.Id, "USER_UNLOCK", clock.GetUtcNow(),
            new { status = "Locked" }, new { status = "Active" }, string.IsNullOrEmpty(reason) ? null : reason));
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new(AccountStatus.Success);
    }

    private Task<UserAccount?> LockAccountAsync(Guid id, CancellationToken cancellationToken) =>
        db.UserAccounts.FromSqlInterpolated($"SELECT * FROM \"UserAccounts\" WHERE \"Id\" = {id} FOR UPDATE")
            .SingleOrDefaultAsync(cancellationToken);

    // Returns null when the target may be managed; otherwise the rejection status.
    private async Task<AccountStatus?> CheckTargetAsync(Guid actorId, UserAccount? target,
        CancellationToken cancellationToken)
    {
        if (target is null) return AccountStatus.NotFound;
        if (target.Id == actorId || target.IsBootstrapAdmin) return AccountStatus.TargetNotAllowed;
        var hasAdminRole = await db.UserRoles.AnyAsync(userRole => userRole.UserAccountId == target.Id &&
            db.Roles.Any(role => role.Id == userRole.RoleId && role.Code == AdminRoleCode), cancellationToken);
        return hasAdminRole ? AccountStatus.TargetNotAllowed : null;
    }

    private Task<int> RevokeAllSessionsAsync(Guid accountId, DateTimeOffset now,
        CancellationToken cancellationToken) =>
        db.AuthSessions.Where(session => session.UserAccountId == accountId && session.RevokedAtUtc == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(session => session.RevokedAtUtc, now),
                cancellationToken);

    private async Task<Dictionary<string, string>> FindDuplicatesAsync(string userName, string email,
        string citizenId, string phone, CancellationToken cancellationToken)
    {
        var existing = await db.UserAccounts.AsNoTracking().Where(account =>
            account.UserName == userName || account.Email == email ||
            account.CitizenId == citizenId || account.PhoneNumber == phone)
            .Select(account => new { account.UserName, account.Email, account.CitizenId, account.PhoneNumber })
            .ToListAsync(cancellationToken);
        var fields = new Dictionary<string, string>();
        foreach (var row in existing)
        {
            if (string.Equals(row.UserName, userName, StringComparison.OrdinalIgnoreCase)) fields["userName"] = "DUPLICATE";
            if (string.Equals(row.Email, email, StringComparison.OrdinalIgnoreCase)) fields["email"] = "DUPLICATE";
            if (row.CitizenId == citizenId) fields["citizenId"] = "DUPLICATE";
            if (row.PhoneNumber == phone) fields["phoneNumber"] = "DUPLICATE";
        }
        return fields;
    }

    private static string FieldOfConstraint(string? constraintName) => constraintName switch
    {
        var name when name?.Contains("UserName", StringComparison.OrdinalIgnoreCase) == true => "userName",
        var name when name?.Contains("Email", StringComparison.OrdinalIgnoreCase) == true => "email",
        var name when name?.Contains("CitizenId", StringComparison.OrdinalIgnoreCase) == true => "citizenId",
        var name when name?.Contains("PhoneNumber", StringComparison.OrdinalIgnoreCase) == true => "phoneNumber",
        _ => "unknown"
    };

    private static AuditRecord NewAudit(Guid actorId, Guid targetId, string action, DateTimeOffset now,
        object? before, object? after, string? reason) => new()
    {
        Id = Guid.NewGuid(), ActorAccountId = actorId, TargetAccountId = targetId,
        TargetType = "Account", TargetId = targetId, Action = action, OccurredAtUtc = now,
        BeforeJson = before is null ? null : JsonSerializer.Serialize(before),
        AfterJson = after is null ? null : JsonSerializer.Serialize(after),
        Reason = reason
    };

    private static UserListItem ToItem(UserAccount account, IReadOnlyList<string> roles, bool isAdmin) => new(
        account.Id, account.UserName, account.Email, account.FullName, account.CitizenId,
        account.PhoneNumber, account.IsLocked ? "Locked" : "Active", account.RequiresPasswordChange,
        isAdmin, roles, account.CreatedAtUtc);

    private static bool IsValidEmail(string value)
    {
        if (value.Count(character => character == '@') != 1 || value.Any(char.IsWhiteSpace)) return false;
        try { return new MailAddress(value).Address == value; }
        catch (FormatException) { return false; }
    }

    private static string EscapeLike(string value) =>
        value.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
}
