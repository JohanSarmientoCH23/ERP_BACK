using ErpMinero.Application.Common.Interfaces;
using ErpMinero.Application.Security.Common;
using ErpMinero.Domain.Common;
using ErpMinero.Domain.Security;
using FluentValidation;
using Mediator;

namespace ErpMinero.Application.Security.Users;

public sealed record GetUsersQuery(Guid? CompanyId = null, string? Search = null) : IQuery<IReadOnlyList<UserDetailResult>>;

public sealed class GetUsersHandler(
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser) : IQueryHandler<GetUsersQuery, IReadOnlyList<UserDetailResult>>
{
    public async ValueTask<IReadOnlyList<UserDetailResult>> Handle(GetUsersQuery query, CancellationToken ct)
    {
        var targetCompanyId = ResolveCompanyScope(currentUser, query.CompanyId);
        var users = await unitOfWork.Users.ListByCompanyAsync(targetCompanyId, query.Search, ct);
        return users.Select(u => u.ToDetailResult()).ToList();
    }

    internal static Guid ResolveCompanyScope(ICurrentUser currentUser, Guid? requestedCompanyId)
    {
        if (currentUser.CompanyId is null)
        {
            throw DomainException.Unauthorized("auth.unauthenticated", "Authentication is required.");
        }

        if (requestedCompanyId.HasValue && requestedCompanyId.Value != currentUser.CompanyId.Value)
        {
            if (!currentUser.IsInRole(SystemRoles.SuperAdmin))
            {
                throw DomainException.Forbidden("user.cross_company_forbidden", "Cannot access users from another company.");
            }

            return requestedCompanyId.Value;
        }

        return currentUser.CompanyId.Value;
    }
}

public sealed record GetUserByIdQuery(Guid UserId) : IQuery<UserDetailResult>;

public sealed class GetUserByIdHandler(
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser) : IQueryHandler<GetUserByIdQuery, UserDetailResult>
{
    public async ValueTask<UserDetailResult> Handle(GetUserByIdQuery query, CancellationToken ct)
    {
        var user = await unitOfWork.Users.GetByIdWithRolesAsync(query.UserId, ct)
            ?? throw DomainException.NotFound("user.not_found", $"User '{query.UserId}' was not found.");

        EnsureCompanyAccess(currentUser, user.CompanyId);
        return user.ToDetailResult();
    }

    internal static void EnsureCompanyAccess(ICurrentUser currentUser, Guid resourceCompanyId)
    {
        if (currentUser.CompanyId is null)
        {
            throw DomainException.Unauthorized("auth.unauthenticated", "Authentication is required.");
        }

        if (currentUser.CompanyId.Value != resourceCompanyId && !currentUser.IsInRole(SystemRoles.SuperAdmin))
        {
            throw DomainException.Forbidden("user.cross_company_forbidden", "Cannot access resources from another company.");
        }
    }
}

public sealed record CreateUserCommand(
    Guid? CompanyId,
    string Email,
    string Password,
    string FullName,
    IReadOnlyCollection<Guid>? RoleIds) : ICommand<UserDetailResult>;

public sealed class CreateUserValidator : AbstractValidator<CreateUserCommand>
{
    public CreateUserValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(150);
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8).MaximumLength(128);
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(150);
    }
}

public sealed class CreateUserHandler(
    IUnitOfWork unitOfWork,
    IPasswordHasher passwordHasher,
    ICurrentUser currentUser) : ICommandHandler<CreateUserCommand, UserDetailResult>
{
    public async ValueTask<UserDetailResult> Handle(CreateUserCommand command, CancellationToken ct)
    {
        var targetCompanyId = GetUsersHandler.ResolveCompanyScope(currentUser, command.CompanyId);

        if (!await unitOfWork.Companies.ExistsAndActiveAsync(targetCompanyId, ct))
        {
            throw DomainException.NotFound("company.not_found", $"Active company '{targetCompanyId}' was not found.");
        }

        var normalizedEmail = command.Email.Trim().ToLowerInvariant();
        if (await unitOfWork.Users.EmailExistsAsync(normalizedEmail, ct: ct))
        {
            throw DomainException.Conflict("user.email_already_exists", $"Email '{normalizedEmail}' is already registered.");
        }

        var roleIds = (command.RoleIds ?? []).Distinct().ToList();
        if (roleIds.Count > 0)
        {
            var existingRoles = await unitOfWork.Roles.GetByIdsAsync(roleIds, ct);
            if (existingRoles.Count != roleIds.Count)
            {
                throw DomainException.NotFound("role.not_found", "One or more specified roles do not exist.");
            }
        }

        var passwordHash = passwordHasher.HashPassword(command.Password);
        var user = User.Create(targetCompanyId, normalizedEmail, passwordHash, command.FullName);
        user.SetRoles(roleIds);

        await unitOfWork.Users.AddAsync(user, ct);
        await unitOfWork.SaveChangesAsync(ct);

        var reloaded = await unitOfWork.Users.GetByIdWithRolesAsync(user.Id, ct)
            ?? throw DomainException.NotFound("user.not_found", "Created user could not be loaded.");

        return reloaded.ToDetailResult();
    }
}

public sealed record UpdateUserCommand(
    Guid UserId,
    string FullName,
    string Email,
    bool IsActive) : ICommand<UserDetailResult>;

public sealed class UpdateUserValidator : AbstractValidator<UpdateUserCommand>
{
    public UpdateUserValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(150);
    }
}

public sealed class UpdateUserHandler(
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser) : ICommandHandler<UpdateUserCommand, UserDetailResult>
{
    public async ValueTask<UserDetailResult> Handle(UpdateUserCommand command, CancellationToken ct)
    {
        var user = await unitOfWork.Users.GetByIdWithRolesAsync(command.UserId, ct)
            ?? throw DomainException.NotFound("user.not_found", $"User '{command.UserId}' was not found.");

        GetUserByIdHandler.EnsureCompanyAccess(currentUser, user.CompanyId);

        var normalizedEmail = command.Email.Trim().ToLowerInvariant();
        if (await unitOfWork.Users.EmailExistsAsync(normalizedEmail, excludeUserId: user.Id, ct: ct))
        {
            throw DomainException.Conflict("user.email_already_exists", $"Email '{normalizedEmail}' is already in use.");
        }

        user.UpdateProfile(command.FullName, normalizedEmail);
        if (command.IsActive)
        {
            user.Activate();
        }
        else
        {
            if (currentUser.UserId == user.Id)
            {
                throw DomainException.Validation("user.cannot_deactivate_self", "You cannot deactivate your own account.");
            }

            user.Deactivate();
            await unitOfWork.RefreshTokens.RevokeAllActiveByUserAsync(user.Id, DateTimeOffset.UtcNow, ct);
        }

        await unitOfWork.SaveChangesAsync(ct);
        return user.ToDetailResult();
    }
}

public sealed record AssignUserRolesCommand(
    Guid UserId,
    IReadOnlyCollection<Guid> RoleIds) : ICommand<UserDetailResult>;

public sealed class AssignUserRolesValidator : AbstractValidator<AssignUserRolesCommand>
{
    public AssignUserRolesValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.RoleIds).NotNull();
    }
}

public sealed class AssignUserRolesHandler(
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser) : ICommandHandler<AssignUserRolesCommand, UserDetailResult>
{
    public async ValueTask<UserDetailResult> Handle(AssignUserRolesCommand command, CancellationToken ct)
    {
        var user = await unitOfWork.Users.GetByIdWithRolesAsync(command.UserId, ct)
            ?? throw DomainException.NotFound("user.not_found", $"User '{command.UserId}' was not found.");

        GetUserByIdHandler.EnsureCompanyAccess(currentUser, user.CompanyId);

        var distinctRoleIds = command.RoleIds.Distinct().ToList();
        if (distinctRoleIds.Count > 0)
        {
            var roles = await unitOfWork.Roles.GetByIdsAsync(distinctRoleIds, ct);
            if (roles.Count != distinctRoleIds.Count)
            {
                throw DomainException.NotFound("role.not_found", "One or more specified roles do not exist.");
            }
        }

        user.SetRoles(distinctRoleIds);
        await unitOfWork.SaveChangesAsync(ct);

        var reloaded = await unitOfWork.Users.GetByIdWithRolesAsync(user.Id, ct)
            ?? throw DomainException.NotFound("user.not_found", "User was not found.");

        return reloaded.ToDetailResult();
    }
}

public sealed record DeleteUserCommand(Guid UserId) : ICommand<Unit>;

public sealed class DeleteUserHandler(
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser) : ICommandHandler<DeleteUserCommand, Unit>
{
    public async ValueTask<Unit> Handle(DeleteUserCommand command, CancellationToken ct)
    {
        if (currentUser.UserId == command.UserId)
        {
            throw DomainException.Validation("user.cannot_delete_self", "You cannot delete your own account.");
        }

        var user = await unitOfWork.Users.GetByIdAsync(command.UserId, ct)
            ?? throw DomainException.NotFound("user.not_found", $"User '{command.UserId}' was not found.");

        GetUserByIdHandler.EnsureCompanyAccess(currentUser, user.CompanyId);

        user.SoftDelete();
        await unitOfWork.RefreshTokens.RevokeAllActiveByUserAsync(user.Id, DateTimeOffset.UtcNow, ct);
        await unitOfWork.SaveChangesAsync(ct);

        return Unit.Value;
    }
}
