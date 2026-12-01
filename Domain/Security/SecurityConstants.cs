namespace ErpMinero.Domain.Security;

public static class SystemRoles
{
    public const string SuperAdmin = "SUPER_ADMIN";
    public const string GeneralManager = "GM";
    public const string Operations = "OPERATIONS";
    public const string Laboratory = "LAB";
    public const string Treasury = "TREASURY";
    public const string Commercial = "COMMERCIAL";
}

public static class SystemPermissions
{
    public const string UsersRead = "users:read";
    public const string UsersManage = "users:manage";
    public const string RolesRead = "roles:read";
    public const string RolesManage = "roles:manage";
    public const string CatalogsRead = "catalogs:read";
    public const string CatalogsManage = "catalogs:manage";
}
