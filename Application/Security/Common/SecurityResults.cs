namespace ErpMinero.Application.Security.Common;

public sealed record AuthTokensResult(
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAt,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpiresAt,
    CurrentUserResult User);

public sealed record CurrentUserResult(
    Guid Id,
    Guid CompanyId,
    string Email,
    string FullName,
    bool IsActive,
    IReadOnlyList<string> Roles,
    IReadOnlyList<string> Permissions);

public sealed record RoleSummaryResult(
    Guid Id,
    string Code,
    string Name,
    string? Description);

public sealed record PermissionResult(
    Guid Id,
    string Code,
    string Module,
    string? Description);

public sealed record RoleDetailResult(
    Guid Id,
    string Code,
    string Name,
    string? Description,
    IReadOnlyList<PermissionResult> Permissions);

public sealed record UserDetailResult(
    Guid Id,
    Guid CompanyId,
    string Email,
    string FullName,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    IReadOnlyList<RoleSummaryResult> Roles,
    IReadOnlyList<string> Permissions);
