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

    public const string SuppliersRead = "suppliers:read";
    public const string SuppliersManage = "suppliers:manage";

    public const string DeliveriesRead = "deliveries:read";
    public const string DeliveriesCreate = "deliveries:create";
    public const string DeliveriesApprove = "deliveries:approve";

    public const string ClosuresRead = "closures:read";
    public const string ClosuresCreate = "closures:create";
    public const string ClosuresApprove = "closures:approve";
    public const string ClosuresConfirm = "closures:confirm";
}
