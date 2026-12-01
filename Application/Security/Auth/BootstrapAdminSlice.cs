using ErpMinero.Application.Common.Interfaces;
using ErpMinero.Application.Security.Common;
using ErpMinero.Domain.Catalogs;
using ErpMinero.Domain.Common;
using ErpMinero.Domain.Companies;
using ErpMinero.Domain.Parties;
using ErpMinero.Domain.Security;
using FluentValidation;
using Mediator;

namespace ErpMinero.Application.Security.Auth;

public sealed record BootstrapAdminCommand(
    string CompanyNit,
    string CompanyLegalName,
    string? CompanyTradeName,
    string BaseCurrencyCode,
    string AdminEmail,
    string AdminPassword,
    string AdminFullName) : ICommand<AuthTokensResult>;

public sealed class BootstrapAdminValidator : AbstractValidator<BootstrapAdminCommand>
{
    public BootstrapAdminValidator()
    {
        RuleFor(x => x.CompanyNit).NotEmpty().MaximumLength(50);
        RuleFor(x => x.CompanyLegalName).NotEmpty().MaximumLength(180);
        RuleFor(x => x.CompanyTradeName).MaximumLength(180);
        RuleFor(x => x.BaseCurrencyCode).NotEmpty().MaximumLength(10);
        RuleFor(x => x.AdminEmail).NotEmpty().EmailAddress().MaximumLength(150);
        RuleFor(x => x.AdminPassword).NotEmpty().MinimumLength(8).MaximumLength(128);
        RuleFor(x => x.AdminFullName).NotEmpty().MaximumLength(150);
    }
}

public sealed class BootstrapAdminHandler(
    IUnitOfWork unitOfWork,
    IPasswordHasher passwordHasher,
    ITokenService tokenService) : ICommandHandler<BootstrapAdminCommand, AuthTokensResult>
{
    private static readonly (string Code, string Module, string Description)[] DefaultPermissionSpecs =
    [
        (SystemPermissions.UsersRead, "security", "Read company users"),
        (SystemPermissions.UsersManage, "security", "Create, update, and deactivate users"),
        (SystemPermissions.RolesRead, "security", "Read roles and permissions"),
        (SystemPermissions.RolesManage, "security", "Create and configure roles and permissions"),
        (SystemPermissions.CatalogsRead, "catalogs", "Read base catalogs"),
        (SystemPermissions.CatalogsManage, "catalogs", "Manage base catalogs"),
        (SystemPermissions.SuppliersRead, "suppliers", "Read suppliers and contact phones"),
        (SystemPermissions.SuppliersManage, "suppliers", "Create, update, and deactivate suppliers"),
        (SystemPermissions.DeliveriesRead, "deliveries", "Read mineral/gold deliveries and XRF readings"),
        (SystemPermissions.DeliveriesCreate, "deliveries", "Register deliveries and laboratory XRF readings"),
        (SystemPermissions.DeliveriesApprove, "deliveries", "Approve or reject deliveries"),
        (SystemPermissions.ClosuresRead, "closures", "Read purchase closures and gold prices"),
        (SystemPermissions.ClosuresCreate, "closures", "Register gold prices and create purchase closures"),
        (SystemPermissions.ClosuresApprove, "closures", "Approve or reject purchase closures"),
        (SystemPermissions.ClosuresConfirm, "closures", "Confirm payment of approved purchase closures")
    ];

    private static readonly HashSet<string> OperationsPermissionCodes = new(StringComparer.OrdinalIgnoreCase)
    {
        SystemPermissions.SuppliersRead,
        SystemPermissions.SuppliersManage,
        SystemPermissions.DeliveriesRead,
        SystemPermissions.DeliveriesCreate,
        SystemPermissions.ClosuresRead,
        SystemPermissions.ClosuresCreate
    };

    public async ValueTask<AuthTokensResult> Handle(BootstrapAdminCommand command, CancellationToken ct)
    {
        if (await unitOfWork.Users.AnyUsersExistAsync(ct))
        {
            throw DomainException.Conflict(
                "auth.already_bootstrapped",
                "System already has registered users. Bootstrap can only be executed once.");
        }

        var nitDocType = await unitOfWork.Catalogs.GetDocumentTypeByCodeAsync("NIT", ct);
        if (nitDocType is null)
        {
            nitDocType = DocumentType.Create("NIT", "Número de Identificación Tributaria");
            await unitOfWork.Catalogs.AddDocumentTypeAsync(nitDocType, ct);
        }

        var currencyCode = command.BaseCurrencyCode.Trim().ToUpperInvariant();
        var baseCurrency = await unitOfWork.Catalogs.GetCurrencyByCodeAsync(currencyCode, ct);
        if (baseCurrency is null)
        {
            var isCrypto = currencyCode is "USDT" or "BTC" or "ETH";
            baseCurrency = Currency.Create(
                currencyCode,
                currencyCode == "COP" ? "Peso Colombiano" : currencyCode,
                isCrypto ? CurrencyType.CRYPTO : CurrencyType.FIAT,
                decimals: isCrypto ? (short)6 : (short)2);
            await unitOfWork.Catalogs.AddCurrencyAsync(baseCurrency, ct);
        }

        var party = Party.Create(
            PartyType.LEGAL,
            nitDocType.Id,
            command.CompanyNit,
            command.CompanyLegalName,
            command.CompanyTradeName,
            command.AdminEmail);
        await unitOfWork.Parties.AddAsync(party, ct);

        var company = Company.Create(party.Id, baseCurrency.Id);
        await unitOfWork.Companies.AddAsync(company, ct);

        var permissions = new List<Permission>();
        foreach (var (code, module, description) in DefaultPermissionSpecs)
        {
            var existingPermission = await unitOfWork.Permissions.GetByCodeAsync(code, ct);
            if (existingPermission is null)
            {
                existingPermission = Permission.Create(code, module, description);
                await unitOfWork.Permissions.AddAsync(existingPermission, ct);
            }

            permissions.Add(existingPermission);
        }

        var superAdminRole = await unitOfWork.Roles.GetByCodeAsync(SystemRoles.SuperAdmin, ct);
        if (superAdminRole is null)
        {
            superAdminRole = Role.Create(
                SystemRoles.SuperAdmin,
                "Super Administrador",
                "Full system access across modules and security settings");
            await unitOfWork.Roles.AddAsync(superAdminRole, ct);
        }

        foreach (var permission in permissions)
        {
            superAdminRole.AssignPermission(permission.Id);
        }

        var operationsRole = await unitOfWork.Roles.GetByCodeAsync(SystemRoles.Operations, ct);
        if (operationsRole is null)
        {
            operationsRole = Role.Create(
                SystemRoles.Operations,
                "Operaciones",
                "Operational management of suppliers, deliveries, and closure registration without financial approval");
            await unitOfWork.Roles.AddAsync(operationsRole, ct);
        }

        foreach (var permission in permissions.Where(p => OperationsPermissionCodes.Contains(p.Code)))
        {
            operationsRole.AssignPermission(permission.Id);
        }

        var passwordHash = passwordHasher.HashPassword(command.AdminPassword);
        var adminUser = User.Create(
            company.Id,
            command.AdminEmail,
            passwordHash,
            command.AdminFullName);
        adminUser.AssignRole(superAdminRole.Id);
        await unitOfWork.Users.AddAsync(adminUser, ct);

        var generatedRefresh = tokenService.GenerateRefreshToken();
        var refreshEntity = RefreshToken.Create(
            adminUser.Id,
            generatedRefresh.TokenHash,
            generatedRefresh.ExpiresAt);
        await unitOfWork.RefreshTokens.AddAsync(refreshEntity, ct);

        await unitOfWork.SaveChangesAsync(ct);

        var roleList = new List<string> { superAdminRole.Code };
        var permList = permissions.Select(p => p.Code).OrderBy(c => c).ToList();
        var accessToken = tokenService.GenerateAccessToken(new TokenUserContext(
            adminUser.Id,
            company.Id,
            adminUser.Email,
            adminUser.FullName,
            roleList,
            permList));

        return new AuthTokensResult(
            accessToken.AccessToken,
            accessToken.ExpiresAt,
            generatedRefresh.RawToken,
            generatedRefresh.ExpiresAt,
            new CurrentUserResult(
                adminUser.Id,
                company.Id,
                adminUser.Email,
                adminUser.FullName,
                adminUser.IsActive,
                roleList,
                permList));
    }
}
