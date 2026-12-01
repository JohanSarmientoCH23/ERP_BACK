using ErpMinero.Application.Common;
using ErpMinero.Application.Common.Interfaces;
using ErpMinero.Domain.Catalogs;
using ErpMinero.Domain.Common;
using ErpMinero.Domain.Operations;
using ErpMinero.Domain.Pricing;
using FluentValidation;
using Mediator;

namespace ErpMinero.Application.Operations.Closures;

public sealed record PurchaseClosureDetailResult(
    Guid Id,
    Guid CompanyId,
    Guid DeliveryId,
    Guid SupplierId,
    string SupplierLegalName,
    Guid GoldPriceId,
    decimal GoldPriceUsdOz,
    decimal GoldPriceCopGram,
    decimal PurchasePct,
    decimal FineGrams,
    Guid CurrencyId,
    string CurrencyCode,
    decimal TotalAmount,
    PurchaseClosureStatus Status,
    Guid? ApprovedBy,
    DateTimeOffset? ApprovedAt,
    Guid CreatedBy,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

internal static class PurchaseClosureMappingExtensions
{
    public static PurchaseClosureDetailResult ToDetailResult(this PurchaseClosure closure) =>
        new(
            closure.Id,
            closure.CompanyId,
            closure.DeliveryId,
            closure.Delivery?.SupplierId ?? Guid.Empty,
            closure.Delivery?.Supplier?.Party?.LegalName ?? string.Empty,
            closure.GoldPriceId,
            closure.GoldPrice?.PriceUsdOz ?? 0m,
            closure.GoldPrice?.PriceCopGram ?? 0m,
            closure.PurchasePct,
            closure.FineGrams,
            closure.CurrencyId,
            closure.Currency?.Code ?? string.Empty,
            closure.TotalAmount,
            closure.Status,
            closure.ApprovedBy,
            closure.ApprovedAt,
            closure.CreatedBy,
            closure.CreatedAt,
            closure.UpdatedAt);
}

public sealed record CreatePurchaseClosureCommand(
    Guid DeliveryId,
    decimal PurchasePct,
    string? CurrencyCode = null,
    Guid? GoldPriceId = null) : ICommand<PurchaseClosureDetailResult>;

public sealed class CreatePurchaseClosureValidator : AbstractValidator<CreatePurchaseClosureCommand>
{
    public CreatePurchaseClosureValidator()
    {
        RuleFor(x => x.DeliveryId).NotEmpty();
        RuleFor(x => x.PurchasePct)
            .GreaterThan(0m)
            .LessThanOrEqualTo(100m)
            .WithMessage("Purchase percentage must be greater than 0 and less than or equal to 100.");
        RuleFor(x => x.CurrencyCode)
            .MaximumLength(10)
            .When(x => !string.IsNullOrWhiteSpace(x.CurrencyCode));
    }
}

public sealed class CreatePurchaseClosureHandler(
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser) : ICommandHandler<CreatePurchaseClosureCommand, PurchaseClosureDetailResult>
{
    public async ValueTask<PurchaseClosureDetailResult> Handle(CreatePurchaseClosureCommand command, CancellationToken ct)
    {
        var companyId = TenantGuard.RequireCompanyId(currentUser);
        var userId = TenantGuard.RequireUserId(currentUser);

        var delivery = await unitOfWork.Deliveries.GetByIdWithDetailsAsync(command.DeliveryId, ct)
            ?? throw DomainException.NotFound("delivery.not_found", $"Delivery '{command.DeliveryId}' was not found.");

        TenantGuard.EnsureSameCompany(currentUser, delivery.CompanyId);

        if (delivery.Status != DeliveryStatus.APPROVED)
        {
            throw DomainException.Validation(
                "closure.delivery_not_approved",
                "Purchase closure can only be created for an APPROVED delivery.");
        }

        if (await unitOfWork.PurchaseClosures.ExistsForDeliveryAsync(delivery.Id, ct))
        {
            throw DomainException.Conflict(
                "closure.already_exists_for_delivery",
                $"A purchase closure already exists for delivery '{delivery.Id}'.");
        }

        GoldPrice goldPrice;
        if (command.GoldPriceId.HasValue)
        {
            goldPrice = await unitOfWork.GoldPrices.GetByIdAsync(command.GoldPriceId.Value, ct)
                ?? throw DomainException.NotFound("gold_price.not_found", $"Gold price '{command.GoldPriceId}' was not found.");

            TenantGuard.EnsureSameCompany(currentUser, goldPrice.CompanyId);
        }
        else
        {
            goldPrice = await unitOfWork.GoldPrices.GetLatestEffectiveAsync(companyId, DateTimeOffset.UtcNow, ct)
                ?? throw DomainException.NotFound("gold_price.none_active", "No effective gold price found. Register a gold price before creating a purchase closure.");
        }

        Currency currency;
        if (!string.IsNullOrWhiteSpace(command.CurrencyCode))
        {
            var code = command.CurrencyCode.Trim().ToUpperInvariant();
            currency = await unitOfWork.Catalogs.GetCurrencyByCodeAsync(code, ct)
                ?? await CreateStandardCurrencyIfKnownAsync(unitOfWork, code, ct);
        }
        else
        {
            var company = await unitOfWork.Companies.GetByIdAsync(companyId, ct)
                ?? throw DomainException.NotFound("company.not_found", "Company was not found.");

            currency = await unitOfWork.Catalogs.GetCurrencyByIdAsync(company.BaseCurrencyId, ct)
                ?? throw DomainException.NotFound("currency.not_found", "Company base currency was not found.");
        }

        var closure = PurchaseClosure.CreateFromDelivery(
            delivery,
            goldPrice,
            currency,
            command.PurchasePct,
            userId);

        await unitOfWork.PurchaseClosures.AddAsync(closure, ct);
        await unitOfWork.SaveChangesAsync(ct);

        var reloaded = await unitOfWork.PurchaseClosures.GetByIdWithDetailsAsync(closure.Id, ct)
            ?? throw DomainException.NotFound("closure.not_found", "Created purchase closure could not be loaded.");

        return reloaded.ToDetailResult();
    }

    private static async Task<Currency> CreateStandardCurrencyIfKnownAsync(
        IUnitOfWork unitOfWork,
        string code,
        CancellationToken ct)
    {
        var standard = code switch
        {
            "COP" => Currency.Create("COP", "Peso Colombiano", CurrencyType.FIAT, 2),
            "USD" => Currency.Create("USD", "Dólar Estadounidense", CurrencyType.FIAT, 2),
            "USDT" => Currency.Create("USDT", "Tether USD", CurrencyType.CRYPTO, 6),
            _ => null
        };

        if (standard is null)
        {
            throw DomainException.NotFound("currency.not_found", $"Currency '{code}' was not found.");
        }

        await unitOfWork.Catalogs.AddCurrencyAsync(standard, ct);
        return standard;
    }
}

public sealed record GetPurchaseClosuresQuery(
    PurchaseClosureStatus? Status = null,
    Guid? SupplierId = null,
    Guid? DeliveryId = null) : IQuery<IReadOnlyList<PurchaseClosureDetailResult>>;

public sealed class GetPurchaseClosuresHandler(
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser) : IQueryHandler<GetPurchaseClosuresQuery, IReadOnlyList<PurchaseClosureDetailResult>>
{
    public async ValueTask<IReadOnlyList<PurchaseClosureDetailResult>> Handle(GetPurchaseClosuresQuery query, CancellationToken ct)
    {
        var companyId = TenantGuard.RequireCompanyId(currentUser);
        var closures = await unitOfWork.PurchaseClosures.ListByCompanyAsync(
            companyId,
            query.Status,
            query.SupplierId,
            query.DeliveryId,
            ct);

        return closures.Select(c => c.ToDetailResult()).ToList();
    }
}

public sealed record GetPurchaseClosureByIdQuery(Guid ClosureId) : IQuery<PurchaseClosureDetailResult>;

public sealed class GetPurchaseClosureByIdHandler(
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser) : IQueryHandler<GetPurchaseClosureByIdQuery, PurchaseClosureDetailResult>
{
    public async ValueTask<PurchaseClosureDetailResult> Handle(GetPurchaseClosureByIdQuery query, CancellationToken ct)
    {
        var closure = await unitOfWork.PurchaseClosures.GetByIdWithDetailsAsync(query.ClosureId, ct)
            ?? throw DomainException.NotFound("closure.not_found", $"Purchase closure '{query.ClosureId}' was not found.");

        TenantGuard.EnsureSameCompany(currentUser, closure.CompanyId);
        return closure.ToDetailResult();
    }
}

public sealed record ApprovePurchaseClosureCommand(Guid ClosureId) : ICommand<PurchaseClosureDetailResult>;

public sealed class ApprovePurchaseClosureHandler(
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser) : ICommandHandler<ApprovePurchaseClosureCommand, PurchaseClosureDetailResult>
{
    public async ValueTask<PurchaseClosureDetailResult> Handle(ApprovePurchaseClosureCommand command, CancellationToken ct)
    {
        var userId = TenantGuard.RequireUserId(currentUser);
        var closure = await unitOfWork.PurchaseClosures.GetByIdWithDetailsAsync(command.ClosureId, ct)
            ?? throw DomainException.NotFound("closure.not_found", $"Purchase closure '{command.ClosureId}' was not found.");

        TenantGuard.EnsureSameCompany(currentUser, closure.CompanyId);

        closure.Approve(userId);
        await unitOfWork.SaveChangesAsync(ct);

        return closure.ToDetailResult();
    }
}

public sealed record ConfirmPurchaseClosurePaymentCommand(Guid ClosureId) : ICommand<PurchaseClosureDetailResult>;

public sealed class ConfirmPurchaseClosurePaymentHandler(
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser) : ICommandHandler<ConfirmPurchaseClosurePaymentCommand, PurchaseClosureDetailResult>
{
    public async ValueTask<PurchaseClosureDetailResult> Handle(ConfirmPurchaseClosurePaymentCommand command, CancellationToken ct)
    {
        TenantGuard.RequireUserId(currentUser);
        var closure = await unitOfWork.PurchaseClosures.GetByIdWithDetailsAsync(command.ClosureId, ct)
            ?? throw DomainException.NotFound("closure.not_found", $"Purchase closure '{command.ClosureId}' was not found.");

        TenantGuard.EnsureSameCompany(currentUser, closure.CompanyId);

        closure.ConfirmPayment();
        await unitOfWork.SaveChangesAsync(ct);

        return closure.ToDetailResult();
    }
}

public sealed record RejectPurchaseClosureCommand(Guid ClosureId) : ICommand<PurchaseClosureDetailResult>;

public sealed class RejectPurchaseClosureHandler(
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser) : ICommandHandler<RejectPurchaseClosureCommand, PurchaseClosureDetailResult>
{
    public async ValueTask<PurchaseClosureDetailResult> Handle(RejectPurchaseClosureCommand command, CancellationToken ct)
    {
        TenantGuard.RequireUserId(currentUser);
        var closure = await unitOfWork.PurchaseClosures.GetByIdWithDetailsAsync(command.ClosureId, ct)
            ?? throw DomainException.NotFound("closure.not_found", $"Purchase closure '{command.ClosureId}' was not found.");

        TenantGuard.EnsureSameCompany(currentUser, closure.CompanyId);

        closure.Reject();
        await unitOfWork.SaveChangesAsync(ct);

        return closure.ToDetailResult();
    }
}
