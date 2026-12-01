using ErpMinero.Domain.Common;

namespace ErpMinero.Domain.Catalogs;

public enum CurrencyType
{
    FIAT = 1,
    CRYPTO = 2
}

public sealed class Country : Entity
{
    private readonly List<Department> _departments = [];

    public string IsoCode { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string PhonePrefix { get; private set; } = string.Empty;

    public IReadOnlyCollection<Department> Departments => _departments.AsReadOnly();

    private Country()
    {
    }

    private Country(Guid id, string isoCode, string name, string phonePrefix)
        : base(id)
    {
        SetValues(isoCode, name, phonePrefix);
    }

    public static Country Create(string isoCode, string name, string phonePrefix, Guid? id = null)
    {
        return new Country(id ?? Guid.NewGuid(), isoCode, name, phonePrefix);
    }

    public void Update(string isoCode, string name, string phonePrefix)
    {
        SetValues(isoCode, name, phonePrefix);
    }

    private void SetValues(string isoCode, string name, string phonePrefix)
    {
        if (string.IsNullOrWhiteSpace(isoCode))
        {
            throw DomainException.Validation("country.iso_code_required", "Country ISO code is required.");
        }

        var normalizedIso = isoCode.Trim().ToUpperInvariant();
        if (normalizedIso.Length > 3)
        {
            throw DomainException.Validation("country.iso_code_length", "Country ISO code cannot exceed 3 characters.");
        }

        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 100)
        {
            throw DomainException.Validation("country.invalid_name", "Country name is required and cannot exceed 100 characters.");
        }

        if (string.IsNullOrWhiteSpace(phonePrefix) || phonePrefix.Trim().Length > 10)
        {
            throw DomainException.Validation("country.invalid_phone_prefix", "Phone prefix is required and cannot exceed 10 characters.");
        }

        IsoCode = normalizedIso;
        Name = name.Trim();
        PhonePrefix = phonePrefix.Trim();
    }
}

public sealed class Department : Entity
{
    private readonly List<City> _cities = [];

    public Guid CountryId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;

    public Country? Country { get; private set; }
    public IReadOnlyCollection<City> Cities => _cities.AsReadOnly();

    private Department()
    {
    }

    private Department(Guid id, Guid countryId, string code, string name)
        : base(id)
    {
        if (countryId == Guid.Empty)
        {
            throw DomainException.Validation("department.country_required", "CountryId is required.");
        }

        CountryId = countryId;
        SetValues(code, name);
    }

    public static Department Create(Guid countryId, string code, string name, Guid? id = null)
    {
        return new Department(id ?? Guid.NewGuid(), countryId, code, name);
    }

    public void Update(string code, string name)
    {
        SetValues(code, name);
    }

    private void SetValues(string code, string name)
    {
        if (string.IsNullOrWhiteSpace(code) || code.Trim().Length > 20)
        {
            throw DomainException.Validation("department.invalid_code", "Department code is required and cannot exceed 20 characters.");
        }

        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 100)
        {
            throw DomainException.Validation("department.invalid_name", "Department name is required and cannot exceed 100 characters.");
        }

        Code = code.Trim().ToUpperInvariant();
        Name = name.Trim();
    }
}

public sealed class City : Entity
{
    public Guid DepartmentId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;

    public Department? Department { get; private set; }

    private City()
    {
    }

    private City(Guid id, Guid departmentId, string code, string name)
        : base(id)
    {
        if (departmentId == Guid.Empty)
        {
            throw DomainException.Validation("city.department_required", "DepartmentId is required.");
        }

        DepartmentId = departmentId;
        SetValues(code, name);
    }

    public static City Create(Guid departmentId, string code, string name, Guid? id = null)
    {
        return new City(id ?? Guid.NewGuid(), departmentId, code, name);
    }

    public void Update(string code, string name)
    {
        SetValues(code, name);
    }

    private void SetValues(string code, string name)
    {
        if (string.IsNullOrWhiteSpace(code) || code.Trim().Length > 20)
        {
            throw DomainException.Validation("city.invalid_code", "City code is required and cannot exceed 20 characters.");
        }

        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 100)
        {
            throw DomainException.Validation("city.invalid_name", "City name is required and cannot exceed 100 characters.");
        }

        Code = code.Trim().ToUpperInvariant();
        Name = name.Trim();
    }
}
