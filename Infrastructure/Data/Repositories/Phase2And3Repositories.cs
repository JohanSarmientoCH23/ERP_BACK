using ErpMinero.Application.Common.Interfaces;
using ErpMinero.Domain.Operations;
using ErpMinero.Domain.Pricing;
using ErpMinero.Domain.Suppliers;
using Microsoft.EntityFrameworkCore;

namespace ErpMinero.Infrastructure.Data.Repositories;

internal sealed class EfSupplierRepository(AppDbContext dbContext) : ISupplierRepository
{
    public Task<Supplier?> GetByIdWithPartyAsync(Guid id, CancellationToken ct = default) =>
        BuildSupplierWithPartyQuery()
            .FirstOrDefaultAsync(s => s.Id == id, ct);

    public Task<bool> ExistsByCompanyAndPartyAsync(Guid companyId, Guid partyId, CancellationToken ct = default) =>
        dbContext.Suppliers
            .IgnoreQueryFilters()
            .AnyAsync(s => s.CompanyId == companyId && s.PartyId == partyId && s.DeletedAt == null, ct);

    public async Task<IReadOnlyList<Supplier>> ListByCompanyAsync(
        Guid companyId,
        string? search = null,
        bool? isActive = null,
        RiskLevel? riskLevel = null,
        CancellationToken ct = default)
    {
        var query = BuildSupplierWithPartyQuery()
            .AsNoTracking()
            .Where(s => s.CompanyId == companyId);

        if (isActive.HasValue)
        {
            query = query.Where(s => s.IsActive == isActive.Value);
        }

        if (riskLevel.HasValue)
        {
            query = query.Where(s => s.RiskLevel == riskLevel.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = $"%{search.Trim()}%";
            query = query.Where(s =>
                EF.Functions.ILike(s.Party!.LegalName, term) ||
                EF.Functions.ILike(s.Party.DocumentNumber, term) ||
                (s.Party.TradeName != null && EF.Functions.ILike(s.Party.TradeName, term)));
        }

        return await query
            .OrderBy(s => s.Party!.LegalName)
            .ToListAsync(ct);
    }

    public Task AddAsync(Supplier supplier, CancellationToken ct = default) =>
        dbContext.Suppliers.AddAsync(supplier, ct).AsTask();

    private IQueryable<Supplier> BuildSupplierWithPartyQuery() =>
        dbContext.Suppliers
            .Include(s => s.Party)
                .ThenInclude(p => p!.DocumentType)
            .Include(s => s.Party)
                .ThenInclude(p => p!.Phones);
}

internal sealed class EfGoldPriceRepository(AppDbContext dbContext) : IGoldPriceRepository
{
    public Task<GoldPrice?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        dbContext.GoldPrices.FirstOrDefaultAsync(p => p.Id == id, ct);

    public Task<GoldPrice?> GetLatestEffectiveAsync(
        Guid companyId,
        DateTimeOffset? asOf = null,
        CancellationToken ct = default)
    {
        var cutoff = asOf ?? DateTimeOffset.UtcNow;
        return dbContext.GoldPrices
            .Where(p => p.CompanyId == companyId && p.EffectiveAt <= cutoff)
            .OrderByDescending(p => p.EffectiveAt)
            .FirstOrDefaultAsync(ct);
    }

    public async Task<IReadOnlyList<GoldPrice>> ListByCompanyAsync(
        Guid companyId,
        int limit = 50,
        CancellationToken ct = default) =>
        await dbContext.GoldPrices
            .AsNoTracking()
            .Where(p => p.CompanyId == companyId)
            .OrderByDescending(p => p.EffectiveAt)
            .Take(limit)
            .ToListAsync(ct);

    public Task AddAsync(GoldPrice goldPrice, CancellationToken ct = default) =>
        dbContext.GoldPrices.AddAsync(goldPrice, ct).AsTask();
}

internal sealed class EfDeliveryRepository(AppDbContext dbContext) : IDeliveryRepository
{
    public Task<Delivery?> GetByIdWithDetailsAsync(Guid id, CancellationToken ct = default) =>
        BuildDeliveryWithDetailsQuery()
            .FirstOrDefaultAsync(d => d.Id == id, ct);

    public async Task<IReadOnlyList<Delivery>> ListByCompanyAsync(
        Guid companyId,
        Guid? supplierId = null,
        DeliveryStatus? status = null,
        DeliveryMethod? method = null,
        DateTimeOffset? fromDate = null,
        DateTimeOffset? toDate = null,
        CancellationToken ct = default)
    {
        var query = BuildDeliveryWithDetailsQuery()
            .AsNoTracking()
            .Where(d => d.CompanyId == companyId);

        if (supplierId.HasValue)
        {
            query = query.Where(d => d.SupplierId == supplierId.Value);
        }

        if (status.HasValue)
        {
            query = query.Where(d => d.Status == status.Value);
        }

        if (method.HasValue)
        {
            query = query.Where(d => d.Method == method.Value);
        }

        if (fromDate.HasValue)
        {
            query = query.Where(d => d.CreatedAt >= fromDate.Value);
        }

        if (toDate.HasValue)
        {
            query = query.Where(d => d.CreatedAt <= toDate.Value);
        }

        return await query
            .OrderByDescending(d => d.CreatedAt)
            .ToListAsync(ct);
    }

    public Task AddAsync(Delivery delivery, CancellationToken ct = default) =>
        dbContext.Deliveries.AddAsync(delivery, ct).AsTask();

    public Task AddXrfReadingAsync(XrfReading reading, CancellationToken ct = default) =>
        dbContext.XrfReadings.AddAsync(reading, ct).AsTask();

    private IQueryable<Delivery> BuildDeliveryWithDetailsQuery() =>
        dbContext.Deliveries
            .Include(d => d.Supplier)
                .ThenInclude(s => s!.Party)
            .Include(d => d.XrfReadings);
}

internal sealed class EfPurchaseClosureRepository(AppDbContext dbContext) : IPurchaseClosureRepository
{
    public Task<PurchaseClosure?> GetByIdWithDetailsAsync(Guid id, CancellationToken ct = default) =>
        BuildClosureWithDetailsQuery()
            .FirstOrDefaultAsync(c => c.Id == id, ct);

    public Task<bool> ExistsForDeliveryAsync(Guid deliveryId, CancellationToken ct = default) =>
        dbContext.PurchaseClosures
            .IgnoreQueryFilters()
            .AnyAsync(c => c.DeliveryId == deliveryId && c.DeletedAt == null, ct);

    public async Task<IReadOnlyList<PurchaseClosure>> ListByCompanyAsync(
        Guid companyId,
        PurchaseClosureStatus? status = null,
        Guid? supplierId = null,
        Guid? deliveryId = null,
        CancellationToken ct = default)
    {
        var query = BuildClosureWithDetailsQuery()
            .AsNoTracking()
            .Where(c => c.CompanyId == companyId);

        if (status.HasValue)
        {
            query = query.Where(c => c.Status == status.Value);
        }

        if (supplierId.HasValue)
        {
            query = query.Where(c => c.Delivery!.SupplierId == supplierId.Value);
        }

        if (deliveryId.HasValue)
        {
            query = query.Where(c => c.DeliveryId == deliveryId.Value);
        }

        return await query
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync(ct);
    }

    public Task AddAsync(PurchaseClosure closure, CancellationToken ct = default) =>
        dbContext.PurchaseClosures.AddAsync(closure, ct).AsTask();

    private IQueryable<PurchaseClosure> BuildClosureWithDetailsQuery() =>
        dbContext.PurchaseClosures
            .Include(c => c.Delivery)
                .ThenInclude(d => d!.Supplier)
                    .ThenInclude(s => s!.Party)
            .Include(c => c.GoldPrice)
            .Include(c => c.Currency);
}
