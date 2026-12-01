using ErpMinero.Application.Common.Interfaces;
using ErpMinero.Domain.Catalogs;
using ErpMinero.Domain.Companies;
using ErpMinero.Domain.Parties;
using ErpMinero.Domain.Security;
using Microsoft.EntityFrameworkCore;

namespace ErpMinero.Infrastructure.Data.Repositories;

internal sealed class EfCatalogRepository(AppDbContext dbContext) : ICatalogRepository
{
    public Task<DocumentType?> GetDocumentTypeByIdAsync(Guid id, CancellationToken ct = default) =>
        dbContext.DocumentTypes.FirstOrDefaultAsync(x => x.Id == id, ct);

    public Task<DocumentType?> GetDocumentTypeByCodeAsync(string code, CancellationToken ct = default)
    {
        var normalized = code.Trim().ToUpperInvariant();
        return dbContext.DocumentTypes.FirstOrDefaultAsync(x => x.Code == normalized, ct);
    }

    public Task<Currency?> GetCurrencyByIdAsync(Guid id, CancellationToken ct = default) =>
        dbContext.Currencies.FirstOrDefaultAsync(x => x.Id == id, ct);

    public Task<Currency?> GetCurrencyByCodeAsync(string code, CancellationToken ct = default)
    {
        var normalized = code.Trim().ToUpperInvariant();
        return dbContext.Currencies.FirstOrDefaultAsync(x => x.Code == normalized, ct);
    }

    public Task AddCountryAsync(Country country, CancellationToken ct = default) =>
        dbContext.Countries.AddAsync(country, ct).AsTask();

    public Task AddDocumentTypeAsync(DocumentType documentType, CancellationToken ct = default) =>
        dbContext.DocumentTypes.AddAsync(documentType, ct).AsTask();

    public Task AddCurrencyAsync(Currency currency, CancellationToken ct = default) =>
        dbContext.Currencies.AddAsync(currency, ct).AsTask();
}

internal sealed class EfPartyRepository(AppDbContext dbContext) : IPartyRepository
{
    public Task<Party?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        dbContext.Parties
            .Include(x => x.DocumentType)
            .Include(x => x.Phones)
            .FirstOrDefaultAsync(x => x.Id == id, ct);

    public Task<Party?> GetByDocumentWithPhonesAsync(Guid documentTypeId, string documentNumber, CancellationToken ct = default)
    {
        var normalized = documentNumber.Trim();
        return dbContext.Parties
            .Include(x => x.DocumentType)
            .Include(x => x.Phones)
            .FirstOrDefaultAsync(x => x.DocumentTypeId == documentTypeId && x.DocumentNumber == normalized, ct);
    }

    public Task<bool> ExistsByDocumentAsync(
        Guid documentTypeId,
        string documentNumber,
        Guid? excludePartyId = null,
        CancellationToken ct = default)
    {
        var normalized = documentNumber.Trim();
        var query = dbContext.Parties
            .IgnoreQueryFilters()
            .Where(x => x.DocumentTypeId == documentTypeId && x.DocumentNumber == normalized);

        if (excludePartyId.HasValue)
        {
            query = query.Where(x => x.Id != excludePartyId.Value);
        }

        return query.AnyAsync(ct);
    }

    public async Task ReplacePhonesAsync(Party party, IEnumerable<PhoneSpec> specs, CancellationToken ct = default)
    {
        var existing = party.Phones.ToList();
        if (existing.Count > 0)
        {
            dbContext.Phones.RemoveRange(existing);
        }

        party.ReplacePhones(specs);
        if (party.Phones.Count > 0)
        {
            await dbContext.Phones.AddRangeAsync(party.Phones, ct);
        }
    }

    public Task AddAsync(Party party, CancellationToken ct = default) =>
        dbContext.Parties.AddAsync(party, ct).AsTask();
}

internal sealed class EfCompanyRepository(AppDbContext dbContext) : ICompanyRepository
{
    public Task<Company?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        dbContext.Companies.FirstOrDefaultAsync(x => x.Id == id, ct);

    public Task<bool> ExistsAndActiveAsync(Guid id, CancellationToken ct = default) =>
        dbContext.Companies.AnyAsync(x => x.Id == id && x.IsActive, ct);

    public Task AddAsync(Company company, CancellationToken ct = default) =>
        dbContext.Companies.AddAsync(company, ct).AsTask();
}

internal sealed class EfUserRepository(AppDbContext dbContext) : IUserRepository
{
    public Task<bool> AnyUsersExistAsync(CancellationToken ct = default) =>
        dbContext.Users.IgnoreQueryFilters().AnyAsync(ct);

    public Task<bool> EmailExistsAsync(string email, Guid? excludeUserId = null, CancellationToken ct = default)
    {
        var normalized = email.Trim().ToLowerInvariant();
        var query = dbContext.Users.IgnoreQueryFilters().Where(u => u.Email == normalized);
        if (excludeUserId.HasValue)
        {
            query = query.Where(u => u.Id != excludeUserId.Value);
        }

        return query.AnyAsync(ct);
    }

    public Task<User?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        dbContext.Users.FirstOrDefaultAsync(u => u.Id == id, ct);

    public Task<User?> GetByIdWithRolesAsync(Guid id, CancellationToken ct = default) =>
        BuildUserWithAccessGraph()
            .FirstOrDefaultAsync(u => u.Id == id, ct);

    public Task<User?> GetByEmailWithRolesAsync(string email, CancellationToken ct = default)
    {
        var normalized = email.Trim().ToLowerInvariant();
        return BuildUserWithAccessGraph()
            .FirstOrDefaultAsync(u => u.Email == normalized, ct);
    }

    public async Task<IReadOnlyList<User>> ListByCompanyAsync(Guid companyId, string? search = null, CancellationToken ct = default)
    {
        var query = BuildUserWithAccessGraph()
            .AsNoTracking()
            .Where(u => u.CompanyId == companyId);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = $"%{search.Trim()}%";
            query = query.Where(u =>
                EF.Functions.ILike(u.FullName, term) ||
                EF.Functions.ILike(u.Email, term));
        }

        return await query
            .OrderBy(u => u.FullName)
            .ToListAsync(ct);
    }

    public Task AddAsync(User user, CancellationToken ct = default) =>
        dbContext.Users.AddAsync(user, ct).AsTask();

    private IQueryable<User> BuildUserWithAccessGraph() =>
        dbContext.Users
            .Include(u => u.Company)
            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
                    .ThenInclude(r => r!.RolePermissions)
                        .ThenInclude(rp => rp.Permission);
}

internal sealed class EfRoleRepository(AppDbContext dbContext) : IRoleRepository
{
    public Task<Role?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        dbContext.Roles.FirstOrDefaultAsync(r => r.Id == id, ct);

    public Task<Role?> GetByIdWithPermissionsAsync(Guid id, CancellationToken ct = default) =>
        dbContext.Roles
            .Include(r => r.RolePermissions)
                .ThenInclude(rp => rp.Permission)
            .FirstOrDefaultAsync(r => r.Id == id, ct);

    public Task<Role?> GetByCodeAsync(string code, CancellationToken ct = default)
    {
        var normalized = code.Trim().ToUpperInvariant();
        return dbContext.Roles
            .Include(r => r.RolePermissions)
                .ThenInclude(rp => rp.Permission)
            .FirstOrDefaultAsync(r => r.Code == normalized, ct);
    }

    public async Task<IReadOnlyList<Role>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default)
    {
        if (ids.Count == 0)
        {
            return [];
        }

        return await dbContext.Roles
            .Where(r => ids.Contains(r.Id))
            .ToListAsync(ct);
    }

    public Task<bool> CodeExistsAsync(string code, CancellationToken ct = default)
    {
        var normalized = code.Trim().ToUpperInvariant();
        return dbContext.Roles.AnyAsync(r => r.Code == normalized, ct);
    }

    public async Task<IReadOnlyList<Role>> ListWithPermissionsAsync(CancellationToken ct = default) =>
        await dbContext.Roles
            .AsNoTracking()
            .Include(r => r.RolePermissions)
                .ThenInclude(rp => rp.Permission)
            .OrderBy(r => r.Code)
            .ToListAsync(ct);

    public Task AddAsync(Role role, CancellationToken ct = default) =>
        dbContext.Roles.AddAsync(role, ct).AsTask();
}

internal sealed class EfPermissionRepository(AppDbContext dbContext) : IPermissionRepository
{
    public Task<Permission?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        dbContext.Permissions.FirstOrDefaultAsync(p => p.Id == id, ct);

    public Task<Permission?> GetByCodeAsync(string code, CancellationToken ct = default)
    {
        var normalized = code.Trim().ToLowerInvariant();
        return dbContext.Permissions.FirstOrDefaultAsync(p => p.Code == normalized, ct);
    }

    public async Task<IReadOnlyList<Permission>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default)
    {
        if (ids.Count == 0)
        {
            return [];
        }

        return await dbContext.Permissions
            .Where(p => ids.Contains(p.Id))
            .ToListAsync(ct);
    }

    public Task<bool> CodeExistsAsync(string code, CancellationToken ct = default)
    {
        var normalized = code.Trim().ToLowerInvariant();
        return dbContext.Permissions.AnyAsync(p => p.Code == normalized, ct);
    }

    public async Task<IReadOnlyList<Permission>> ListAsync(string? module = null, CancellationToken ct = default)
    {
        var query = dbContext.Permissions.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(module))
        {
            var normalizedModule = module.Trim().ToLowerInvariant();
            query = query.Where(p => p.Module == normalizedModule);
        }

        return await query
            .OrderBy(p => p.Module)
            .ThenBy(p => p.Code)
            .ToListAsync(ct);
    }

    public Task AddAsync(Permission permission, CancellationToken ct = default) =>
        dbContext.Permissions.AddAsync(permission, ct).AsTask();
}

internal sealed class EfRefreshTokenRepository(AppDbContext dbContext) : IRefreshTokenRepository
{
    public Task<RefreshToken?> GetByTokenHashWithUserAsync(string tokenHash, CancellationToken ct = default) =>
        dbContext.RefreshTokens
            .IgnoreQueryFilters()
            .Include(rt => rt.User)
                .ThenInclude(u => u!.Company)
            .Include(rt => rt.User)
                .ThenInclude(u => u!.UserRoles)
                    .ThenInclude(ur => ur.Role)
                        .ThenInclude(r => r!.RolePermissions)
                            .ThenInclude(rp => rp.Permission)
            .FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash, ct);

    public async Task RevokeAllActiveByUserAsync(Guid userId, DateTimeOffset? revokedAt = null, CancellationToken ct = default)
    {
        var timestamp = revokedAt ?? DateTimeOffset.UtcNow;
        var activeTokens = await dbContext.RefreshTokens
            .IgnoreQueryFilters()
            .Where(rt => rt.UserId == userId && rt.RevokedAt == null && rt.ExpiresAt > timestamp)
            .ToListAsync(ct);

        foreach (var token in activeTokens)
        {
            token.Revoke(revokedAt: timestamp);
        }
    }

    public Task AddAsync(RefreshToken refreshToken, CancellationToken ct = default) =>
        dbContext.RefreshTokens.AddAsync(refreshToken, ct).AsTask();
}
