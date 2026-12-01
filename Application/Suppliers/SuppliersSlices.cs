using ErpMinero.Application.Common;
using ErpMinero.Application.Common.Interfaces;
using ErpMinero.Domain.Catalogs;
using ErpMinero.Domain.Common;
using ErpMinero.Domain.Parties;
using ErpMinero.Domain.Suppliers;
using FluentValidation;
using Mediator;

namespace ErpMinero.Application.Suppliers;

public sealed record SupplierPhoneInput(
    string CountryCode,
    string Number,
    PhoneType PhoneType,
    bool IsPrimary,
    bool IsVerified = false);

public sealed record SupplierPhoneResult(
    Guid Id,
    string CountryCode,
    string Number,
    PhoneType PhoneType,
    bool IsPrimary,
    bool IsVerified,
    DateTimeOffset CreatedAt);

public sealed record SupplierDetailResult(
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
    IReadOnlyList<SupplierPhoneResult> Phones,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

internal static class SupplierMappingExtensions
{
    public static SupplierDetailResult ToDetailResult(this Supplier supplier)
    {
        var party = supplier.Party
            ?? throw DomainException.NotFound("party.not_found", "Supplier party details were not loaded.");

        var phones = party.Phones
            .OrderByDescending(p => p.IsPrimary)
            .ThenBy(p => p.CreatedAt)
            .Select(p => new SupplierPhoneResult(
                p.Id,
                p.CountryCode,
                p.Number,
                p.PhoneType,
                p.IsPrimary,
                p.IsVerified,
                p.CreatedAt))
            .ToList();

        return new SupplierDetailResult(
            supplier.Id,
            supplier.CompanyId,
            party.Id,
            party.PartyType,
            party.DocumentTypeId,
            party.DocumentType?.Code ?? string.Empty,
            party.DocumentNumber,
            party.LegalName,
            party.TradeName,
            party.Email,
            supplier.RiskLevel,
            supplier.IsActive,
            phones,
            supplier.CreatedAt,
            supplier.UpdatedAt);
    }
}

public sealed record GetSuppliersQuery(
    string? Search = null,
    bool? IsActive = null,
    RiskLevel? RiskLevel = null) : IQuery<IReadOnlyList<SupplierDetailResult>>;

public sealed class GetSuppliersHandler(
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser) : IQueryHandler<GetSuppliersQuery, IReadOnlyList<SupplierDetailResult>>
{
    public async ValueTask<IReadOnlyList<SupplierDetailResult>> Handle(GetSuppliersQuery query, CancellationToken ct)
    {
        var companyId = TenantGuard.RequireCompanyId(currentUser);
        var suppliers = await unitOfWork.Suppliers.ListByCompanyAsync(
            companyId,
            query.Search,
            query.IsActive,
            query.RiskLevel,
            ct);

        return suppliers.Select(s => s.ToDetailResult()).ToList();
    }
}

public sealed record GetSupplierByIdQuery(Guid SupplierId) : IQuery<SupplierDetailResult>;

public sealed class GetSupplierByIdHandler(
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser) : IQueryHandler<GetSupplierByIdQuery, SupplierDetailResult>
{
    public async ValueTask<SupplierDetailResult> Handle(GetSupplierByIdQuery query, CancellationToken ct)
    {
        var supplier = await unitOfWork.Suppliers.GetByIdWithPartyAsync(query.SupplierId, ct)
            ?? throw DomainException.NotFound("supplier.not_found", $"Supplier '{query.SupplierId}' was not found.");

        TenantGuard.EnsureSameCompany(currentUser, supplier.CompanyId);
        return supplier.ToDetailResult();
    }
}

public sealed record CreateSupplierCommand(
    PartyType PartyType,
    string DocumentTypeCode,
    string DocumentNumber,
    string LegalName,
    string? TradeName,
    string? Email,
    RiskLevel RiskLevel,
    IReadOnlyList<SupplierPhoneInput>? Phones) : ICommand<SupplierDetailResult>;

public sealed class CreateSupplierValidator : AbstractValidator<CreateSupplierCommand>
{
    public CreateSupplierValidator()
    {
        RuleFor(x => x.PartyType).IsInEnum();
        RuleFor(x => x.DocumentTypeCode).NotEmpty().MaximumLength(20);
        RuleFor(x => x.DocumentNumber).NotEmpty().MaximumLength(50);
        RuleFor(x => x.LegalName).NotEmpty().MaximumLength(180);
        RuleFor(x => x.TradeName).MaximumLength(180);
        RuleFor(x => x.Email).EmailAddress().MaximumLength(150).When(x => !string.IsNullOrWhiteSpace(x.Email));
        RuleFor(x => x.RiskLevel).IsInEnum();
        RuleForEach(x => x.Phones).ChildRules(phone =>
        {
            phone.RuleFor(p => p.CountryCode).NotEmpty().MaximumLength(10);
            phone.RuleFor(p => p.Number).NotEmpty().MaximumLength(30);
            phone.RuleFor(p => p.PhoneType).IsInEnum();
        });
    }
}

public sealed class CreateSupplierHandler(
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser) : ICommandHandler<CreateSupplierCommand, SupplierDetailResult>
{
    private static readonly Dictionary<string, string> StandardDocumentTypeNames = new(StringComparer.OrdinalIgnoreCase)
    {
        ["NIT"] = "Número de Identificación Tributaria",
        ["CC"] = "Cédula de Ciudadanía",
        ["CE"] = "Cédula de Extranjería",
        ["PASAPORTE"] = "Pasaporte",
        ["RUC"] = "Registro Único de Contribuyentes"
    };

    public async ValueTask<SupplierDetailResult> Handle(CreateSupplierCommand command, CancellationToken ct)
    {
        var companyId = TenantGuard.RequireCompanyId(currentUser);
        var docType = await ResolveOrCreateDocumentTypeAsync(unitOfWork, command.DocumentTypeCode, ct);

        var party = await unitOfWork.Parties.GetByDocumentWithPhonesAsync(docType.Id, command.DocumentNumber, ct);
        if (party is null)
        {
            party = Party.Create(
                command.PartyType,
                docType.Id,
                command.DocumentNumber,
                command.LegalName,
                command.TradeName,
                command.Email);

            if (command.Phones is { Count: > 0 })
            {
                party.ReplacePhones(command.Phones.Select(p =>
                    new PhoneSpec(p.CountryCode, p.Number, p.PhoneType, p.IsPrimary, p.IsVerified)));
            }

            await unitOfWork.Parties.AddAsync(party, ct);
        }
        else
        {
            if (await unitOfWork.Suppliers.ExistsByCompanyAndPartyAsync(companyId, party.Id, ct))
            {
                throw DomainException.Conflict(
                    "supplier.already_exists",
                    $"A supplier with document '{docType.Code} {command.DocumentNumber.Trim()}' already exists in this company.");
            }

            party.Update(
                command.PartyType,
                docType.Id,
                command.DocumentNumber,
                command.LegalName,
                command.TradeName,
                command.Email);

            if (command.Phones is { Count: > 0 })
            {
                await unitOfWork.Parties.ReplacePhonesAsync(
                    party,
                    command.Phones.Select(p =>
                        new PhoneSpec(p.CountryCode, p.Number, p.PhoneType, p.IsPrimary, p.IsVerified)),
                    ct);
            }
        }

        var supplier = Supplier.Create(companyId, party.Id, command.RiskLevel);
        await unitOfWork.Suppliers.AddAsync(supplier, ct);
        await unitOfWork.SaveChangesAsync(ct);

        var reloaded = await unitOfWork.Suppliers.GetByIdWithPartyAsync(supplier.Id, ct)
            ?? throw DomainException.NotFound("supplier.not_found", "Created supplier could not be loaded.");

        return reloaded.ToDetailResult();
    }

    internal static async Task<DocumentType> ResolveOrCreateDocumentTypeAsync(
        IUnitOfWork unitOfWork,
        string code,
        CancellationToken ct)
    {
        var normalized = code.Trim().ToUpperInvariant();
        var existing = await unitOfWork.Catalogs.GetDocumentTypeByCodeAsync(normalized, ct);
        if (existing is not null)
        {
            return existing;
        }

        if (StandardDocumentTypeNames.TryGetValue(normalized, out var defaultName))
        {
            var created = DocumentType.Create(normalized, defaultName);
            await unitOfWork.Catalogs.AddDocumentTypeAsync(created, ct);
            return created;
        }

        throw DomainException.NotFound("document_type.not_found", $"Document type '{normalized}' was not found.");
    }
}

public sealed record UpdateSupplierCommand(
    Guid SupplierId,
    PartyType PartyType,
    string DocumentTypeCode,
    string DocumentNumber,
    string LegalName,
    string? TradeName,
    string? Email,
    RiskLevel RiskLevel,
    bool IsActive,
    IReadOnlyList<SupplierPhoneInput>? Phones) : ICommand<SupplierDetailResult>;

public sealed class UpdateSupplierValidator : AbstractValidator<UpdateSupplierCommand>
{
    public UpdateSupplierValidator()
    {
        RuleFor(x => x.SupplierId).NotEmpty();
        RuleFor(x => x.PartyType).IsInEnum();
        RuleFor(x => x.DocumentTypeCode).NotEmpty().MaximumLength(20);
        RuleFor(x => x.DocumentNumber).NotEmpty().MaximumLength(50);
        RuleFor(x => x.LegalName).NotEmpty().MaximumLength(180);
        RuleFor(x => x.TradeName).MaximumLength(180);
        RuleFor(x => x.Email).EmailAddress().MaximumLength(150).When(x => !string.IsNullOrWhiteSpace(x.Email));
        RuleFor(x => x.RiskLevel).IsInEnum();
        RuleForEach(x => x.Phones).ChildRules(phone =>
        {
            phone.RuleFor(p => p.CountryCode).NotEmpty().MaximumLength(10);
            phone.RuleFor(p => p.Number).NotEmpty().MaximumLength(30);
            phone.RuleFor(p => p.PhoneType).IsInEnum();
        });
    }
}

public sealed class UpdateSupplierHandler(
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser) : ICommandHandler<UpdateSupplierCommand, SupplierDetailResult>
{
    public async ValueTask<SupplierDetailResult> Handle(UpdateSupplierCommand command, CancellationToken ct)
    {
        var supplier = await unitOfWork.Suppliers.GetByIdWithPartyAsync(command.SupplierId, ct)
            ?? throw DomainException.NotFound("supplier.not_found", $"Supplier '{command.SupplierId}' was not found.");

        TenantGuard.EnsureSameCompany(currentUser, supplier.CompanyId);

        var party = supplier.Party
            ?? throw DomainException.NotFound("party.not_found", "Supplier party was not found.");

        var docType = await CreateSupplierHandler.ResolveOrCreateDocumentTypeAsync(unitOfWork, command.DocumentTypeCode, ct);

        if (await unitOfWork.Parties.ExistsByDocumentAsync(docType.Id, command.DocumentNumber, excludePartyId: party.Id, ct: ct))
        {
            throw DomainException.Conflict(
                "party.document_already_exists",
                $"Another party with document '{docType.Code} {command.DocumentNumber.Trim()}' already exists.");
        }

        party.Update(
            command.PartyType,
            docType.Id,
            command.DocumentNumber,
            command.LegalName,
            command.TradeName,
            command.Email);

        if (command.Phones is not null)
        {
            await unitOfWork.Parties.ReplacePhonesAsync(
                party,
                command.Phones.Select(p =>
                    new PhoneSpec(p.CountryCode, p.Number, p.PhoneType, p.IsPrimary, p.IsVerified)),
                ct);
        }

        supplier.Update(command.RiskLevel, command.IsActive);
        await unitOfWork.SaveChangesAsync(ct);

        var reloaded = await unitOfWork.Suppliers.GetByIdWithPartyAsync(supplier.Id, ct)
            ?? throw DomainException.NotFound("supplier.not_found", "Supplier could not be loaded.");

        return reloaded.ToDetailResult();
    }
}

public sealed record DeleteSupplierCommand(Guid SupplierId) : ICommand<Unit>;

public sealed class DeleteSupplierHandler(
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser) : ICommandHandler<DeleteSupplierCommand, Unit>
{
    public async ValueTask<Unit> Handle(DeleteSupplierCommand command, CancellationToken ct)
    {
        var supplier = await unitOfWork.Suppliers.GetByIdWithPartyAsync(command.SupplierId, ct)
            ?? throw DomainException.NotFound("supplier.not_found", $"Supplier '{command.SupplierId}' was not found.");

        TenantGuard.EnsureSameCompany(currentUser, supplier.CompanyId);
        supplier.SoftDelete();

        await unitOfWork.SaveChangesAsync(ct);
        return Unit.Value;
    }
}
