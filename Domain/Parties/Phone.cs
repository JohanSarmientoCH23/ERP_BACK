using ErpMinero.Domain.Common;

namespace ErpMinero.Domain.Parties;

public enum PhoneType
{
    MOBILE = 1,
    WHATSAPP = 2,
    LANDLINE = 3
}

public sealed class Phone : Entity
{
    public Guid PartyId { get; private set; }
    public string CountryCode { get; private set; } = "+57";
    public string Number { get; private set; } = string.Empty;
    public PhoneType PhoneType { get; private set; }
    public bool IsPrimary { get; private set; }
    public bool IsVerified { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public Party? Party { get; private set; }

    private Phone()
    {
    }

    private Phone(
        Guid id,
        Guid partyId,
        string countryCode,
        string number,
        PhoneType phoneType,
        bool isPrimary,
        bool isVerified,
        DateTimeOffset? createdAt = null)
        : base(id)
    {
        if (partyId == Guid.Empty)
        {
            throw DomainException.Validation("phone.party_required", "PartyId is required.");
        }

        PartyId = partyId;
        SetValues(countryCode, number, phoneType, isPrimary, isVerified);
        CreatedAt = createdAt ?? DateTimeOffset.UtcNow;
    }

    public static Phone Create(
        Guid partyId,
        string number,
        PhoneType phoneType,
        string countryCode = "+57",
        bool isPrimary = false,
        bool isVerified = false,
        Guid? id = null,
        DateTimeOffset? createdAt = null)
    {
        return new Phone(
            id ?? Guid.NewGuid(),
            partyId,
            countryCode,
            number,
            phoneType,
            isPrimary,
            isVerified,
            createdAt);
    }

    public void Update(
        string countryCode,
        string number,
        PhoneType phoneType,
        bool isPrimary,
        bool isVerified)
    {
        SetValues(countryCode, number, phoneType, isPrimary, isVerified);
    }

    internal void SetPrimary(bool isPrimary) => IsPrimary = isPrimary;

    private void SetValues(
        string countryCode,
        string number,
        PhoneType phoneType,
        bool isPrimary,
        bool isVerified)
    {
        var normalizedCountryCode = string.IsNullOrWhiteSpace(countryCode) ? "+57" : countryCode.Trim();
        if (normalizedCountryCode.Length > 10)
        {
            throw DomainException.Validation("phone.invalid_country_code", "Country code cannot exceed 10 characters.");
        }

        if (string.IsNullOrWhiteSpace(number) || number.Trim().Length > 30)
        {
            throw DomainException.Validation("phone.invalid_number", "Phone number is required and cannot exceed 30 characters.");
        }

        if (!Enum.IsDefined(phoneType))
        {
            throw DomainException.Validation("phone.invalid_type", "Phone type must be MOBILE, WHATSAPP, or LANDLINE.");
        }

        CountryCode = normalizedCountryCode;
        Number = number.Trim();
        PhoneType = phoneType;
        IsPrimary = isPrimary;
        IsVerified = isVerified;
    }
}
