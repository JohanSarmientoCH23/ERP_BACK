using ErpMinero.Application.Common.Interfaces;
using ErpMinero.Domain.Common;
using ErpMinero.Domain.Security;

namespace ErpMinero.Application.Common;

internal static class TenantGuard
{
    public static Guid RequireCompanyId(ICurrentUser currentUser, Guid? requestedCompanyId = null)
    {
        if (currentUser.CompanyId is null)
        {
            throw DomainException.Unauthorized("auth.unauthenticated", "Authentication is required.");
        }

        if (requestedCompanyId.HasValue && requestedCompanyId.Value != currentUser.CompanyId.Value)
        {
            if (!currentUser.IsInRole(SystemRoles.SuperAdmin))
            {
                throw DomainException.Forbidden("tenant.cross_company_forbidden", "Cannot access resources from another company.");
            }

            return requestedCompanyId.Value;
        }

        return currentUser.CompanyId.Value;
    }

    public static Guid RequireUserId(ICurrentUser currentUser)
    {
        if (currentUser.UserId is null)
        {
            throw DomainException.Unauthorized("auth.unauthenticated", "Authentication is required.");
        }

        return currentUser.UserId.Value;
    }

    public static void EnsureSameCompany(ICurrentUser currentUser, Guid resourceCompanyId)
    {
        if (currentUser.CompanyId is null)
        {
            throw DomainException.Unauthorized("auth.unauthenticated", "Authentication is required.");
        }

        if (currentUser.CompanyId.Value != resourceCompanyId && !currentUser.IsInRole(SystemRoles.SuperAdmin))
        {
            throw DomainException.Forbidden("tenant.cross_company_forbidden", "Cannot access resources from another company.");
        }
    }
}
