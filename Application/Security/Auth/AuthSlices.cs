using ErpMinero.Application.Common.Interfaces;
using ErpMinero.Application.Security.Common;
using ErpMinero.Domain.Common;
using ErpMinero.Domain.Security;
using FluentValidation;
using Mediator;

namespace ErpMinero.Application.Security.Auth;

public sealed record LoginCommand(string Email, string Password) : ICommand<AuthTokensResult>;

public sealed class LoginValidator : AbstractValidator<LoginCommand>
{
    public LoginValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(150);
        RuleFor(x => x.Password).NotEmpty().MaximumLength(128);
    }
}

public sealed class LoginHandler(
    IUnitOfWork unitOfWork,
    IPasswordHasher passwordHasher,
    ITokenService tokenService) : ICommandHandler<LoginCommand, AuthTokensResult>
{
    public async ValueTask<AuthTokensResult> Handle(LoginCommand command, CancellationToken ct)
    {
        var normalizedEmail = command.Email.Trim().ToLowerInvariant();
        var user = await unitOfWork.Users.GetByEmailWithRolesAsync(normalizedEmail, ct);

        if (user is null || !passwordHasher.VerifyPassword(command.Password, user.PasswordHash))
        {
            throw DomainException.Unauthorized("auth.invalid_credentials", "Invalid email or password.");
        }

        if (!user.IsActive || user.DeletedAt.HasValue)
        {
            throw DomainException.Forbidden("auth.user_inactive", "User account is inactive.");
        }

        if (user.Company is not null && (!user.Company.IsActive || user.Company.DeletedAt.HasValue))
        {
            throw DomainException.Forbidden("auth.company_inactive", "Company account is inactive.");
        }

        var accessToken = tokenService.GenerateAccessToken(user.ToTokenContext());
        var refreshToken = tokenService.GenerateRefreshToken();

        var refreshTokenEntity = RefreshToken.Create(
            user.Id,
            refreshToken.TokenHash,
            refreshToken.ExpiresAt);

        await unitOfWork.RefreshTokens.AddAsync(refreshTokenEntity, ct);
        await unitOfWork.SaveChangesAsync(ct);

        return new AuthTokensResult(
            accessToken.AccessToken,
            accessToken.ExpiresAt,
            refreshToken.RawToken,
            refreshToken.ExpiresAt,
            user.ToCurrentUserResult());
    }
}

public sealed record RefreshTokenCommand(string RefreshToken) : ICommand<AuthTokensResult>;

public sealed class RefreshTokenValidator : AbstractValidator<RefreshTokenCommand>
{
    public RefreshTokenValidator()
    {
        RuleFor(x => x.RefreshToken).NotEmpty();
    }
}

public sealed class RefreshTokenHandler(
    IUnitOfWork unitOfWork,
    ITokenService tokenService) : ICommandHandler<RefreshTokenCommand, AuthTokensResult>
{
    public async ValueTask<AuthTokensResult> Handle(RefreshTokenCommand command, CancellationToken ct)
    {
        var tokenHash = tokenService.HashRefreshToken(command.RefreshToken);
        var existingToken = await unitOfWork.RefreshTokens.GetByTokenHashWithUserAsync(tokenHash, ct);

        if (existingToken is null || existingToken.User is null)
        {
            throw DomainException.Unauthorized("auth.invalid_refresh_token", "Invalid refresh token.");
        }

        if (existingToken.IsRevoked)
        {
            await unitOfWork.RefreshTokens.RevokeAllActiveByUserAsync(existingToken.UserId, DateTimeOffset.UtcNow, ct);
            await unitOfWork.SaveChangesAsync(ct);
            throw DomainException.Unauthorized("auth.refresh_token_reused", "Refresh token has already been revoked.");
        }

        if (existingToken.IsExpired())
        {
            existingToken.Revoke();
            await unitOfWork.SaveChangesAsync(ct);
            throw DomainException.Unauthorized("auth.refresh_token_expired", "Refresh token has expired.");
        }

        var user = existingToken.User;
        if (!user.IsActive || user.DeletedAt.HasValue)
        {
            throw DomainException.Forbidden("auth.user_inactive", "User account is inactive.");
        }

        var nextRefresh = tokenService.GenerateRefreshToken();
        var nextRefreshEntity = RefreshToken.Create(
            user.Id,
            nextRefresh.TokenHash,
            nextRefresh.ExpiresAt);

        existingToken.Revoke(replacedByTokenId: nextRefreshEntity.Id);
        await unitOfWork.RefreshTokens.AddAsync(nextRefreshEntity, ct);

        var accessToken = tokenService.GenerateAccessToken(user.ToTokenContext());
        await unitOfWork.SaveChangesAsync(ct);

        return new AuthTokensResult(
            accessToken.AccessToken,
            accessToken.ExpiresAt,
            nextRefresh.RawToken,
            nextRefresh.ExpiresAt,
            user.ToCurrentUserResult());
    }
}

public sealed record LogoutCommand(string? RefreshToken, bool RevokeAllSessions = false) : ICommand<Unit>;

public sealed class LogoutHandler(
    IUnitOfWork unitOfWork,
    ITokenService tokenService,
    ICurrentUser currentUser) : ICommandHandler<LogoutCommand, Unit>
{
    public async ValueTask<Unit> Handle(LogoutCommand command, CancellationToken ct)
    {
        if (command.RevokeAllSessions)
        {
            if (currentUser.UserId is null)
            {
                throw DomainException.Unauthorized("auth.unauthenticated", "Authentication is required.");
            }

            await unitOfWork.RefreshTokens.RevokeAllActiveByUserAsync(currentUser.UserId.Value, DateTimeOffset.UtcNow, ct);
            await unitOfWork.SaveChangesAsync(ct);
            return Unit.Value;
        }

        if (!string.IsNullOrWhiteSpace(command.RefreshToken))
        {
            var hash = tokenService.HashRefreshToken(command.RefreshToken);
            var stored = await unitOfWork.RefreshTokens.GetByTokenHashWithUserAsync(hash, ct);
            if (stored is not null && !stored.IsRevoked)
            {
                stored.Revoke();
                await unitOfWork.SaveChangesAsync(ct);
            }
        }

        return Unit.Value;
    }
}

public sealed record ChangePasswordCommand(string CurrentPassword, string NewPassword) : ICommand<Unit>;

public sealed class ChangePasswordValidator : AbstractValidator<ChangePasswordCommand>
{
    public ChangePasswordValidator()
    {
        RuleFor(x => x.CurrentPassword).NotEmpty();
        RuleFor(x => x.NewPassword)
            .NotEmpty()
            .MinimumLength(8)
            .MaximumLength(128)
            .NotEqual(x => x.CurrentPassword)
            .WithMessage("New password must be different from current password.");
    }
}

public sealed class ChangePasswordHandler(
    IUnitOfWork unitOfWork,
    IPasswordHasher passwordHasher,
    ICurrentUser currentUser) : ICommandHandler<ChangePasswordCommand, Unit>
{
    public async ValueTask<Unit> Handle(ChangePasswordCommand command, CancellationToken ct)
    {
        if (currentUser.UserId is null)
        {
            throw DomainException.Unauthorized("auth.unauthenticated", "Authentication is required.");
        }

        var user = await unitOfWork.Users.GetByIdAsync(currentUser.UserId.Value, ct)
            ?? throw DomainException.NotFound("user.not_found", "Authenticated user was not found.");

        if (!passwordHasher.VerifyPassword(command.CurrentPassword, user.PasswordHash))
        {
            throw DomainException.Validation("auth.invalid_current_password", "Current password is incorrect.");
        }

        user.ChangePasswordHash(passwordHasher.HashPassword(command.NewPassword));
        await unitOfWork.RefreshTokens.RevokeAllActiveByUserAsync(user.Id, DateTimeOffset.UtcNow, ct);
        await unitOfWork.SaveChangesAsync(ct);

        return Unit.Value;
    }
}

public sealed record GetCurrentUserQuery : IQuery<CurrentUserResult>;

public sealed class GetCurrentUserHandler(
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser) : IQueryHandler<GetCurrentUserQuery, CurrentUserResult>
{
    public async ValueTask<CurrentUserResult> Handle(GetCurrentUserQuery query, CancellationToken ct)
    {
        if (currentUser.UserId is null)
        {
            throw DomainException.Unauthorized("auth.unauthenticated", "Authentication is required.");
        }

        var user = await unitOfWork.Users.GetByIdWithRolesAsync(currentUser.UserId.Value, ct)
            ?? throw DomainException.NotFound("user.not_found", "User was not found.");

        return user.ToCurrentUserResult();
    }
}
