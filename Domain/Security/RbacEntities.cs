using ErpMinero.Domain.Common;

namespace ErpMinero.Domain.Security;

public sealed class Role : Entity
{
    private readonly List<RolePermission> _rolePermissions = [];
    private readonly List<UserRole> _userRoles = [];

    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }

    public IReadOnlyCollection<RolePermission> RolePermissions => _rolePermissions.AsReadOnly();
    public IReadOnlyCollection<UserRole> UserRoles => _userRoles.AsReadOnly();

    private Role()
    {
    }

    private Role(Guid id, string code, string name, string? description)
        : base(id)
    {
        SetCode(code);
        SetDetails(name, description);
    }

    public static Role Create(string code, string name, string? description = null, Guid? id = null)
    {
        return new Role(id ?? Guid.NewGuid(), code, name, description);
    }

    public void Update(string name, string? description)
    {
        SetDetails(name, description);
    }

    public void AssignPermission(Guid permissionId)
    {
        if (permissionId == Guid.Empty)
        {
            throw DomainException.Validation("role.invalid_permission_id", "PermissionId cannot be empty.");
        }

        if (_rolePermissions.Any(rp => rp.PermissionId == permissionId))
        {
            return;
        }

        _rolePermissions.Add(RolePermission.Create(Id, permissionId));
    }

    public void RemovePermission(Guid permissionId)
    {
        var existing = _rolePermissions.FirstOrDefault(rp => rp.PermissionId == permissionId);
        if (existing is not null)
        {
            _rolePermissions.Remove(existing);
        }
    }

    public void SetPermissions(IEnumerable<Guid> permissionIds)
    {
        var targetIds = permissionIds.Distinct().ToHashSet();
        if (targetIds.Contains(Guid.Empty))
        {
            throw DomainException.Validation("role.invalid_permission_id", "PermissionId cannot be empty.");
        }

        _rolePermissions.RemoveAll(rp => !targetIds.Contains(rp.PermissionId));
        foreach (var permissionId in targetIds)
        {
            AssignPermission(permissionId);
        }
    }

    private void SetCode(string code)
    {
        if (string.IsNullOrWhiteSpace(code) || code.Trim().Length > 50)
        {
            throw DomainException.Validation("role.invalid_code", "Role code is required and cannot exceed 50 characters.");
        }

        Code = code.Trim().ToUpperInvariant();
    }

    private void SetDetails(string name, string? description)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 100)
        {
            throw DomainException.Validation("role.invalid_name", "Role name is required and cannot exceed 100 characters.");
        }

        Name = name.Trim();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
    }
}

public sealed class Permission : Entity
{
    private readonly List<RolePermission> _rolePermissions = [];

    public string Code { get; private set; } = string.Empty;
    public string Module { get; private set; } = string.Empty;
    public string? Description { get; private set; }

    public IReadOnlyCollection<RolePermission> RolePermissions => _rolePermissions.AsReadOnly();

    private Permission()
    {
    }

    private Permission(Guid id, string code, string module, string? description)
        : base(id)
    {
        if (string.IsNullOrWhiteSpace(code) || code.Trim().Length > 100)
        {
            throw DomainException.Validation("permission.invalid_code", "Permission code is required and cannot exceed 100 characters.");
        }

        Code = code.Trim().ToLowerInvariant();
        SetDetails(module, description);
    }

    public static Permission Create(string code, string module, string? description = null, Guid? id = null)
    {
        return new Permission(id ?? Guid.NewGuid(), code, module, description);
    }

    public void Update(string module, string? description)
    {
        SetDetails(module, description);
    }

    private void SetDetails(string module, string? description)
    {
        if (string.IsNullOrWhiteSpace(module) || module.Trim().Length > 50)
        {
            throw DomainException.Validation("permission.invalid_module", "Permission module is required and cannot exceed 50 characters.");
        }

        Module = module.Trim().ToLowerInvariant();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
    }
}

public sealed class RolePermission
{
    public Guid RoleId { get; private set; }
    public Guid PermissionId { get; private set; }

    public Role? Role { get; private set; }
    public Permission? Permission { get; private set; }

    private RolePermission()
    {
    }

    private RolePermission(Guid roleId, Guid permissionId)
    {
        if (roleId == Guid.Empty)
        {
            throw DomainException.Validation("role_permission.role_required", "RoleId is required.");
        }

        if (permissionId == Guid.Empty)
        {
            throw DomainException.Validation("role_permission.permission_required", "PermissionId is required.");
        }

        RoleId = roleId;
        PermissionId = permissionId;
    }

    public static RolePermission Create(Guid roleId, Guid permissionId) =>
        new(roleId, permissionId);
}

public sealed class UserRole
{
    public Guid UserId { get; private set; }
    public Guid RoleId { get; private set; }
    public DateTimeOffset AssignedAt { get; private set; }

    public User? User { get; private set; }
    public Role? Role { get; private set; }

    private UserRole()
    {
    }

    private UserRole(Guid userId, Guid roleId, DateTimeOffset? assignedAt = null)
    {
        if (userId == Guid.Empty)
        {
            throw DomainException.Validation("user_role.user_required", "UserId is required.");
        }

        if (roleId == Guid.Empty)
        {
            throw DomainException.Validation("user_role.role_required", "RoleId is required.");
        }

        UserId = userId;
        RoleId = roleId;
        AssignedAt = assignedAt ?? DateTimeOffset.UtcNow;
    }

    public static UserRole Create(Guid userId, Guid roleId, DateTimeOffset? assignedAt = null) =>
        new(userId, roleId, assignedAt);
}
