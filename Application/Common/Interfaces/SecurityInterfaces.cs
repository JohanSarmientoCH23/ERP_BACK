namespace ErpMinero.Application.Common.Interfaces;

public sealed record TokenUserContext(
    Guid UserId,
    Guid CompanyId,
    string Email,
    string FullName,
    IReadOnlyCollection<string> Roles,
    IReadOnlyCollection<string> Permissions);

public sealed record GeneratedAccessToken(string AccessToken, DateTimeOffset ExpiresAt);

public sealed record GeneratedRefreshToken(string RawToken, string TokenHash, DateTimeOffset ExpiresAt);

public interface ITokenService
{
    GeneratedAccessToken GenerateAccessToken(TokenUserContext user);
    GeneratedRefreshToken GenerateRefreshToken();
    string HashRefreshToken(string rawToken);
}

public interface IPasswordHasher
{
    string HashPassword(string password);
    bool VerifyPassword(string password, string passwordHash);
}

public interface ICurrentUser
{
    bool IsAuthenticated { get; }
    Guid? UserId { get; }
    Guid? CompanyId { get; }
    string? Email { get; }
    IReadOnlyCollection<string> Roles { get; }
    IReadOnlyCollection<string> Permissions { get; }
    bool IsInRole(string roleCode);
    bool HasPermission(string permissionCode);
}
