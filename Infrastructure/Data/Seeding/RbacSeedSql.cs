namespace ErpMinero.Infrastructure.Data.Seeding;

public static class RbacSeedSql
{
    public const string UpSql = """
        -- 1. Ensure roles SUPER_ADMIN and OPERATIONS exist
        INSERT INTO production.roles (id, code, name, description)
        VALUES
            ('10000000-0000-4000-8000-000000000001', 'SUPER_ADMIN', 'Super Administrador', 'Full system access across modules and security settings'),
            ('10000000-0000-4000-8000-000000000002', 'OPERATIONS', 'Operaciones', 'Operational management of suppliers, deliveries, and closure registration without financial approval')
        ON CONFLICT (code) DO NOTHING;

        -- 2. Ensure Phase 1, Phase 2, and Phase 3 permissions exist
        INSERT INTO production.permissions (id, code, module, description)
        VALUES
            ('20000000-0000-4000-8000-000000000001', 'users:read', 'security', 'Read company users'),
            ('20000000-0000-4000-8000-000000000002', 'users:manage', 'security', 'Create, update, and deactivate users'),
            ('20000000-0000-4000-8000-000000000003', 'roles:read', 'security', 'Read roles and permissions'),
            ('20000000-0000-4000-8000-000000000004', 'roles:manage', 'security', 'Create and configure roles and permissions'),
            ('20000000-0000-4000-8000-000000000005', 'catalogs:read', 'catalogs', 'Read base catalogs'),
            ('20000000-0000-4000-8000-000000000006', 'catalogs:manage', 'catalogs', 'Manage base catalogs'),
            ('20000000-0000-4000-8000-000000000007', 'suppliers:read', 'suppliers', 'Read suppliers and contact phones'),
            ('20000000-0000-4000-8000-000000000008', 'suppliers:manage', 'suppliers', 'Create, update, and deactivate suppliers'),
            ('20000000-0000-4000-8000-000000000009', 'deliveries:read', 'deliveries', 'Read mineral/gold deliveries and XRF readings'),
            ('20000000-0000-4000-8000-000000000010', 'deliveries:create', 'deliveries', 'Register deliveries and laboratory XRF readings'),
            ('20000000-0000-4000-8000-000000000011', 'deliveries:approve', 'deliveries', 'Approve or reject deliveries'),
            ('20000000-0000-4000-8000-000000000012', 'closures:read', 'closures', 'Read purchase closures and gold prices'),
            ('20000000-0000-4000-8000-000000000013', 'closures:create', 'closures', 'Register gold prices and create purchase closures'),
            ('20000000-0000-4000-8000-000000000014', 'closures:approve', 'closures', 'Approve or reject purchase closures'),
            ('20000000-0000-4000-8000-000000000015', 'closures:confirm', 'closures', 'Confirm payment of approved purchase closures')
        ON CONFLICT (code) DO NOTHING;

        -- 3. Assign ALL permissions to SUPER_ADMIN
        INSERT INTO production.role_permissions (role_id, permission_id)
        SELECT r.id, p.id
        FROM production.roles r
        CROSS JOIN production.permissions p
        WHERE r.code = 'SUPER_ADMIN'
          AND p.code IN (
              'users:read', 'users:manage',
              'roles:read', 'roles:manage',
              'catalogs:read', 'catalogs:manage',
              'suppliers:read', 'suppliers:manage',
              'deliveries:read', 'deliveries:create', 'deliveries:approve',
              'closures:read', 'closures:create', 'closures:approve', 'closures:confirm'
          )
        ON CONFLICT (role_id, permission_id) DO NOTHING;

        -- 4. Assign operational permissions (excluding financial approvals) to OPERATIONS
        INSERT INTO production.role_permissions (role_id, permission_id)
        SELECT r.id, p.id
        FROM production.roles r
        JOIN production.permissions p ON p.code IN (
            'suppliers:read', 'suppliers:manage',
            'deliveries:read', 'deliveries:create',
            'closures:read', 'closures:create'
        )
        WHERE r.code = 'OPERATIONS'
        ON CONFLICT (role_id, permission_id) DO NOTHING;
        """;

    public const string DownSql = """
        DELETE FROM production.permissions
        WHERE code IN (
            'suppliers:read', 'suppliers:manage',
            'deliveries:read', 'deliveries:create', 'deliveries:approve',
            'closures:read', 'closures:create', 'closures:approve', 'closures:confirm'
        );
        """;
}
