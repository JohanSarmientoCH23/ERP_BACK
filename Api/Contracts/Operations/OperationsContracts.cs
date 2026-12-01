using ErpMinero.Domain.Operations;
using ErpMinero.Domain.Parties;
using ErpMinero.Domain.Suppliers;

namespace ErpMinero.Api.Contracts.Operations;

// 1. Suppliers
public sealed record SupplierPhoneRequest(
    string CountryCode = "+57",
    string Number = "",
    PhoneType PhoneType = PhoneType.WHATSAPP,
    bool IsPrimary = true,
    bool IsVerified = false);

public sealed record CreateSupplierRequest(
    PartyType PartyType,
    string DocumentTypeCode,
    string DocumentNumber,
    string LegalName,
    string? TradeName,
    string? Email,
    RiskLevel RiskLevel = RiskLevel.LOW,
    IReadOnlyList<SupplierPhoneRequest>? Phones = null);

public sealed record UpdateSupplierRequest(
    PartyType PartyType,
    string DocumentTypeCode,
    string DocumentNumber,
    string LegalName,
    string? TradeName,
    string? Email,
    RiskLevel RiskLevel,
    bool IsActive,
    IReadOnlyList<SupplierPhoneRequest>? Phones = null);

public sealed record SupplierPhoneResponse(
    Guid Id,
    string CountryCode,
    string Number,
    PhoneType PhoneType,
    bool IsPrimary,
    bool IsVerified,
    DateTimeOffset CreatedAt);

public sealed record SupplierDetailResponse(
    Guid Id,
    Guid CompanyId,
    Guid PartyId,
    PartyType PartyType,
    Guid DocumentTypeId,
    string DocumentTypeCode,
    string DocumentNumber,
    string LegalName,
    string? TradeName,
    string? Email,
    RiskLevel RiskLevel,
    bool IsActive,
    IReadOnlyList<SupplierPhoneResponse> Phones,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

// 2. Gold Prices
public sealed record RegisterGoldPriceRequest(
    decimal PriceUsdOz,
    decimal ExchangeRateCop,
    decimal? PriceCopGram,
    string Source,
    DateTimeOffset? EffectiveAt = null);

public sealed record GoldPriceResponse(
    Guid Id,
    Guid CompanyId,
    decimal PriceUsdOz,
    decimal ExchangeRateCop,
    decimal PriceCopGram,
    string Source,
    DateTimeOffset EffectiveAt,
    Guid? CreatedBy);

// 3. Deliveries & Laboratory XRF
public sealed record CreateDeliveryRequest(
    Guid SupplierId,
    decimal WetWeightG,
    decimal DryWeightG,
    DeliveryMethod Method);

public sealed record RecordXrfReadingRequest(
    decimal AuPct,
    decimal AgPct = 0m,
    decimal CuPct = 0m,
    decimal? AnomalyTolerancePct = null);

public sealed record ApproveDeliveryRequest(decimal? FinalPurity = null);

public sealed record XrfReadingResponse(
    Guid Id,
    Guid DeliveryId,
    short ReadingOrder,
    decimal AuPct,
    decimal AgPct,
    decimal CuPct,
    bool IsAnomaly,
    Guid RecordedBy,
    DateTimeOffset RecordedAt);

public sealed record DeliveryDetailResponse(
    Guid Id,
    Guid CompanyId,
    Guid SupplierId,
    string SupplierLegalName,
    string SupplierDocumentNumber,
    decimal WetWeightG,
    decimal DryWeightG,
    decimal? CalculatedPurity,
    decimal? FinalPurity,
    DeliveryMethod Method,
    DeliveryStatus Status,
    Guid? ApprovedBy,
    DateTimeOffset? ApprovedAt,
    Guid CreatedBy,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    IReadOnlyList<XrfReadingResponse> XrfReadings);

// 4. Purchase Closures
public sealed record CreatePurchaseClosureRequest(
    Guid DeliveryId,
    decimal PurchasePct,
    string? CurrencyCode = null,
    Guid? GoldPriceId = null);

public sealed record PurchaseClosureDetailResponse(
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
