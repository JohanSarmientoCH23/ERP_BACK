using ErpMinero.Domain.Catalogs;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpMinero.Infrastructure.Data.Configurations;

public sealed class CountryConfiguration : IEntityTypeConfiguration<Country>
{
    public void Configure(EntityTypeBuilder<Country> builder)
    {
        builder.ToTable("countries", AppDbContext.DefaultSchema);

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(x => x.IsoCode)
            .HasColumnName("iso_code")
            .HasMaxLength(3)
            .IsRequired();

        builder.Property(x => x.Name)
            .HasColumnName("name")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.PhonePrefix)
            .HasColumnName("phone_prefix")
            .HasMaxLength(10)
            .IsRequired();

        builder.HasIndex(x => x.IsoCode)
            .IsUnique()
            .HasDatabaseName("ux_countries_iso_code");

        builder.Navigation(x => x.Departments)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

public sealed class DepartmentConfiguration : IEntityTypeConfiguration<Department>
{
    public void Configure(EntityTypeBuilder<Department> builder)
    {
        builder.ToTable("departments", AppDbContext.DefaultSchema);

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(x => x.CountryId)
            .HasColumnName("country_id")
            .IsRequired();

        builder.Property(x => x.Code)
            .HasColumnName("code")
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.Name)
            .HasColumnName("name")
            .HasMaxLength(100)
            .IsRequired();

        builder.HasIndex(x => new { x.CountryId, x.Code })
            .IsUnique()
            .HasDatabaseName("ux_departments_country_id_code");

        builder.HasOne(x => x.Country)
            .WithMany(c => c.Departments)
            .HasForeignKey(x => x.CountryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Navigation(x => x.Cities)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

public sealed class CityConfiguration : IEntityTypeConfiguration<City>
{
    public void Configure(EntityTypeBuilder<City> builder)
    {
        builder.ToTable("cities", AppDbContext.DefaultSchema);

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(x => x.DepartmentId)
            .HasColumnName("department_id")
            .IsRequired();

        builder.Property(x => x.Code)
            .HasColumnName("code")
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.Name)
            .HasColumnName("name")
            .HasMaxLength(100)
            .IsRequired();

        builder.HasIndex(x => new { x.DepartmentId, x.Code })
            .IsUnique()
            .HasDatabaseName("ux_cities_department_id_code");

        builder.HasOne(x => x.Department)
            .WithMany(d => d.Cities)
            .HasForeignKey(x => x.DepartmentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class DocumentTypeConfiguration : IEntityTypeConfiguration<DocumentType>
{
    public void Configure(EntityTypeBuilder<DocumentType> builder)
    {
        builder.ToTable("document_types", AppDbContext.DefaultSchema);

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(x => x.Code)
            .HasColumnName("code")
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.Name)
            .HasColumnName("name")
            .HasMaxLength(80)
            .IsRequired();

        builder.HasIndex(x => x.Code)
            .IsUnique()
            .HasDatabaseName("ux_document_types_code");
    }
}

public sealed class CurrencyConfiguration : IEntityTypeConfiguration<Currency>
{
    public void Configure(EntityTypeBuilder<Currency> builder)
    {
        builder.ToTable("currencies", AppDbContext.DefaultSchema, t =>
        {
            t.HasCheckConstraint("ck_currencies_currency_type", "currency_type IN ('FIAT', 'CRYPTO')");
        });

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(x => x.Code)
            .HasColumnName("code")
            .HasMaxLength(10)
            .IsRequired();

        builder.Property(x => x.Name)
            .HasColumnName("name")
            .HasMaxLength(60)
            .IsRequired();

        builder.Property(x => x.CurrencyType)
            .HasColumnName("currency_type")
            .HasMaxLength(10)
            .HasConversion<string>()
            .IsRequired();

        builder.Property(x => x.Decimals)
            .HasColumnName("decimals")
            .HasColumnType("smallint")
            .HasDefaultValue((short)2)
            .IsRequired();

        builder.HasIndex(x => x.Code)
            .IsUnique()
            .HasDatabaseName("ux_currencies_code");
    }
}

public sealed class CryptoNetworkConfiguration : IEntityTypeConfiguration<CryptoNetwork>
{
    public void Configure(EntityTypeBuilder<CryptoNetwork> builder)
    {
        builder.ToTable("crypto_networks", AppDbContext.DefaultSchema);

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(x => x.Code)
            .HasColumnName("code")
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.Name)
            .HasColumnName("name")
            .HasMaxLength(60)
            .IsRequired();

        builder.HasIndex(x => x.Code)
            .IsUnique()
            .HasDatabaseName("ux_crypto_networks_code");
    }
}
