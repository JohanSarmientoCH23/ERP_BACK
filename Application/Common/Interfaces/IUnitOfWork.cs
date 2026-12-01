using ErpMinero.Domain.Catalogs;
using ErpMinero.Domain.Companies;
using ErpMinero.Domain.Operations;
using ErpMinero.Domain.Parties;
using ErpMinero.Domain.Pricing;
using ErpMinero.Domain.Security;
using ErpMinero.Domain.Suppliers;

namespace ErpMinero.Application.Common.Interfaces;

public interface ICatalogRepository
{
    Task<DocumentType?> GetDocumentTypeByIdAsync(Guid id, CancellationToken ct = default);
    Task<DocumentType?> GetDocumentTypeByCodeAsync(string code, CancellationToken ct = default);
    Task<Currency?> GetCurrencyByIdAsync(Guid id, CancellationToken ct = default);
    Task<Currency?> GetCurrencyByCodeAsync(string code, CancellationToken ct = default);
    Task AddCountryAsync(Country country, CancellationToken ct = default);
    Task AddDocumentTypeAsync(DocumentType documentType, CancellationToken ct = default);
    Task AddCurrencyAsync(Currency currency, CancellationToken ct = default);
}

public interface IPartyRepository
{
    Task<Party?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<Party?> GetByDocumentWithPhonesAsync(Guid documentTypeId, string documentNumber, CancellationToken ct = default);
    Task<bool> ExistsByDocumentAsync(Guid documentTypeId, string documentNumber, Guid? excludePartyId = null, CancellationToken ct = default);
    Task ReplacePhonesAsync(Party party, IEnumerable<PhoneSpec> specs, CancellationToken ct = default);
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

public interface ISupplierRepository
{
    Task<Supplier?> GetByIdWithPartyAsync(Guid id, CancellationToken ct = default);
    Task<bool> ExistsByCompanyAndPartyAsync(Guid companyId, Guid partyId, CancellationToken ct = default);
    Task<IReadOnlyList<Supplier>> ListByCompanyAsync(
        Guid companyId,
        string? search = null,
        bool? isActive = null,
        RiskLevel? riskLevel = null,
        CancellationToken ct = default);
    Task AddAsync(Supplier supplier, CancellationToken ct = default);
}

public interface IGoldPriceRepository
{
    Task<GoldPrice?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<GoldPrice?> GetLatestEffectiveAsync(Guid companyId, DateTimeOffset? asOf = null, CancellationToken ct = default);
    Task<IReadOnlyList<GoldPrice>> ListByCompanyAsync(Guid companyId, int limit = 50, CancellationToken ct = default);
    Task AddAsync(GoldPrice goldPrice, CancellationToken ct = default);
}

public interface IDeliveryRepository
{
    Task<Delivery?> GetByIdWithDetailsAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<Delivery>> ListByCompanyAsync(
        Guid companyId,
        Guid? supplierId = null,
        DeliveryStatus? status = null,
        DeliveryMethod? method = null,
        DateTimeOffset? fromDate = null,
        DateTimeOffset? toDate = null,
        CancellationToken ct = default);
    Task AddAsync(Delivery delivery, CancellationToken ct = default);
    Task AddXrfReadingAsync(XrfReading reading, CancellationToken ct = default);
}

public interface IPurchaseClosureRepository
{
    Task<PurchaseClosure?> GetByIdWithDetailsAsync(Guid id, CancellationToken ct = default);
    Task<bool> ExistsForDeliveryAsync(Guid deliveryId, CancellationToken ct = default);
    Task<IReadOnlyList<PurchaseClosure>> ListByCompanyAsync(
        Guid companyId,
        PurchaseClosureStatus? status = null,
        Guid? supplierId = null,
        Guid? deliveryId = null,
        CancellationToken ct = default);
    Task AddAsync(PurchaseClosure closure, CancellationToken ct = default);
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
    ISupplierRepository Suppliers { get; }
    IGoldPriceRepository GoldPrices { get; }
    IDeliveryRepository Deliveries { get; }
    IPurchaseClosureRepository PurchaseClosures { get; }

    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
