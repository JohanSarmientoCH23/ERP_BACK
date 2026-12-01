using ErpMinero.Domain.Catalogs;
using ErpMinero.Domain.Common;
using ErpMinero.Domain.Common.ValueObjects;

namespace ErpMinero.Domain.Parties;

public enum PartyType
{
    NATURAL = 1,
    LEGAL = 2
}

public sealed record PhoneSpec(
    string CountryCode,
    string Number,
    PhoneType PhoneType,
    bool IsPrimary,
    bool IsVerified = false);

public sealed class Party : AuditableEntity
{
    private readonly List<Phone> _phones = [];

    public PartyType PartyType { get; private set; }
    public Guid DocumentTypeId { get; private set; }
    public string DocumentNumber { get; private set; } = string.Empty;
    public string LegalName { get; private set; } = string.Empty;
    public string? TradeName { get; private set; }
    public string? Email { get; private set; }

    public DocumentType? DocumentType { get; private set; }
    public IReadOnlyCollection<Phone> Phones => _phones.AsReadOnly();

    private Party()
    {
    }

    private Party(
        Guid id,
        PartyType partyType,
        Guid documentTypeId,
        string documentNumber,
        string legalName,
        string? tradeName,
        string? email,
        DateTimeOffset? now = null)
        : base(id, now)
    {
        SetValues(partyType, documentTypeId, documentNumber, legalName, tradeName, email);
    }

    public static Party Create(
        PartyType partyType,
        Guid documentTypeId,
        string documentNumber,
        string legalName,
        string? tradeName = null,
        string? email = null,
        Guid? id = null,
        DateTimeOffset? now = null)
    {
        return new Party(
            id ?? Guid.NewGuid(),
            partyType,
            documentTypeId,
            documentNumber,
            legalName,
            tradeName,
            email,
            now);
    }

    public void Update(
        PartyType partyType,
        Guid documentTypeId,
        string documentNumber,
        string legalName,
        string? tradeName,
        string? email,
        DateTimeOffset? now = null)
    {
        SetValues(partyType, documentTypeId, documentNumber, legalName, tradeName, email);
        Touch(now);
    }

    public Phone AddPhone(
        string number,
        PhoneType phoneType,
        string countryCode = "+57",
        bool isPrimary = false,
        bool isVerified = false,
        DateTimeOffset? now = null)
    {
        if (isPrimary)
        {
            foreach (var existing in _phones)
            {
                existing.SetPrimary(false);
            }
        }
        else if (_phones.Count == 0)
        {
            isPrimary = true;
        }

        var phone = Phone.Create(Id, number, phoneType, countryCode, isPrimary, isVerified, createdAt: now);
        _phones.Add(phone);
        Touch(now);
        return phone;
    }

    public void ReplacePhones(IEnumerable<PhoneSpec> specs, DateTimeOffset? now = null)
    {
        var list = specs.ToList();
        _phones.Clear();

        var hasExplicitPrimary = list.Any(p => p.IsPrimary);
        for (var i = 0; i < list.Count; i++)
        {
            var spec = list[i];
            var isPrimary = hasExplicitPrimary ? spec.IsPrimary && !_phones.Any(p => p.IsPrimary) : i == 0;
            _phones.Add(Phone.Create(
                Id,
                spec.Number,
                spec.PhoneType,
                spec.CountryCode,
                isPrimary,
                spec.IsVerified,
                createdAt: now));
        }

        Touch(now);
    }

    private void SetValues(
        PartyType partyType,
        Guid documentTypeId,
        string documentNumber,
        string legalName,
        string? tradeName,
        string? email)
    {
        if (!Enum.IsDefined(partyType))
        {
            throw DomainException.Validation("party.invalid_type", "Party type must be NATURAL or LEGAL.");
        }

        if (documentTypeId == Guid.Empty)
        {
            throw DomainException.Validation("party.document_type_required", "DocumentTypeId is required.");
        }

        if (string.IsNullOrWhiteSpace(documentNumber) || documentNumber.Trim().Length > 50)
        {
            throw DomainException.Validation("party.invalid_document_number", "Document number is required and cannot exceed 50 characters.");
        }

        if (string.IsNullOrWhiteSpace(legalName) || legalName.Trim().Length > 180)
        {
            throw DomainException.Validation("party.invalid_legal_name", "Legal name is required and cannot exceed 180 characters.");
        }

        if (!string.IsNullOrWhiteSpace(tradeName) && tradeName.Trim().Length > 180)
        {
            throw DomainException.Validation("party.invalid_trade_name", "Trade name cannot exceed 180 characters.");
        }

        PartyType = partyType;
        DocumentTypeId = documentTypeId;
        DocumentNumber = documentNumber.Trim();
        LegalName = legalName.Trim();
        TradeName = string.IsNullOrWhiteSpace(tradeName) ? null : tradeName.Trim();
        Email = string.IsNullOrWhiteSpace(email) ? null : EmailAddress.Create(email).Value;
    }
}
