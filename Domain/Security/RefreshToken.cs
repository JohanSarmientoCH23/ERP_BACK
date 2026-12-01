using ErpMinero.Domain.Common;

namespace ErpMinero.Domain.Security;

public sealed class RefreshToken : Entity
{
    public Guid UserId { get; private set; }
    public string TokenHash { get; private set; } = string.Empty;
    public DateTimeOffset ExpiresAt { get; private set; }
    public DateTimeOffset? RevokedAt { get; private set; }
    public Guid? ReplacedByTokenId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public User? User { get; private set; }
    public RefreshToken? ReplacedByToken { get; private set; }

    public bool IsRevoked => RevokedAt.HasValue;
    public bool IsExpired(DateTimeOffset? now = null) => (now ?? DateTimeOffset.UtcNow) >= ExpiresAt;
    public bool IsActive(DateTimeOffset? now = null) => !IsRevoked && !IsExpired(now);

    private RefreshToken()
    {
    }

    private RefreshToken(
        Guid id,
        Guid userId,
        string tokenHash,
        DateTimeOffset expiresAt,
        DateTimeOffset? createdAt = null)
        : base(id)
    {
        if (userId == Guid.Empty)
        {
            throw DomainException.Validation("refresh_token.user_required", "UserId is required.");
        }

        if (string.IsNullOrWhiteSpace(tokenHash))
        {
            throw DomainException.Validation("refresh_token.hash_required", "Token hash is required.");
        }

        var now = createdAt ?? DateTimeOffset.UtcNow;
        if (expiresAt <= now)
        {
            throw DomainException.Validation("refresh_token.invalid_expiration", "ExpiresAt must be in the future.");
        }

        UserId = userId;
        TokenHash = tokenHash;
        ExpiresAt = expiresAt;
        CreatedAt = now;
    }

    public static RefreshToken Create(
        Guid userId,
        string tokenHash,
        DateTimeOffset expiresAt,
        Guid? id = null,
        DateTimeOffset? createdAt = null)
    {
        return new RefreshToken(
            id ?? Guid.NewGuid(),
            userId,
            tokenHash,
            expiresAt,
            createdAt);
    }

    public void Revoke(Guid? replacedByTokenId = null, DateTimeOffset? revokedAt = null)
    {
        if (RevokedAt.HasValue)
        {
            return;
        }

        RevokedAt = revokedAt ?? DateTimeOffset.UtcNow;
        ReplacedByTokenId = replacedByTokenId;
    }
}
