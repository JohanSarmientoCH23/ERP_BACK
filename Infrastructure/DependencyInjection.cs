using ErpMinero.Application.Common.Interfaces;
using ErpMinero.Infrastructure.Data;
using ErpMinero.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ErpMinero.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Postgres");

        services.AddDbContext<AppDbContext>(options =>
        {
            options.UseNpgsql(
                connectionString ?? "Host=localhost;Port=5432;Database=erp_minero",
                npgsql =>
                {
                    npgsql.MigrationsHistoryTable("__EFMigrationsHistory", AppDbContext.DefaultSchema);
                });
        });

        services.AddScoped<IUnitOfWork, EfUnitOfWork>();

        services.Configure<JwtOptions>(options =>
        {
            configuration.GetSection(JwtOptions.SectionName).Bind(options);
            var localSigningKey = configuration["LocalAccounts:SigningKey"];
            if (string.IsNullOrWhiteSpace(options.SigningKey) && !string.IsNullOrWhiteSpace(localSigningKey))
            {
                options.SigningKey = localSigningKey;
            }
        });

        services.AddSingleton<IPasswordHasher, BcryptPasswordHasher>();
        services.AddSingleton<ITokenService, JwtTokenService>();

        return services;
    }
}
