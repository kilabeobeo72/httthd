namespace HTTTHD.Api.Identity.Accounts;

public sealed record UserListQuery(int Page = 1, int PageSize = 20, string? Search = null,
    string? Status = null, string? RoleCode = null);

public sealed record UserListItem(
    Guid Id,
    string UserName,
    string Email,
    string FullName,
    string CitizenId,
    string PhoneNumber,
    string Status,
    bool RequiresPasswordChange,
    bool IsAdmin,
    IReadOnlyList<string> Roles,
    DateTimeOffset CreatedAtUtc);

public sealed record UserPage(IReadOnlyList<UserListItem> Items, int Page, int PageSize, int TotalCount);

public sealed record CreateUserCommand(string? UserName, string? Email, string? FullName,
    string? CitizenId, string? PhoneNumber, string? Password);

public enum AccountStatus { Success, InvalidInput, Duplicate, NotFound, TargetNotAllowed, StateConflict }

public sealed record AccountResult(AccountStatus Status, IReadOnlyDictionary<string, string>? Fields = null);

public sealed record AccountResult<T>(AccountStatus Status, T? Value = default,
    IReadOnlyDictionary<string, string>? Fields = null);
