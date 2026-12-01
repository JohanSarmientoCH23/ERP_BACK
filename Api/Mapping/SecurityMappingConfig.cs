using ErpMinero.Api.Contracts.Security;
using ErpMinero.Application.Security.Auth;
using ErpMinero.Application.Security.Common;
using ErpMinero.Application.Security.Roles;
using ErpMinero.Application.Security.Users;
using Mapster;

namespace ErpMinero.Api.Mapping;

public sealed class SecurityMappingConfig : IRegister
{
    public void Register(TypeAdapterConfig config)
    {
        // Requests -> Commands
        config.NewConfig<BootstrapAdminRequest, BootstrapAdminCommand>();
        config.NewConfig<LoginRequest, LoginCommand>();
        config.NewConfig<RefreshTokenRequest, RefreshTokenCommand>();
        config.NewConfig<LogoutRequest, LogoutCommand>();
        config.NewConfig<ChangePasswordRequest, ChangePasswordCommand>();

        config.NewConfig<CreateUserRequest, CreateUserCommand>();
        config.NewConfig<CreateRoleRequest, CreateRoleCommand>();
        config.NewConfig<CreatePermissionRequest, CreatePermissionCommand>();

        // Results -> Responses
        config.NewConfig<CurrentUserResult, CurrentUserResponse>();
        config.NewConfig<AuthTokensResult, AuthTokensResponse>();
        config.NewConfig<RoleSummaryResult, RoleSummaryResponse>();
        config.NewConfig<UserDetailResult, UserDetailResponse>();
        config.NewConfig<PermissionResult, PermissionResponse>();
        config.NewConfig<RoleDetailResult, RoleDetailResponse>();
    }
}
