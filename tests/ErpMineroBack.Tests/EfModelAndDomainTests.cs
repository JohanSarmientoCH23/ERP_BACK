using ErpMinero.Domain.Catalogs;
using ErpMinero.Domain.Common;
using ErpMinero.Domain.Parties;
using ErpMinero.Domain.Security;
using ErpMinero.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ErpMineroBack.Tests;

public sealed class EfModelAndDomainTests
{
    [Fact]
    public void AppDbContext_ShouldMapAllPhase1TablesToProductionSchema()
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
            "companies",
            "users",
            "roles",
            "permissions",
            "role_permissions",
            "user_roles",
            "refresh_tokens"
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
    public void Currency_And_Party_ShouldValidateInvariants()
    {
        var cop = Currency.Create("cop", "Peso Colombiano", CurrencyType.FIAT, 2);
        Assert.Equal("COP", cop.Code);

        var docType = DocumentType.Create("nit", "NIT");
        var party = Party.Create(PartyType.LEGAL, docType.Id, "900123456-7", "Minera El Dorado S.A.S.", "El Dorado", "CONTACTO@eldorado.co");

        Assert.Equal("NIT", docType.Code);
        Assert.Equal("contacto@eldorado.co", party.Email);

        Assert.Throws<DomainException>(() => Currency.Create("", "Invalid", CurrencyType.FIAT));
        Assert.Throws<DomainException>(() => RefreshToken.Create(Guid.NewGuid(), "hash", DateTimeOffset.UtcNow.AddMinutes(-5)));
    }
}
