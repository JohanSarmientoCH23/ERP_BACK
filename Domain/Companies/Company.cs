using ErpMinero.Domain.Catalogs;
using ErpMinero.Domain.Common;
using ErpMinero.Domain.Parties;

namespace ErpMinero.Domain.Companies;

public sealed class Company : AuditableEntity
{
    public Guid PartyId { get; private set; }
    public Guid BaseCurrencyId { get; private set; }
    public bool IsActive { get; private set; }

    public Party? Party { get; private set; }
    public Currency? BaseCurrency { get; private set; }

    private Company()
    {
    }

    private Company(Guid id, Guid partyId, Guid baseCurrencyId, bool isActive, DateTimeOffset? now = null)
        : base(id, now)
    {
        if (partyId == Guid.Empty)
        {
            throw DomainException.Validation("company.party_required", "PartyId is required.");
        }

        if (baseCurrencyId == Guid.Empty)
        {
            throw DomainException.Validation("company.base_currency_required", "BaseCurrencyId is required.");
        }

        PartyId = partyId;
        BaseCurrencyId = baseCurrencyId;
        IsActive = isActive;
    }

    public static Company Create(Guid partyId, Guid baseCurrencyId, bool isActive = true, Guid? id = null, DateTimeOffset? now = null)
    {
        return new Company(id ?? Guid.NewGuid(), partyId, baseCurrencyId, isActive, now);
    }

    public void ChangeBaseCurrency(Guid baseCurrencyId, DateTimeOffset? now = null)
    {
        if (baseCurrencyId == Guid.Empty)
        {
            throw DomainException.Validation("company.base_currency_required", "BaseCurrencyId is required.");
        }

        BaseCurrencyId = baseCurrencyId;
        Touch(now);
    }

    public void Activate(DateTimeOffset? now = null)
    {
        IsActive = true;
        Touch(now);
    }

    public void Deactivate(DateTimeOffset? now = null)
    {
        IsActive = false;
        Touch(now);
    }
}
