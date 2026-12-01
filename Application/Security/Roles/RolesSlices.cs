using ErpMinero.Application.Common.Interfaces;
using ErpMinero.Application.Security.Common;
using ErpMinero.Domain.Common;
using ErpMinero.Domain.Security;
using FluentValidation;
using Mediator;

namespace ErpMinero.Application.Security.Roles;

public sealed record GetRolesQuery : IQuery<IReadOnlyList<RoleDetailResult>>;

public sealed class GetRolesHandler(IUnitOfWork unitOfWork) : IQueryHandler<GetRolesQuery, IReadOnlyList<RoleDetailResult>>
{
    public async ValueTask<IReadOnlyList<RoleDetailResult>> Handle(GetRolesQuery query, CancellationToken ct)
    {
        var roles = await unitOfWork.Roles.ListWithPermissionsAsync(ct);
        return roles.Select(r => r.ToDetailResult()).ToList();
    }
}

public sealed record GetRoleByIdQuery(Guid RoleId) : IQuery<RoleDetailResult>;

public sealed class GetRoleByIdHandler(IUnitOfWork unitOfWork) : IQueryHandler<GetRoleByIdQuery, RoleDetailResult>
{
    public async ValueTask<RoleDetailResult> Handle(GetRoleByIdQuery query, CancellationToken ct)
    {
        var role = await unitOfWork.Roles.GetByIdWithPermissionsAsync(query.RoleId, ct)
            ?? throw DomainException.NotFound("role.not_found", $"Role '{query.RoleId}' was not found.");

        return role.ToDetailResult();
    }
}

public sealed record CreateRoleCommand(
    string Code,
    string Name,
    string? Description,
    IReadOnlyCollection<Guid>? PermissionIds) : ICommand<RoleDetailResult>;

public sealed class CreateRoleValidator : AbstractValidator<CreateRoleCommand>
{
    public CreateRoleValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50).Matches("^[A-Za-z0-9_]+$");
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
    }
}

public sealed class CreateRoleHandler(IUnitOfWork unitOfWork) : ICommandHandler<CreateRoleCommand, RoleDetailResult>
{
    public async ValueTask<RoleDetailResult> Handle(CreateRoleCommand command, CancellationToken ct)
    {
        var normalizedCode = command.Code.Trim().ToUpperInvariant();
        if (await unitOfWork.Roles.CodeExistsAsync(normalizedCode, ct))
        {
            throw DomainException.Conflict("role.code_already_exists", $"Role code '{normalizedCode}' already exists.");
        }

        var permissionIds = (command.PermissionIds ?? []).Distinct().ToList();
        if (permissionIds.Count > 0)
        {
            var permissions = await unitOfWork.Permissions.GetByIdsAsync(permissionIds, ct);
            if (permissions.Count != permissionIds.Count)
            {
                throw DomainException.NotFound("permission.not_found", "One or more specified permissions do not exist.");
            }
        }

        var role = Role.Create(normalizedCode, command.Name, command.Description);
        role.SetPermissions(permissionIds);

        await unitOfWork.Roles.AddAsync(role, ct);
        await unitOfWork.SaveChangesAsync(ct);

        var reloaded = await unitOfWork.Roles.GetByIdWithPermissionsAsync(role.Id, ct)
            ?? throw DomainException.NotFound("role.not_found", "Created role could not be loaded.");

        return reloaded.ToDetailResult();
    }
}

public sealed record UpdateRoleCommand(
    Guid RoleId,
    string Name,
    string? Description) : ICommand<RoleDetailResult>;

public sealed class UpdateRoleValidator : AbstractValidator<UpdateRoleCommand>
{
    public UpdateRoleValidator()
    {
        RuleFor(x => x.RoleId).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
    }
}

public sealed class UpdateRoleHandler(IUnitOfWork unitOfWork) : ICommandHandler<UpdateRoleCommand, RoleDetailResult>
{
    public async ValueTask<RoleDetailResult> Handle(UpdateRoleCommand command, CancellationToken ct)
    {
        var role = await unitOfWork.Roles.GetByIdWithPermissionsAsync(command.RoleId, ct)
            ?? throw DomainException.NotFound("role.not_found", $"Role '{command.RoleId}' was not found.");

        role.Update(command.Name, command.Description);
        await unitOfWork.SaveChangesAsync(ct);

        return role.ToDetailResult();
    }
}

public sealed record AssignRolePermissionsCommand(
    Guid RoleId,
    IReadOnlyCollection<Guid> PermissionIds) : ICommand<RoleDetailResult>;

public sealed class AssignRolePermissionsValidator : AbstractValidator<AssignRolePermissionsCommand>
{
    public AssignRolePermissionsValidator()
    {
        RuleFor(x => x.RoleId).NotEmpty();
        RuleFor(x => x.PermissionIds).NotNull();
    }
}

public sealed class AssignRolePermissionsHandler(IUnitOfWork unitOfWork) : ICommandHandler<AssignRolePermissionsCommand, RoleDetailResult>
{
    public async ValueTask<RoleDetailResult> Handle(AssignRolePermissionsCommand command, CancellationToken ct)
    {
        var role = await unitOfWork.Roles.GetByIdWithPermissionsAsync(command.RoleId, ct)
            ?? throw DomainException.NotFound("role.not_found", $"Role '{command.RoleId}' was not found.");

        var distinctIds = command.PermissionIds.Distinct().ToList();
        if (distinctIds.Count > 0)
        {
            var permissions = await unitOfWork.Permissions.GetByIdsAsync(distinctIds, ct);
            if (permissions.Count != distinctIds.Count)
            {
                throw DomainException.NotFound("permission.not_found", "One or more specified permissions do not exist.");
            }
        }

        role.SetPermissions(distinctIds);
        await unitOfWork.SaveChangesAsync(ct);

        var reloaded = await unitOfWork.Roles.GetByIdWithPermissionsAsync(role.Id, ct)
            ?? throw DomainException.NotFound("role.not_found", "Role was not found.");

        return reloaded.ToDetailResult();
    }
}

public sealed record GetPermissionsQuery(string? Module = null) : IQuery<IReadOnlyList<PermissionResult>>;

public sealed class GetPermissionsHandler(IUnitOfWork unitOfWork) : IQueryHandler<GetPermissionsQuery, IReadOnlyList<PermissionResult>>
{
    public async ValueTask<IReadOnlyList<PermissionResult>> Handle(GetPermissionsQuery query, CancellationToken ct)
    {
        var permissions = await unitOfWork.Permissions.ListAsync(query.Module, ct);
        return permissions
            .Select(p => new PermissionResult(p.Id, p.Code, p.Module, p.Description))
            .ToList();
    }
}

public sealed record CreatePermissionCommand(
    string Code,
    string Module,
    string? Description) : ICommand<PermissionResult>;

public sealed class CreatePermissionValidator : AbstractValidator<CreatePermissionCommand>
{
    public CreatePermissionValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(100).Matches("^[a-z0-9:_-]+$");
        RuleFor(x => x.Module).NotEmpty().MaximumLength(50).Matches("^[a-z0-9_-]+$");
    }
}

public sealed class CreatePermissionHandler(IUnitOfWork unitOfWork) : ICommandHandler<CreatePermissionCommand, PermissionResult>
{
    public async ValueTask<PermissionResult> Handle(CreatePermissionCommand command, CancellationToken ct)
    {
        var normalizedCode = command.Code.Trim().ToLowerInvariant();
        if (await unitOfWork.Permissions.CodeExistsAsync(normalizedCode, ct))
        {
            throw DomainException.Conflict("permission.code_already_exists", $"Permission '{normalizedCode}' already exists.");
        }

        var permission = Permission.Create(normalizedCode, command.Module, command.Description);
        await unitOfWork.Permissions.AddAsync(permission, ct);
        await unitOfWork.SaveChangesAsync(ct);

        return new PermissionResult(permission.Id, permission.Code, permission.Module, permission.Description);
    }
}
