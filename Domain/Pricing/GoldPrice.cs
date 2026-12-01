using ErpMinero.Domain.Common;
using ErpMinero.Domain.Companies;
using ErpMinero.Domain.Security;

namespace ErpMinero.Domain.Pricing;

public sealed class GoldPrice : Entity
{
    public const decimal GramsPerTroyOunce = 31.1034768m;

    public Guid CompanyId { get; private set; }
    public decimal PriceUsdOz { get; private set; }
    public decimal ExchangeRateCop { get; private set; }
    public decimal PriceCopGram { get; private set; }
    public string Source { get; private set; } = string.Empty;
    public DateTimeOffset EffectiveAt { get; private set; }
    public Guid? CreatedBy { get; private set; }

    public Company? Company { get; private set; }
    public User? CreatedByUser { get; private set; }

    private GoldPrice()
    {
    }

    private GoldPrice(
        Guid id,
        Guid companyId,
        decimal priceUsdOz,
        decimal exchangeRateCop,
        decimal priceCopGram,
        string source,
        DateTimeOffset effectiveAt,
        Guid? createdBy)
        : base(id)
    {
        if (companyId == Guid.Empty)
        {
            throw DomainException.Validation("gold_price.company_required", "CompanyId is required.");
        }

        if (priceUsdOz <= 0m)
        {
            throw DomainException.Validation("gold_price.invalid_price_usd_oz", "Gold price in USD/oz must be greater than zero.");
        }

        if (exchangeRateCop <= 0m)
        {
            throw DomainException.Validation("gold_price.invalid_exchange_rate", "COP exchange rate must be greater than zero.");
        }

        if (priceCopGram <= 0m)
        {
            throw DomainException.Validation("gold_price.invalid_price_cop_gram", "Gold price in COP/gram must be greater than zero.");
        }

        if (string.IsNullOrWhiteSpace(source) || source.Trim().Length > 80)
        {
            throw DomainException.Validation("gold_price.invalid_source", "Source is required and cannot exceed 80 characters.");
        }

        CompanyId = companyId;
        PriceUsdOz = Math.Round(priceUsdOz, 4, MidpointRounding.AwayFromZero);
        ExchangeRateCop = Math.Round(exchangeRateCop, 4, MidpointRounding.AwayFromZero);
        PriceCopGram = Math.Round(priceCopGram, 4, MidpointRounding.AwayFromZero);
        Source = source.Trim();
        EffectiveAt = effectiveAt;
        CreatedBy = createdBy;
    }

    public static decimal CalculatePriceCopPerGram(decimal priceUsdOz, decimal exchangeRateCop)
    {
        if (priceUsdOz <= 0m || exchangeRateCop <= 0m)
        {
            throw DomainException.Validation("gold_price.invalid_inputs", "Price USD/oz and COP exchange rate must be greater than zero.");
        }

        return Math.Round((priceUsdOz * exchangeRateCop) / GramsPerTroyOunce, 4, MidpointRounding.AwayFromZero);
    }

    public decimal GetPriceUsdPerGram() =>
        Math.Round(PriceUsdOz / GramsPerTroyOunce, 4, MidpointRounding.AwayFromZero);

    public static GoldPrice Create(
        Guid companyId,
        decimal priceUsdOz,
        decimal exchangeRateCop,
        string source,
        decimal? priceCopGram = null,
        DateTimeOffset? effectiveAt = null,
        Guid? createdBy = null,
        Guid? id = null)
    {
        var resolvedCopGram = priceCopGram ?? CalculatePriceCopPerGram(priceUsdOz, exchangeRateCop);
        return new GoldPrice(
            id ?? Guid.NewGuid(),
            companyId,
            priceUsdOz,
            exchangeRateCop,
            resolvedCopGram,
            source,
            effectiveAt ?? DateTimeOffset.UtcNow,
            createdBy);
    }
}
