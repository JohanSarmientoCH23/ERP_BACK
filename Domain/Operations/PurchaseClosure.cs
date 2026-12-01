using ErpMinero.Domain.Catalogs;
using ErpMinero.Domain.Common;
using ErpMinero.Domain.Companies;
using ErpMinero.Domain.Pricing;
using ErpMinero.Domain.Security;

namespace ErpMinero.Domain.Operations;

public enum PurchaseClosureStatus
{
    PENDING = 1,
    APPROVED = 2,
    CONFIRMED = 3,
    REJECTED = 4
}

public sealed class PurchaseClosure : AuditableEntity
{
    public Guid CompanyId { get; private set; }
    public Guid DeliveryId { get; private set; }
    public Guid GoldPriceId { get; private set; }
    public decimal PurchasePct { get; private set; }
    public decimal FineGrams { get; private set; }
    public Guid CurrencyId { get; private set; }
    public decimal TotalAmount { get; private set; }
    public PurchaseClosureStatus Status { get; private set; }
    public Guid? ApprovedBy { get; private set; }
    public DateTimeOffset? ApprovedAt { get; private set; }
    public Guid CreatedBy { get; private set; }

    public Company? Company { get; private set; }
    public Delivery? Delivery { get; private set; }
    public GoldPrice? GoldPrice { get; private set; }
    public Currency? Currency { get; private set; }
    public User? ApprovedByUser { get; private set; }
    public User? CreatedByUser { get; private set; }

    private PurchaseClosure()
    {
    }

    private PurchaseClosure(
        Guid id,
        Guid companyId,
        Guid deliveryId,
        Guid goldPriceId,
        decimal purchasePct,
        decimal fineGrams,
        Guid currencyId,
        decimal totalAmount,
        Guid createdBy,
        DateTimeOffset? now = null)
        : base(id, now)
    {
        if (companyId == Guid.Empty)
        {
            throw DomainException.Validation("closure.company_required", "CompanyId is required.");
        }

        if (deliveryId == Guid.Empty)
        {
            throw DomainException.Validation("closure.delivery_required", "DeliveryId is required.");
        }

        if (goldPriceId == Guid.Empty)
        {
            throw DomainException.Validation("closure.gold_price_required", "GoldPriceId is required.");
        }

        if (currencyId == Guid.Empty)
        {
            throw DomainException.Validation("closure.currency_required", "CurrencyId is required.");
        }

        if (createdBy == Guid.Empty)
        {
            throw DomainException.Validation("closure.created_by_required", "CreatedBy user is required.");
        }

        if (purchasePct <= 0m || purchasePct > 100m)
        {
            throw DomainException.Validation(
                "closure.invalid_purchase_pct",
                "Purchase percentage must be greater than 0 and less than or equal to 100.");
        }

        if (fineGrams <= 0m)
        {
            throw DomainException.Validation("closure.invalid_fine_grams", "Fine grams must be greater than zero.");
        }

        if (totalAmount <= 0m)
        {
            throw DomainException.Validation("closure.invalid_total_amount", "Total amount must be greater than zero.");
        }

        CompanyId = companyId;
        DeliveryId = deliveryId;
        GoldPriceId = goldPriceId;
        PurchasePct = Math.Round(purchasePct, 2, MidpointRounding.AwayFromZero);
        FineGrams = Math.Round(fineGrams, 4, MidpointRounding.AwayFromZero);
        CurrencyId = currencyId;
        TotalAmount = Math.Round(totalAmount, 2, MidpointRounding.AwayFromZero);
        Status = PurchaseClosureStatus.PENDING;
        CreatedBy = createdBy;
    }

    public static PurchaseClosure CreateFromDelivery(
        Delivery delivery,
        GoldPrice goldPrice,
        Currency currency,
        decimal purchasePct,
        Guid createdBy,
        Guid? id = null,
        DateTimeOffset? now = null)
    {
        ArgumentNullException.ThrowIfNull(delivery);
        ArgumentNullException.ThrowIfNull(goldPrice);
        ArgumentNullException.ThrowIfNull(currency);

        if (delivery.Status != DeliveryStatus.APPROVED)
        {
            throw DomainException.Validation(
                "closure.delivery_not_approved",
                "Purchase closure can only be created for an APPROVED delivery.");
        }

        if (delivery.CompanyId != goldPrice.CompanyId)
        {
            throw DomainException.Validation(
                "closure.company_mismatch",
                "Delivery and GoldPrice must belong to the same company.");
        }

        if (purchasePct <= 0m || purchasePct > 100m)
        {
            throw DomainException.Validation(
                "closure.invalid_purchase_pct",
                "Purchase percentage must be greater than 0 and less than or equal to 100.");
        }

        var purity = delivery.FinalPurity ?? delivery.CalculatedPurity;
        if (purity is null or <= 0m or > 100m)
        {
            throw DomainException.Validation(
                "closure.invalid_delivery_purity",
                "Approved delivery must have a valid purity greater than 0.");
        }

        var purityFactor = purity.Value <= 1m ? purity.Value : purity.Value / 100m;
        var fineGrams = Math.Round(delivery.DryWeightG * purityFactor, 4, MidpointRounding.AwayFromZero);

        var unitPricePerFineGram = currency.Code is "USD" or "USDT"
            ? goldPrice.GetPriceUsdPerGram()
            : goldPrice.PriceCopGram;

        var totalAmount = Math.Round(
            fineGrams * unitPricePerFineGram * (purchasePct / 100m),
            2,
            MidpointRounding.AwayFromZero);

        return new PurchaseClosure(
            id ?? Guid.NewGuid(),
            delivery.CompanyId,
            delivery.Id,
            goldPrice.Id,
            purchasePct,
            fineGrams,
            currency.Id,
            totalAmount,
            createdBy,
            now);
    }

    public void Approve(Guid approvedByUserId, DateTimeOffset? now = null)
    {
        if (approvedByUserId == Guid.Empty)
        {
            throw DomainException.Validation("closure.approver_required", "ApprovedBy user is required.");
        }

        if (Status != PurchaseClosureStatus.PENDING)
        {
            throw DomainException.Conflict(
                "closure.invalid_approve_state",
                $"Cannot approve a purchase closure in '{Status}' status.");
        }

        var timestamp = now ?? DateTimeOffset.UtcNow;
        Status = PurchaseClosureStatus.APPROVED;
        ApprovedBy = approvedByUserId;
        ApprovedAt = timestamp;
        Touch(timestamp);
    }

    public void ConfirmPayment(DateTimeOffset? now = null)
    {
        if (Status != PurchaseClosureStatus.APPROVED)
        {
            throw DomainException.Conflict(
                "closure.must_be_approved_before_confirm",
                $"Cannot confirm payment when closure status is '{Status}'. Closure must be APPROVED first.");
        }

        Status = PurchaseClosureStatus.CONFIRMED;
        Touch(now);
    }

    public void Reject(DateTimeOffset? now = null)
    {
        if (Status == PurchaseClosureStatus.CONFIRMED)
        {
            throw DomainException.Conflict(
                "closure.cannot_reject_confirmed",
                "Cannot reject a purchase closure whose payment has already been confirmed.");
        }

        if (Status == PurchaseClosureStatus.APPROVED)
        {
            throw DomainException.Conflict(
                "closure.cannot_reject_approved",
                "Cannot reject a purchase closure that has already been approved.");
        }

        if (Status == PurchaseClosureStatus.REJECTED)
        {
            throw DomainException.Conflict("closure.already_rejected", "Purchase closure is already rejected.");
        }

        Status = PurchaseClosureStatus.REJECTED;
        Touch(now);
    }
}
