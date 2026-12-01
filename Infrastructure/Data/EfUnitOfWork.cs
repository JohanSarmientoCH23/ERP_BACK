using ErpMinero.Application.Common.Interfaces;
using ErpMinero.Infrastructure.Data.Repositories;

namespace ErpMinero.Infrastructure.Data;

public sealed class EfUnitOfWork(AppDbContext dbContext) : IUnitOfWork
{
    private ICatalogRepository? _catalogs;
    private IPartyRepository? _parties;
    private ICompanyRepository? _companies;
    private IUserRepository? _users;
    private IRoleRepository? _roles;
    private IPermissionRepository? _permissions;
    private IRefreshTokenRepository? _refreshTokens;
    private ISupplierRepository? _suppliers;
    private IGoldPriceRepository? _goldPrices;
    private IDeliveryRepository? _deliveries;
    private IPurchaseClosureRepository? _purchaseClosures;

    public ICatalogRepository Catalogs => _catalogs ??= new EfCatalogRepository(dbContext);
    public IPartyRepository Parties => _parties ??= new EfPartyRepository(dbContext);
    public ICompanyRepository Companies => _companies ??= new EfCompanyRepository(dbContext);
    public IUserRepository Users => _users ??= new EfUserRepository(dbContext);
    public IRoleRepository Roles => _roles ??= new EfRoleRepository(dbContext);
    public IPermissionRepository Permissions => _permissions ??= new EfPermissionRepository(dbContext);
    public IRefreshTokenRepository RefreshTokens => _refreshTokens ??= new EfRefreshTokenRepository(dbContext);
    public ISupplierRepository Suppliers => _suppliers ??= new EfSupplierRepository(dbContext);
    public IGoldPriceRepository GoldPrices => _goldPrices ??= new EfGoldPriceRepository(dbContext);
    public IDeliveryRepository Deliveries => _deliveries ??= new EfDeliveryRepository(dbContext);
    public IPurchaseClosureRepository PurchaseClosures => _purchaseClosures ??= new EfPurchaseClosureRepository(dbContext);

    public Task<int> SaveChangesAsync(CancellationToken ct = default) =>
        dbContext.SaveChangesAsync(ct);
}
