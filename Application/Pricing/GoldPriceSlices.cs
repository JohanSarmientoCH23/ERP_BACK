using ErpMinero.Application.Common;
using ErpMinero.Application.Common.Interfaces;
using ErpMinero.Domain.Common;
using ErpMinero.Domain.Pricing;
using FluentValidation;
using Mediator;

namespace ErpMinero.Application.Pricing;

public sealed record GoldPriceResult(
    Guid Id,
    Guid CompanyId,
    decimal PriceUsdOz,
    decimal ExchangeRateCop,
    decimal PriceCopGram,
    string Source,
    DateTimeOffset EffectiveAt,
    Guid? CreatedBy);

internal static class GoldPriceMappingExtensions
{
    public static GoldPriceResult ToResult(this GoldPrice goldPrice) =>
        new(
            goldPrice.Id,
            goldPrice.CompanyId,
            goldPrice.PriceUsdOz,
            goldPrice.ExchangeRateCop,
            goldPrice.PriceCopGram,
            goldPrice.Source,
            goldPrice.EffectiveAt,
            goldPrice.CreatedBy);
}

public sealed record RegisterGoldPriceCommand(
    decimal PriceUsdOz,
    decimal ExchangeRateCop,
    decimal? PriceCopGram,
    string Source,
    DateTimeOffset? EffectiveAt = null) : ICommand<GoldPriceResult>;

public sealed class RegisterGoldPriceValidator : AbstractValidator<RegisterGoldPriceCommand>
{
    public RegisterGoldPriceValidator()
    {
        RuleFor(x => x.PriceUsdOz).GreaterThan(0m);
        RuleFor(x => x.ExchangeRateCop).GreaterThan(0m);
        RuleFor(x => x.PriceCopGram).GreaterThan(0m).When(x => x.PriceCopGram.HasValue);
        RuleFor(x => x.Source).NotEmpty().MaximumLength(80);
    }
}

public sealed class RegisterGoldPriceHandler(
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser) : ICommandHandler<RegisterGoldPriceCommand, GoldPriceResult>
{
    public async ValueTask<GoldPriceResult> Handle(RegisterGoldPriceCommand command, CancellationToken ct)
    {
        var companyId = TenantGuard.RequireCompanyId(currentUser);
        var userId = TenantGuard.RequireUserId(currentUser);

        var goldPrice = GoldPrice.Create(
            companyId,
            command.PriceUsdOz,
            command.ExchangeRateCop,
            command.Source,
            command.PriceCopGram,
            command.EffectiveAt,
            userId);

        await unitOfWork.GoldPrices.AddAsync(goldPrice, ct);
        await unitOfWork.SaveChangesAsync(ct);

        return goldPrice.ToResult();
    }
}

public sealed record GetCurrentGoldPriceQuery : IQuery<GoldPriceResult>;

public sealed class GetCurrentGoldPriceHandler(
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser) : IQueryHandler<GetCurrentGoldPriceQuery, GoldPriceResult>
{
    public async ValueTask<GoldPriceResult> Handle(GetCurrentGoldPriceQuery query, CancellationToken ct)
    {
        var companyId = TenantGuard.RequireCompanyId(currentUser);
        var current = await unitOfWork.GoldPrices.GetLatestEffectiveAsync(companyId, DateTimeOffset.UtcNow, ct)
            ?? throw DomainException.NotFound("gold_price.none_active", "No effective gold price has been registered for this company.");

        return current.ToResult();
    }
}

public sealed record GetGoldPricesHistoryQuery(int Limit = 50) : IQuery<IReadOnlyList<GoldPriceResult>>;

public sealed class GetGoldPricesHistoryHandler(
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser) : IQueryHandler<GetGoldPricesHistoryQuery, IReadOnlyList<GoldPriceResult>>
{
    public async ValueTask<IReadOnlyList<GoldPriceResult>> Handle(GetGoldPricesHistoryQuery query, CancellationToken ct)
    {
        var companyId = TenantGuard.RequireCompanyId(currentUser);
        var safeLimit = Math.Clamp(query.Limit <= 0 ? 50 : query.Limit, 1, 200);
        var history = await unitOfWork.GoldPrices.ListByCompanyAsync(companyId, safeLimit, ct);
        return history.Select(p => p.ToResult()).ToList();
    }
}
