using ErpMinero.Domain.Common;
using ErpMinero.Domain.Companies;
using ErpMinero.Domain.Parties;

namespace ErpMinero.Domain.Suppliers;

public enum RiskLevel
{
    LOW = 1,
    MEDIUM = 2,
    HIGH = 3
}

public sealed class Supplier : AuditableEntity
{
    public Guid CompanyId { get; private set; }
    public Guid PartyId { get; private set; }
    public RiskLevel RiskLevel { get; private set; }
    public bool IsActive { get; private set; }

    public Company? Company { get; private set; }
    public Party? Party { get; private set; }

    private Supplier()
    {
    }

    private Supplier(
        Guid id,
        Guid companyId,
        Guid partyId,
        RiskLevel riskLevel,
        bool isActive,
        DateTimeOffset? now = null)
        : base(id, now)
    {
        if (companyId == Guid.Empty)
        {
            throw DomainException.Validation("supplier.company_required", "CompanyId is required.");
        }

        if (partyId == Guid.Empty)
        {
            throw DomainException.Validation("supplier.party_required", "PartyId is required.");
        }

        if (!Enum.IsDefined(riskLevel))
        {
            throw DomainException.Validation("supplier.invalid_risk_level", "Risk level must be LOW, MEDIUM, or HIGH.");
        }

        CompanyId = companyId;
        PartyId = partyId;
        RiskLevel = riskLevel;
        IsActive = isActive;
    }

    public static Supplier Create(
        Guid companyId,
        Guid partyId,
        RiskLevel riskLevel = RiskLevel.LOW,
        bool isActive = true,
        Guid? id = null,
        DateTimeOffset? now = null)
    {
        return new Supplier(
            id ?? Guid.NewGuid(),
            companyId,
            partyId,
            riskLevel,
            isActive,
            now);
    }

    public void Update(RiskLevel riskLevel, bool isActive, DateTimeOffset? now = null)
    {
        if (!Enum.IsDefined(riskLevel))
        {
            throw DomainException.Validation("supplier.invalid_risk_level", "Risk level must be LOW, MEDIUM, or HIGH.");
        }

        RiskLevel = riskLevel;
        IsActive = isActive;
        Touch(now);
    }

    public override void SoftDelete(DateTimeOffset? now = null)
    {
        IsActive = false;
        base.SoftDelete(now);
    }
}
