using ErpMinero.Domain.Catalogs;
using ErpMinero.Domain.Companies;
using ErpMinero.Domain.Parties;
using ErpMinero.Domain.Security;

namespace ErpMinero.Application.Common.Interfaces;

public interface ICatalogRepository
{
    Task<DocumentType?> GetDocumentTypeByCodeAsync(string code, CancellationToken ct = default);
    Task<Currency?> GetCurrencyByCodeAsync(string code, CancellationToken ct = default);
    Task AddCountryAsync(Country country, CancellationToken ct = default);
    Task AddDocumentTypeAsync(DocumentType documentType, CancellationToken ct = default);
    Task AddCurrencyAsync(Currency currency, CancellationToken ct = default);
}

public interface IPartyRepository
{
    Task<Party?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<bool> ExistsByDocumentAsync(Guid documentTypeId, string documentNumber, CancellationToken ct = default);
    Task AddAsync(Party party, CancellationToken ct = default);
}

public interface ICompanyRepository
{
    Task<Company?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<bool> ExistsAndActiveAsync(Guid id, CancellationToken ct = default);
    Task AddAsync(Company company, CancellationToken ct = default);
}

public interface IUserRepository
{
    Task<bool> AnyUsersExistAsync(CancellationToken ct = default);
    Task<bool> EmailExistsAsync(string email, Guid? excludeUserId = null, CancellationToken ct = default);
    Task<User?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<User?> GetByIdWithRolesAsync(Guid id, CancellationToken ct = default);
    Task<User?> GetByEmailWithRolesAsync(string email, CancellationToken ct = default);
    Task<IReadOnlyList<User>> ListByCompanyAsync(Guid companyId, string? search = null, CancellationToken ct = default);
    Task AddAsync(User user, CancellationToken ct = default);
}

public interface IRoleRepository
{
    Task<Role?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<Role?> GetByIdWithPermissionsAsync(Guid id, CancellationToken ct = default);
    Task<Role?> GetByCodeAsync(string code, CancellationToken ct = default);
    Task<IReadOnlyList<Role>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default);
    Task<bool> CodeExistsAsync(string code, CancellationToken ct = default);
    Task<IReadOnlyList<Role>> ListWithPermissionsAsync(CancellationToken ct = default);
    Task AddAsync(Role role, CancellationToken ct = default);
}

public interface IPermissionRepository
{
    Task<Permission?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<Permission?> GetByCodeAsync(string code, CancellationToken ct = default);
    Task<IReadOnlyList<Permission>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default);
    Task<bool> CodeExistsAsync(string code, CancellationToken ct = default);
    Task<IReadOnlyList<Permission>> ListAsync(string? module = null, CancellationToken ct = default);
    Task AddAsync(Permission permission, CancellationToken ct = default);
}

public interface IRefreshTokenRepository
{
    Task<RefreshToken?> GetByTokenHashWithUserAsync(string tokenHash, CancellationToken ct = default);
    Task RevokeAllActiveByUserAsync(Guid userId, DateTimeOffset? revokedAt = null, CancellationToken ct = default);
    Task AddAsync(RefreshToken refreshToken, CancellationToken ct = default);
}

public interface IUnitOfWork
{
    ICatalogRepository Catalogs { get; }
    IPartyRepository Parties { get; }
    ICompanyRepository Companies { get; }
    IUserRepository Users { get; }
    IRoleRepository Roles { get; }
    IPermissionRepository Permissions { get; }
    IRefreshTokenRepository RefreshTokens { get; }

    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
