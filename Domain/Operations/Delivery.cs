using ErpMinero.Domain.Common;
using ErpMinero.Domain.Companies;
using ErpMinero.Domain.Security;
using ErpMinero.Domain.Suppliers;

namespace ErpMinero.Domain.Operations;

public enum DeliveryMethod
{
    DENSITY = 1,
    XRF = 2
}

public enum DeliveryStatus
{
    PENDING = 1,
    APPROVED = 2,
    REJECTED = 3
}

public sealed class Delivery : AuditableEntity
{
    public const decimal DefaultXrfAnomalyTolerancePct = 2.00m;

    private readonly List<XrfReading> _xrfReadings = [];

    public Guid CompanyId { get; private set; }
    public Guid SupplierId { get; private set; }
    public decimal WetWeightG { get; private set; }
    public decimal DryWeightG { get; private set; }
    public decimal? CalculatedPurity { get; private set; }
    public decimal? FinalPurity { get; private set; }
    public DeliveryMethod Method { get; private set; }
    public DeliveryStatus Status { get; private set; }
    public Guid? ApprovedBy { get; private set; }
    public DateTimeOffset? ApprovedAt { get; private set; }
    public Guid CreatedBy { get; private set; }

    public Company? Company { get; private set; }
    public Supplier? Supplier { get; private set; }
    public User? ApprovedByUser { get; private set; }
    public User? CreatedByUser { get; private set; }
    public IReadOnlyCollection<XrfReading> XrfReadings => _xrfReadings.AsReadOnly();

    private Delivery()
    {
    }

    private Delivery(
        Guid id,
        Guid companyId,
        Guid supplierId,
        decimal wetWeightG,
        decimal dryWeightG,
        DeliveryMethod method,
        Guid createdBy,
        DateTimeOffset? now = null)
        : base(id, now)
    {
        if (companyId == Guid.Empty)
        {
            throw DomainException.Validation("delivery.company_required", "CompanyId is required.");
        }

        if (supplierId == Guid.Empty)
        {
            throw DomainException.Validation("delivery.supplier_required", "SupplierId is required.");
        }

        if (createdBy == Guid.Empty)
        {
            throw DomainException.Validation("delivery.created_by_required", "CreatedBy user is required.");
        }

        if (!Enum.IsDefined(method))
        {
            throw DomainException.Validation("delivery.invalid_method", "Method must be DENSITY or XRF.");
        }

        var densityPurity = CalculateDensityPurity(wetWeightG, dryWeightG);

        CompanyId = companyId;
        SupplierId = supplierId;
        WetWeightG = Math.Round(wetWeightG, 4, MidpointRounding.AwayFromZero);
        DryWeightG = Math.Round(dryWeightG, 4, MidpointRounding.AwayFromZero);
        CalculatedPurity = densityPurity;
        Method = method;
        Status = DeliveryStatus.PENDING;
        CreatedBy = createdBy;
    }

    public static decimal CalculateDensityPurity(decimal wetWeight, decimal dryWeight)
    {
        if (wetWeight <= 0m)
        {
            throw DomainException.Validation("delivery.invalid_wet_weight", "Wet weight must be greater than zero.");
        }

        if (dryWeight <= 0m || dryWeight > wetWeight)
        {
            throw DomainException.Validation("delivery.invalid_dry_weight", "Dry weight must be greater than zero and less than or equal to wet weight.");
        }

        var purity = Math.Abs(((wetWeight - dryWeight) * 23.03m / wetWeight) - 2.192m);
        if (purity > 100m)
        {
            throw DomainException.Validation("delivery.purity_out_of_range", "Calculated density purity cannot exceed 100.");
        }

        return Math.Round(purity, 4, MidpointRounding.AwayFromZero);
    }

    public static Delivery Create(
        Guid companyId,
        Guid supplierId,
        decimal wetWeightG,
        decimal dryWeightG,
        DeliveryMethod method,
        Guid createdBy,
        Guid? id = null,
        DateTimeOffset? now = null)
    {
        return new Delivery(
            id ?? Guid.NewGuid(),
            companyId,
            supplierId,
            wetWeightG,
            dryWeightG,
            method,
            createdBy,
            now);
    }

    public XrfReading RecordXrfReading(
        decimal auPct,
        decimal agPct,
        decimal cuPct,
        Guid recordedBy,
        decimal anomalyTolerancePct = DefaultXrfAnomalyTolerancePct,
        DateTimeOffset? now = null)
    {
        if (Status != DeliveryStatus.PENDING)
        {
            throw DomainException.Conflict(
                "delivery.not_pending",
                $"Cannot record XRF readings when delivery status is '{Status}'.");
        }

        if (anomalyTolerancePct < 0m)
        {
            throw DomainException.Validation("delivery.invalid_tolerance", "XRF anomaly tolerance cannot be negative.");
        }

        var nextOrder = (short)(_xrfReadings.Count == 0 ? 1 : _xrfReadings.Max(r => r.ReadingOrder) + 1);

        var isAnomaly = DetectXrfAnomaly(auPct, agPct, cuPct, anomalyTolerancePct);
        var reading = XrfReading.Create(
            Id,
            nextOrder,
            auPct,
            agPct,
            cuPct,
            isAnomaly,
            recordedBy,
            recordedAt: now);

        _xrfReadings.Add(reading);

        if (Method == DeliveryMethod.XRF)
        {
            var validReadings = _xrfReadings.Where(r => !r.IsAnomaly).ToList();
            var pool = validReadings.Count > 0 ? validReadings : _xrfReadings;
            CalculatedPurity = Math.Round(pool.Average(r => r.AuPct), 4, MidpointRounding.AwayFromZero);
        }

        Touch(now);
        return reading;
    }

    public void Approve(Guid approvedByUserId, decimal? finalPurityOverride = null, DateTimeOffset? now = null)
    {
        if (approvedByUserId == Guid.Empty)
        {
            throw DomainException.Validation("delivery.approver_required", "ApprovedBy user is required.");
        }

        if (Status == DeliveryStatus.APPROVED)
        {
            throw DomainException.Conflict("delivery.already_approved", "Delivery is already approved.");
        }

        if (Status == DeliveryStatus.REJECTED)
        {
            throw DomainException.Conflict("delivery.cannot_approve_rejected", "Cannot approve a rejected delivery.");
        }

        if (Method == DeliveryMethod.XRF && _xrfReadings.Count == 0 && finalPurityOverride is null)
        {
            throw DomainException.Validation(
                "delivery.xrf_readings_required",
                "At least one XRF reading is required before approving an XRF delivery.");
        }

        var resolvedPurity = finalPurityOverride ?? CalculatedPurity;
        if (resolvedPurity is null or <= 0m or > 100m)
        {
            throw DomainException.Validation(
                "delivery.invalid_final_purity",
                "Final purity must be greater than 0 and less than or equal to 100.");
        }

        var timestamp = now ?? DateTimeOffset.UtcNow;
        FinalPurity = Math.Round(resolvedPurity.Value, 4, MidpointRounding.AwayFromZero);
        Status = DeliveryStatus.APPROVED;
        ApprovedBy = approvedByUserId;
        ApprovedAt = timestamp;
        Touch(timestamp);
    }

    public void Reject(DateTimeOffset? now = null)
    {
        if (Status == DeliveryStatus.APPROVED)
        {
            throw DomainException.Conflict(
                "delivery.cannot_reject_approved",
                "Cannot reject a delivery that has already been approved.");
        }

        if (Status == DeliveryStatus.REJECTED)
        {
            throw DomainException.Conflict("delivery.already_rejected", "Delivery is already rejected.");
        }

        Status = DeliveryStatus.REJECTED;
        Touch(now);
    }

    private bool DetectXrfAnomaly(decimal auPct, decimal agPct, decimal cuPct, decimal tolerancePct)
    {
        if (auPct + agPct + cuPct > 100.5m)
        {
            return true;
        }

        if (_xrfReadings.Count == 0)
        {
            return false;
        }

        var nonAnomalous = _xrfReadings.Where(r => !r.IsAnomaly).ToList();
        var baselinePool = nonAnomalous.Count > 0 ? nonAnomalous : _xrfReadings;
        var meanAu = baselinePool.Average(r => r.AuPct);

        return Math.Abs(auPct - meanAu) > tolerancePct;
    }
}

public sealed class XrfReading : Entity
{
    public Guid DeliveryId { get; private set; }
    public short ReadingOrder { get; private set; }
    public decimal AuPct { get; private set; }
    public decimal AgPct { get; private set; }
    public decimal CuPct { get; private set; }
    public bool IsAnomaly { get; private set; }
    public Guid RecordedBy { get; private set; }
    public DateTimeOffset RecordedAt { get; private set; }

    public Delivery? Delivery { get; private set; }
    public User? RecordedByUser { get; private set; }

    private XrfReading()
    {
    }

    private XrfReading(
        Guid id,
        Guid deliveryId,
        short readingOrder,
        decimal auPct,
        decimal agPct,
        decimal cuPct,
        bool isAnomaly,
        Guid recordedBy,
        DateTimeOffset recordedAt)
        : base(id)
    {
        if (deliveryId == Guid.Empty)
        {
            throw DomainException.Validation("xrf.delivery_required", "DeliveryId is required.");
        }

        if (readingOrder <= 0)
        {
            throw DomainException.Validation("xrf.invalid_reading_order", "Reading order must be greater than zero.");
        }

        if (auPct is < 0m or > 100m)
        {
            throw DomainException.Validation("xrf.invalid_au_pct", "Au percentage must be between 0 and 100.");
        }

        if (agPct is < 0m or > 100m)
        {
            throw DomainException.Validation("xrf.invalid_ag_pct", "Ag percentage must be between 0 and 100.");
        }

        if (cuPct is < 0m or > 100m)
        {
            throw DomainException.Validation("xrf.invalid_cu_pct", "Cu percentage must be between 0 and 100.");
        }

        if (recordedBy == Guid.Empty)
        {
            throw DomainException.Validation("xrf.recorded_by_required", "RecordedBy user is required.");
        }

        DeliveryId = deliveryId;
        ReadingOrder = readingOrder;
        AuPct = Math.Round(auPct, 4, MidpointRounding.AwayFromZero);
        AgPct = Math.Round(agPct, 4, MidpointRounding.AwayFromZero);
        CuPct = Math.Round(cuPct, 4, MidpointRounding.AwayFromZero);
        IsAnomaly = isAnomaly;
        RecordedBy = recordedBy;
        RecordedAt = recordedAt;
    }

    public static XrfReading Create(
        Guid deliveryId,
        short readingOrder,
        decimal auPct,
        decimal agPct,
        decimal cuPct,
        bool isAnomaly,
        Guid recordedBy,
        Guid? id = null,
        DateTimeOffset? recordedAt = null)
    {
        return new XrfReading(
            id ?? Guid.NewGuid(),
            deliveryId,
            readingOrder,
            auPct,
            agPct,
            cuPct,
            isAnomaly,
            recordedBy,
            recordedAt ?? DateTimeOffset.UtcNow);
    }
}
