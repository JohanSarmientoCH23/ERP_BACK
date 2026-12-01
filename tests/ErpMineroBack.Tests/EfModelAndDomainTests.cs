using ErpMinero.Application.Operations.Closures;
using ErpMinero.Domain.Catalogs;
using ErpMinero.Domain.Common;
using ErpMinero.Domain.Operations;
using ErpMinero.Domain.Parties;
using ErpMinero.Domain.Pricing;
using ErpMinero.Domain.Security;
using ErpMinero.Domain.Suppliers;
using ErpMinero.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ErpMineroBack.Tests;

public sealed class EfModelAndDomainTests
{
    [Fact]
    public void AppDbContext_ShouldMapAllPhase1To3TablesToProductionSchema()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("Host=localhost;Database=erp_minero_test;Username=postgres;Password=test")
            .Options;

        using var dbContext = new AppDbContext(options);
        var model = dbContext.Model;

        Assert.Equal("production", model.GetDefaultSchema());

        var expectedTables = new[]
        {
            "countries",
            "departments",
            "cities",
            "document_types",
            "currencies",
            "crypto_networks",
            "parties",
            "phones",
            "companies",
            "users",
            "roles",
            "permissions",
            "role_permissions",
            "user_roles",
            "refresh_tokens",
            "suppliers",
            "gold_prices",
            "deliveries",
            "xrf_readings",
            "purchase_closures"
        };

        var mappedTables = model.GetEntityTypes()
            .Select(e => (Schema: e.GetSchema(), Table: e.GetTableName()))
            .ToList();

        Assert.Equal(expectedTables.Length, mappedTables.Count);

        foreach (var table in expectedTables)
        {
            Assert.Contains(mappedTables, t => t.Schema == "production" && t.Table == table);
        }
    }

    [Fact]
    public void User_CreateAndSetRoles_ShouldNormalizeEmailAndAvoidDuplicates()
    {
        var companyId = Guid.NewGuid();
        var roleA = Guid.NewGuid();
        var roleB = Guid.NewGuid();

        var user = User.Create(companyId, "  Admin@GoldERP.com ", "hashed_secret", "  Sebastián Gómez ");
        user.AssignRole(roleA);
        user.AssignRole(roleA);
        user.AssignRole(roleB);

        Assert.Equal("admin@golderp.com", user.Email);
        Assert.Equal("Sebastián Gómez", user.FullName);
        Assert.Equal(2, user.UserRoles.Count);

        user.SoftDelete();
        Assert.False(user.IsActive);
        Assert.NotNull(user.DeletedAt);
    }

    [Fact]
    public void Currency_Party_And_Supplier_ShouldValidateInvariants()
    {
        var cop = Currency.Create("cop", "Peso Colombiano", CurrencyType.FIAT, 2);
        Assert.Equal("COP", cop.Code);

        var docType = DocumentType.Create("nit", "NIT");
        var party = Party.Create(PartyType.LEGAL, docType.Id, "900123456-7", "Minera El Dorado S.A.S.", "El Dorado", "CONTACTO@eldorado.co");
        party.AddPhone("3001234567", PhoneType.WHATSAPP, "+57", isPrimary: true);

        var supplier = Supplier.Create(Guid.NewGuid(), party.Id, RiskLevel.MEDIUM);

        Assert.Equal("NIT", docType.Code);
        Assert.Equal("contacto@eldorado.co", party.Email);
        Assert.Single(party.Phones);
        Assert.Equal(RiskLevel.MEDIUM, supplier.RiskLevel);

        Assert.Throws<DomainException>(() => Currency.Create("", "Invalid", CurrencyType.FIAT));
        Assert.Throws<DomainException>(() => RefreshToken.Create(Guid.NewGuid(), "hash", DateTimeOffset.UtcNow.AddMinutes(-5)));
    }

    [Fact]
    public void Delivery_ShouldCalculateDensityPurity_DetectXrfAnomalies_AndGuardApprovedRejection()
    {
        var companyId = Guid.NewGuid();
        var supplierId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var wetWeight = 100m;
        var dryWeight = 93.60m;
        var expectedPurity = Math.Round(
            Math.Abs(((wetWeight - dryWeight) * 23.03m / wetWeight) - 2.192m),
            4,
            MidpointRounding.AwayFromZero);

        var densityDelivery = Delivery.Create(companyId, supplierId, wetWeight, dryWeight, DeliveryMethod.DENSITY, userId);
        Assert.Equal(expectedPurity, densityDelivery.CalculatedPurity);

        densityDelivery.Approve(userId);
        Assert.Equal(DeliveryStatus.APPROVED, densityDelivery.Status);
        Assert.Equal(expectedPurity, densityDelivery.FinalPurity);

        var rejectApprovedEx = Assert.Throws<DomainException>(() => densityDelivery.Reject());
        Assert.Equal(DomainErrorType.Conflict, rejectApprovedEx.ErrorType);
        Assert.Equal("delivery.cannot_reject_approved", rejectApprovedEx.Code);

        var xrfDelivery = Delivery.Create(companyId, supplierId, 120m, 120m, DeliveryMethod.XRF, userId);
        var r1 = xrfDelivery.RecordXrfReading(88.40m, 9.10m, 2.50m, userId);
        var r2 = xrfDelivery.RecordXrfReading(88.60m, 9.00m, 2.40m, userId);
        var r3 = xrfDelivery.RecordXrfReading(74.00m, 15.00m, 11.00m, userId); // > 2.00% deviation -> anomaly

        Assert.False(r1.IsAnomaly);
        Assert.False(r2.IsAnomaly);
        Assert.True(r3.IsAnomaly);
        Assert.Equal(88.5000m, xrfDelivery.CalculatedPurity);
    }

    [Fact]
    public void PurchaseClosure_ShouldEnforceApprovedDelivery_ValidatePct_AndCalculateAmounts()
    {
        var companyId = Guid.NewGuid();
        var supplierId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var cop = Currency.Create("COP", "Peso Colombiano", CurrencyType.FIAT, 2);
        var goldPrice = GoldPrice.Create(companyId, 2650m, 4150m, "LBMA", priceCopGram: 350000m, createdBy: userId);

        var delivery = Delivery.Create(companyId, supplierId, 100m, 100m, DeliveryMethod.XRF, userId);
        delivery.RecordXrfReading(85.00m, 10.00m, 5.00m, userId);

        // Cannot create closure before delivery is APPROVED
        Assert.Throws<DomainException>(() =>
            PurchaseClosure.CreateFromDelivery(delivery, goldPrice, cop, 95m, userId));

        delivery.Approve(userId);

        // Domain validation on purchasePct (must be > 0 and <= 100)
        Assert.Throws<DomainException>(() =>
            PurchaseClosure.CreateFromDelivery(delivery, goldPrice, cop, 0m, userId));
        Assert.Throws<DomainException>(() =>
            PurchaseClosure.CreateFromDelivery(delivery, goldPrice, cop, 100.01m, userId));

        // FluentValidation check on purchasePct
        var validator = new CreatePurchaseClosureValidator();
        Assert.False(validator.Validate(new CreatePurchaseClosureCommand(delivery.Id, 0m)).IsValid);
        Assert.False(validator.Validate(new CreatePurchaseClosureCommand(delivery.Id, 105m)).IsValid);
        Assert.True(validator.Validate(new CreatePurchaseClosureCommand(delivery.Id, 94m)).IsValid);

        // 100g * 85% = 85.0000 fine grams; 85 * 350,000 * 94% = 27,965,000.00 COP
        var closure = PurchaseClosure.CreateFromDelivery(delivery, goldPrice, cop, 94m, userId);
        Assert.Equal(85.0000m, closure.FineGrams);
        Assert.Equal(27965000.00m, closure.TotalAmount);
        Assert.Equal(PurchaseClosureStatus.PENDING, closure.Status);

        // Cannot confirm payment before APPROVED
        Assert.Throws<DomainException>(() => closure.ConfirmPayment());

        closure.Approve(userId);
        Assert.Equal(PurchaseClosureStatus.APPROVED, closure.Status);

        // Cannot reject an APPROVED closure
        Assert.Throws<DomainException>(() => closure.Reject());

        closure.ConfirmPayment();
        Assert.Equal(PurchaseClosureStatus.CONFIRMED, closure.Status);
    }
}
