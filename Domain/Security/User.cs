using ErpMinero.Domain.Common;
using ErpMinero.Domain.Common.ValueObjects;
using ErpMinero.Domain.Companies;

namespace ErpMinero.Domain.Security;

public sealed class User : AuditableEntity
{
    private readonly List<UserRole> _userRoles = [];
    private readonly List<RefreshToken> _refreshTokens = [];

    public Guid CompanyId { get; private set; }
    public string Email { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public string FullName { get; private set; } = string.Empty;
    public bool IsActive { get; private set; }

    public Company? Company { get; private set; }
    public IReadOnlyCollection<UserRole> UserRoles => _userRoles.AsReadOnly();
    public IReadOnlyCollection<RefreshToken> RefreshTokens => _refreshTokens.AsReadOnly();

    private User()
    {
    }

    private User(
        Guid id,
        Guid companyId,
        string email,
        string passwordHash,
        string fullName,
        bool isActive,
        DateTimeOffset? now = null)
        : base(id, now)
    {
        if (companyId == Guid.Empty)
        {
            throw DomainException.Validation("user.company_required", "CompanyId is required.");
        }

        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            throw DomainException.Validation("user.password_hash_required", "Password hash is required.");
        }

        CompanyId = companyId;
        Email = EmailAddress.Create(email).Value;
        PasswordHash = passwordHash;
        SetFullName(fullName);
        IsActive = isActive;
    }

    public static User Create(
        Guid companyId,
        string email,
        string passwordHash,
        string fullName,
        bool isActive = true,
        Guid? id = null,
        DateTimeOffset? now = null)
    {
        return new User(
            id ?? Guid.NewGuid(),
            companyId,
            email,
            passwordHash,
            fullName,
            isActive,
            now);
    }

    public void UpdateProfile(string fullName, string email, DateTimeOffset? now = null)
    {
        SetFullName(fullName);
        Email = EmailAddress.Create(email).Value;
        Touch(now);
    }

    public void ChangePasswordHash(string passwordHash, DateTimeOffset? now = null)
    {
        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            throw DomainException.Validation("user.password_hash_required", "Password hash is required.");
        }

        PasswordHash = passwordHash;
        Touch(now);
    }

    public void Activate(DateTimeOffset? now = null)
    {
        IsActive = true;
        Touch(now);
    }

    public void Deactivate(DateTimeOffset? now = null)
    {
        IsActive = false;
        Touch(now);
    }

    public override void SoftDelete(DateTimeOffset? now = null)
    {
        IsActive = false;
        base.SoftDelete(now);
    }

    public void AssignRole(Guid roleId, DateTimeOffset? assignedAt = null)
    {
        if (roleId == Guid.Empty)
        {
            throw DomainException.Validation("user.invalid_role_id", "RoleId cannot be empty.");
        }

        if (_userRoles.Any(ur => ur.RoleId == roleId))
        {
            return;
        }

        _userRoles.Add(UserRole.Create(Id, roleId, assignedAt));
    }

    public void RemoveRole(Guid roleId)
    {
        var existing = _userRoles.FirstOrDefault(ur => ur.RoleId == roleId);
        if (existing is not null)
        {
            _userRoles.Remove(existing);
        }
    }

    public void SetRoles(IEnumerable<Guid> roleIds, DateTimeOffset? assignedAt = null)
    {
        var targetIds = roleIds.Distinct().ToHashSet();
        if (targetIds.Contains(Guid.Empty))
        {
            throw DomainException.Validation("user.invalid_role_id", "RoleId cannot be empty.");
        }

        _userRoles.RemoveAll(ur => !targetIds.Contains(ur.RoleId));
        foreach (var roleId in targetIds)
        {
            AssignRole(roleId, assignedAt);
        }
    }

    private void SetFullName(string fullName)
    {
        if (string.IsNullOrWhiteSpace(fullName) || fullName.Trim().Length > 150)
        {
            throw DomainException.Validation("user.invalid_full_name", "Full name is required and cannot exceed 150 characters.");
        }

        FullName = fullName.Trim();
    }
}
