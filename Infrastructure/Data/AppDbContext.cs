using ErpMinero.Domain.Catalogs;
using ErpMinero.Domain.Companies;
using ErpMinero.Domain.Parties;
using ErpMinero.Domain.Security;
using Microsoft.EntityFrameworkCore;

namespace ErpMinero.Infrastructure.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public const string DefaultSchema = "production";

    // 1. Geografía y Catálogos Base
    public DbSet<Country> Countries => Set<Country>();
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<City> Cities => Set<City>();
    public DbSet<DocumentType> DocumentTypes => Set<DocumentType>();
    public DbSet<Currency> Currencies => Set<Currency>();
    public DbSet<CryptoNetwork> CryptoNetworks => Set<CryptoNetwork>();

    // 2. Terceros Base y Empresas
    public DbSet<Party> Parties => Set<Party>();
    public DbSet<Company> Companies => Set<Company>();

    // 3. Seguridad, Usuarios y RBAC
    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(DefaultSchema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
