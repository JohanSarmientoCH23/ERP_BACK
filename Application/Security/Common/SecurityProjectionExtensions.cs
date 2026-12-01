using ErpMinero.Application.Common.Interfaces;
using ErpMinero.Domain.Security;

namespace ErpMinero.Application.Security.Common;

internal static class SecurityProjectionExtensions
{
    public static (IReadOnlyList<string> Roles, IReadOnlyList<string> Permissions) ExtractAccessProfile(this User user)
    {
        var roles = user.UserRoles
            .Where(ur => ur.Role is not null)
            .Select(ur => ur.Role!.Code)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(code => code)
            .ToList();

        var permissions = user.UserRoles
            .Where(ur => ur.Role is not null)
            .SelectMany(ur => ur.Role!.RolePermissions)
            .Where(rp => rp.Permission is not null)
            .Select(rp => rp.Permission!.Code)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(code => code)
            .ToList();

        return (roles, permissions);
    }

    public static TokenUserContext ToTokenContext(this User user)
    {
        var (roles, permissions) = user.ExtractAccessProfile();
        return new TokenUserContext(
            user.Id,
            user.CompanyId,
            user.Email,
            user.FullName,
            roles,
            permissions);
    }

    public static CurrentUserResult ToCurrentUserResult(this User user)
    {
        var (roles, permissions) = user.ExtractAccessProfile();
        return new CurrentUserResult(
            user.Id,
            user.CompanyId,
            user.Email,
            user.FullName,
            user.IsActive,
            roles,
            permissions);
    }

    public static UserDetailResult ToDetailResult(this User user)
    {
        var roles = user.UserRoles
            .Where(ur => ur.Role is not null)
            .Select(ur => new RoleSummaryResult(
                ur.Role!.Id,
                ur.Role.Code,
                ur.Role.Name,
                ur.Role.Description))
            .OrderBy(r => r.Code)
            .ToList();

        var permissions = user.UserRoles
            .Where(ur => ur.Role is not null)
            .SelectMany(ur => ur.Role!.RolePermissions)
            .Where(rp => rp.Permission is not null)
            .Select(rp => rp.Permission!.Code)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(code => code)
            .ToList();

        return new UserDetailResult(
            user.Id,
            user.CompanyId,
            user.Email,
            user.FullName,
            user.IsActive,
            user.CreatedAt,
            user.UpdatedAt,
            roles,
            permissions);
    }

    public static RoleDetailResult ToDetailResult(this Role role)
    {
        var permissions = role.RolePermissions
            .Where(rp => rp.Permission is not null)
            .Select(rp => new PermissionResult(
                rp.Permission!.Id,
                rp.Permission.Code,
                rp.Permission.Module,
                rp.Permission.Description))
            .OrderBy(p => p.Module)
            .ThenBy(p => p.Code)
            .ToList();

        return new RoleDetailResult(
            role.Id,
            role.Code,
            role.Name,
            role.Description,
            permissions);
    }
}
