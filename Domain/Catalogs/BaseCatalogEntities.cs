using ErpMinero.Domain.Common;

namespace ErpMinero.Domain.Catalogs;

public sealed class DocumentType : Entity
{
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;

    private DocumentType()
    {
    }

    private DocumentType(Guid id, string code, string name)
        : base(id)
    {
        SetValues(code, name);
    }

    public static DocumentType Create(string code, string name, Guid? id = null)
    {
        return new DocumentType(id ?? Guid.NewGuid(), code, name);
    }

    public void Update(string code, string name)
    {
        SetValues(code, name);
    }

    private void SetValues(string code, string name)
    {
        if (string.IsNullOrWhiteSpace(code) || code.Trim().Length > 20)
        {
            throw DomainException.Validation("document_type.invalid_code", "Document type code is required and cannot exceed 20 characters.");
        }

        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 80)
        {
            throw DomainException.Validation("document_type.invalid_name", "Document type name is required and cannot exceed 80 characters.");
        }

        Code = code.Trim().ToUpperInvariant();
        Name = name.Trim();
    }
}

public sealed class Currency : Entity
{
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public CurrencyType CurrencyType { get; private set; }
    public short Decimals { get; private set; }

    private Currency()
    {
    }

    private Currency(Guid id, string code, string name, CurrencyType currencyType, short decimals)
        : base(id)
    {
        SetValues(code, name, currencyType, decimals);
    }

    public static Currency Create(string code, string name, CurrencyType currencyType, short decimals = 2, Guid? id = null)
    {
        return new Currency(id ?? Guid.NewGuid(), code, name, currencyType, decimals);
    }

    public void Update(string code, string name, CurrencyType currencyType, short decimals)
    {
        SetValues(code, name, currencyType, decimals);
    }

    private void SetValues(string code, string name, CurrencyType currencyType, short decimals)
    {
        if (string.IsNullOrWhiteSpace(code) || code.Trim().Length > 10)
        {
            throw DomainException.Validation("currency.invalid_code", "Currency code is required and cannot exceed 10 characters.");
        }

        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 60)
        {
            throw DomainException.Validation("currency.invalid_name", "Currency name is required and cannot exceed 60 characters.");
        }

        if (!Enum.IsDefined(currencyType))
        {
            throw DomainException.Validation("currency.invalid_type", "Currency type must be FIAT or CRYPTO.");
        }

        if (decimals is < 0 or > 18)
        {
            throw DomainException.Validation("currency.invalid_decimals", "Currency decimals must be between 0 and 18.");
        }

        Code = code.Trim().ToUpperInvariant();
        Name = name.Trim();
        CurrencyType = currencyType;
        Decimals = decimals;
    }
}

public sealed class CryptoNetwork : Entity
{
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;

    private CryptoNetwork()
    {
    }

    private CryptoNetwork(Guid id, string code, string name)
        : base(id)
    {
        SetValues(code, name);
    }

    public static CryptoNetwork Create(string code, string name, Guid? id = null)
    {
        return new CryptoNetwork(id ?? Guid.NewGuid(), code, name);
    }

    public void Update(string code, string name)
    {
        SetValues(code, name);
    }

    private void SetValues(string code, string name)
    {
        if (string.IsNullOrWhiteSpace(code) || code.Trim().Length > 20)
        {
            throw DomainException.Validation("crypto_network.invalid_code", "Crypto network code is required and cannot exceed 20 characters.");
        }

        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 60)
        {
            throw DomainException.Validation("crypto_network.invalid_name", "Crypto network name is required and cannot exceed 60 characters.");
        }

        Code = code.Trim().ToUpperInvariant();
        Name = name.Trim();
    }
}
