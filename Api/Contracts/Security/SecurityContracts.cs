namespace ErpMinero.Api.Contracts.Security;

// Auth Requests & Responses
public sealed record BootstrapAdminRequest(
    string CompanyNit,
    string CompanyLegalName,
    string? CompanyTradeName,
    string BaseCurrencyCode,
    string AdminEmail,
    string AdminPassword,
    string AdminFullName);

public sealed record LoginRequest(string Email, string Password);

public sealed record RefreshTokenRequest(string RefreshToken);

public sealed record LogoutRequest(string? RefreshToken, bool RevokeAllSessions = false);

public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);

public sealed record AuthTokensResponse(
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAt,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpiresAt,
    CurrentUserResponse User);

public sealed record CurrentUserResponse(
    Guid Id,
    Guid CompanyId,
    string Email,
    string FullName,
    bool IsActive,
    IReadOnlyList<string> Roles,
    IReadOnlyList<string> Permissions);

// Users Requests & Responses
public sealed record CreateUserRequest(
    Guid? CompanyId,
    string Email,
    string Password,
    string FullName,
    IReadOnlyCollection<Guid>? RoleIds);

public sealed record UpdateUserRequest(
    string FullName,
    string Email,
    bool IsActive);

public sealed record AssignUserRolesRequest(IReadOnlyCollection<Guid> RoleIds);

public sealed record RoleSummaryResponse(
    Guid Id,
    string Code,
    string Name,
    string? Description);

public sealed record UserDetailResponse(
    Guid Id,
    Guid CompanyId,
    string Email,
    string FullName,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    IReadOnlyList<RoleSummaryResponse> Roles,
    IReadOnlyList<string> Permissions);

// Roles & Permissions Requests & Responses
public sealed record CreateRoleRequest(
    string Code,
    string Name,
    string? Description,
    IReadOnlyCollection<Guid>? PermissionIds);

public sealed record UpdateRoleRequest(
    string Name,
    string? Description);

public sealed record AssignRolePermissionsRequest(IReadOnlyCollection<Guid> PermissionIds);

public sealed record CreatePermissionRequest(
    string Code,
    string Module,
    string? Description);

public sealed record PermissionResponse(
    Guid Id,
    string Code,
    string Module,
    string? Description);

public sealed record RoleDetailResponse(
    Guid Id,
    string Code,
    string Name,
    string? Description,
    IReadOnlyList<PermissionResponse> Permissions);
