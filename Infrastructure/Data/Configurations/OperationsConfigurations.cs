using ErpMinero.Domain.Operations;
using ErpMinero.Domain.Pricing;
using ErpMinero.Domain.Suppliers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpMinero.Infrastructure.Data.Configurations;

public sealed class SupplierConfiguration : IEntityTypeConfiguration<Supplier>
{
    public void Configure(EntityTypeBuilder<Supplier> builder)
    {
        builder.ToTable("suppliers", AppDbContext.DefaultSchema, t =>
        {
            t.HasCheckConstraint("ck_suppliers_risk_level", "risk_level IN ('LOW', 'MEDIUM', 'HIGH')");
        });

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(x => x.CompanyId)
            .HasColumnName("company_id")
            .IsRequired();

        builder.Property(x => x.PartyId)
            .HasColumnName("party_id")
            .IsRequired();

        builder.Property(x => x.RiskLevel)
            .HasColumnName("risk_level")
            .HasMaxLength(10)
            .HasConversion<string>()
            .HasDefaultValue(RiskLevel.LOW)
            .HasSentinel((RiskLevel)0)
            .IsRequired();

        builder.Property(x => x.IsActive)
            .HasColumnName("is_active")
            .HasDefaultValue(true)
            .IsRequired();

        builder.Property(x => x.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("timestamptz")
            .HasDefaultValueSql("NOW()")
            .IsRequired();

        builder.Property(x => x.UpdatedAt)
            .HasColumnName("updated_at")
            .HasColumnType("timestamptz")
            .HasDefaultValueSql("NOW()")
            .IsRequired();

        builder.Property(x => x.DeletedAt)
            .HasColumnName("deleted_at")
            .HasColumnType("timestamptz");

        builder.HasIndex(x => new { x.CompanyId, x.PartyId })
            .IsUnique()
            .HasDatabaseName("ux_suppliers_company_id_party_id");

        builder.HasOne(x => x.Company)
            .WithMany()
            .HasForeignKey(x => x.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Party)
            .WithMany()
            .HasForeignKey(x => x.PartyId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasQueryFilter(x => x.DeletedAt == null);
    }
}

public sealed class GoldPriceConfiguration : IEntityTypeConfiguration<GoldPrice>
{
    public void Configure(EntityTypeBuilder<GoldPrice> builder)
    {
        builder.ToTable("gold_prices", AppDbContext.DefaultSchema, t =>
        {
            t.HasCheckConstraint("ck_gold_prices_price_usd_oz", "price_usd_oz > 0");
            t.HasCheckConstraint("ck_gold_prices_exchange_rate_cop", "exchange_rate_cop > 0");
            t.HasCheckConstraint("ck_gold_prices_price_cop_gram", "price_cop_gram > 0");
        });

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(x => x.CompanyId)
            .HasColumnName("company_id")
            .IsRequired();

        builder.Property(x => x.PriceUsdOz)
            .HasColumnName("price_usd_oz")
            .HasPrecision(18, 4)
            .IsRequired();

        builder.Property(x => x.ExchangeRateCop)
            .HasColumnName("exchange_rate_cop")
            .HasPrecision(18, 4)
            .IsRequired();

        builder.Property(x => x.PriceCopGram)
            .HasColumnName("price_cop_gram")
            .HasPrecision(18, 4)
            .IsRequired();

        builder.Property(x => x.Source)
            .HasColumnName("source")
            .HasMaxLength(80)
            .IsRequired();

        builder.Property(x => x.EffectiveAt)
            .HasColumnName("effective_at")
            .HasColumnType("timestamptz")
            .HasDefaultValueSql("NOW()")
            .IsRequired();

        builder.Property(x => x.CreatedBy)
            .HasColumnName("created_by");

        builder.HasIndex(x => new { x.CompanyId, x.EffectiveAt })
            .HasDatabaseName("ix_gold_prices_company_id_effective_at");

        builder.HasOne(x => x.Company)
            .WithMany()
            .HasForeignKey(x => x.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.CreatedByUser)
            .WithMany()
            .HasForeignKey(x => x.CreatedBy)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasQueryFilter(x => x.Company!.DeletedAt == null);
    }
}

public sealed class DeliveryConfiguration : IEntityTypeConfiguration<Delivery>
{
    public void Configure(EntityTypeBuilder<Delivery> builder)
    {
        builder.ToTable("deliveries", AppDbContext.DefaultSchema, t =>
        {
            t.HasCheckConstraint("ck_deliveries_wet_weight_g", "wet_weight_g > 0");
            t.HasCheckConstraint("ck_deliveries_dry_weight_g", "dry_weight_g > 0 AND dry_weight_g <= wet_weight_g");
            t.HasCheckConstraint("ck_deliveries_calculated_purity", "calculated_purity IS NULL OR (calculated_purity >= 0 AND calculated_purity <= 100)");
            t.HasCheckConstraint("ck_deliveries_final_purity", "final_purity IS NULL OR (final_purity >= 0 AND final_purity <= 100)");
            t.HasCheckConstraint("ck_deliveries_method", "method IN ('DENSITY', 'XRF')");
            t.HasCheckConstraint("ck_deliveries_status", "status IN ('PENDING', 'APPROVED', 'REJECTED')");
        });

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(x => x.CompanyId)
            .HasColumnName("company_id")
            .IsRequired();

        builder.Property(x => x.SupplierId)
            .HasColumnName("supplier_id")
            .IsRequired();

        builder.Property(x => x.WetWeightG)
            .HasColumnName("wet_weight_g")
            .HasPrecision(18, 4)
            .IsRequired();

        builder.Property(x => x.DryWeightG)
            .HasColumnName("dry_weight_g")
            .HasPrecision(18, 4)
            .IsRequired();

        builder.Property(x => x.CalculatedPurity)
            .HasColumnName("calculated_purity")
            .HasPrecision(7, 4);

        builder.Property(x => x.FinalPurity)
            .HasColumnName("final_purity")
            .HasPrecision(7, 4);

        builder.Property(x => x.Method)
            .HasColumnName("method")
            .HasMaxLength(15)
            .HasConversion<string>()
            .IsRequired();

        builder.Property(x => x.Status)
            .HasColumnName("status")
            .HasMaxLength(20)
            .HasConversion<string>()
            .HasDefaultValue(DeliveryStatus.PENDING)
            .HasSentinel((DeliveryStatus)0)
            .IsRequired();

        builder.Property(x => x.ApprovedBy)
            .HasColumnName("approved_by");

        builder.Property(x => x.ApprovedAt)
            .HasColumnName("approved_at")
            .HasColumnType("timestamptz");

        builder.Property(x => x.CreatedBy)
            .HasColumnName("created_by")
            .IsRequired();

        builder.Property(x => x.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("timestamptz")
            .HasDefaultValueSql("NOW()")
            .IsRequired();

        builder.Property(x => x.UpdatedAt)
            .HasColumnName("updated_at")
            .HasColumnType("timestamptz")
            .HasDefaultValueSql("NOW()")
            .IsRequired();

        builder.Property(x => x.DeletedAt)
            .HasColumnName("deleted_at")
            .HasColumnType("timestamptz");

        builder.HasIndex(x => new { x.CompanyId, x.Status })
            .HasDatabaseName("ix_deliveries_company_id_status");

        builder.HasOne(x => x.Company)
            .WithMany()
            .HasForeignKey(x => x.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Supplier)
            .WithMany()
            .HasForeignKey(x => x.SupplierId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.ApprovedByUser)
            .WithMany()
            .HasForeignKey(x => x.ApprovedBy)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.CreatedByUser)
            .WithMany()
            .HasForeignKey(x => x.CreatedBy)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Navigation(x => x.XrfReadings)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasQueryFilter(x => x.DeletedAt == null);
    }
}

public sealed class XrfReadingConfiguration : IEntityTypeConfiguration<XrfReading>
{
    public void Configure(EntityTypeBuilder<XrfReading> builder)
    {
        builder.ToTable("xrf_readings", AppDbContext.DefaultSchema, t =>
        {
            t.HasCheckConstraint("ck_xrf_readings_reading_order", "reading_order > 0");
            t.HasCheckConstraint("ck_xrf_readings_au_pct", "au_pct >= 0 AND au_pct <= 100");
            t.HasCheckConstraint("ck_xrf_readings_ag_pct", "ag_pct >= 0 AND ag_pct <= 100");
            t.HasCheckConstraint("ck_xrf_readings_cu_pct", "cu_pct >= 0 AND cu_pct <= 100");
        });

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(x => x.DeliveryId)
            .HasColumnName("delivery_id")
            .IsRequired();

        builder.Property(x => x.ReadingOrder)
            .HasColumnName("reading_order")
            .HasColumnType("smallint")
            .IsRequired();

        builder.Property(x => x.AuPct)
            .HasColumnName("au_pct")
            .HasPrecision(7, 4)
            .IsRequired();

        builder.Property(x => x.AgPct)
            .HasColumnName("ag_pct")
            .HasPrecision(7, 4)
            .HasDefaultValue(0m)
            .IsRequired();

        builder.Property(x => x.CuPct)
            .HasColumnName("cu_pct")
            .HasPrecision(7, 4)
            .HasDefaultValue(0m)
            .IsRequired();

        builder.Property(x => x.IsAnomaly)
            .HasColumnName("is_anomaly")
            .HasDefaultValue(false)
            .IsRequired();

        builder.Property(x => x.RecordedBy)
            .HasColumnName("recorded_by")
            .IsRequired();

        builder.Property(x => x.RecordedAt)
            .HasColumnName("recorded_at")
            .HasColumnType("timestamptz")
            .HasDefaultValueSql("NOW()")
            .IsRequired();

        builder.HasOne(x => x.Delivery)
            .WithMany(d => d.XrfReadings)
            .HasForeignKey(x => x.DeliveryId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.RecordedByUser)
            .WithMany()
            .HasForeignKey(x => x.RecordedBy)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasQueryFilter(x => x.Delivery!.DeletedAt == null);
    }
}

public sealed class PurchaseClosureConfiguration : IEntityTypeConfiguration<PurchaseClosure>
{
    public void Configure(EntityTypeBuilder<PurchaseClosure> builder)
    {
        builder.ToTable("purchase_closures", AppDbContext.DefaultSchema, t =>
        {
            t.HasCheckConstraint("ck_purchase_closures_purchase_pct", "purchase_pct > 0 AND purchase_pct <= 100");
            t.HasCheckConstraint("ck_purchase_closures_fine_grams", "fine_grams > 0");
            t.HasCheckConstraint("ck_purchase_closures_total_amount", "total_amount > 0");
            t.HasCheckConstraint("ck_purchase_closures_status", "status IN ('PENDING', 'APPROVED', 'CONFIRMED', 'REJECTED')");
        });

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(x => x.CompanyId)
            .HasColumnName("company_id")
            .IsRequired();

        builder.Property(x => x.DeliveryId)
            .HasColumnName("delivery_id")
            .IsRequired();

        builder.Property(x => x.GoldPriceId)
            .HasColumnName("gold_price_id")
            .IsRequired();

        builder.Property(x => x.PurchasePct)
            .HasColumnName("purchase_pct")
            .HasPrecision(5, 2)
            .IsRequired();

        builder.Property(x => x.FineGrams)
            .HasColumnName("fine_grams")
            .HasPrecision(18, 4)
            .IsRequired();

        builder.Property(x => x.CurrencyId)
            .HasColumnName("currency_id")
            .IsRequired();

        builder.Property(x => x.TotalAmount)
            .HasColumnName("total_amount")
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(x => x.Status)
            .HasColumnName("status")
            .HasMaxLength(20)
            .HasConversion<string>()
            .HasDefaultValue(PurchaseClosureStatus.PENDING)
            .HasSentinel((PurchaseClosureStatus)0)
            .IsRequired();

        builder.Property(x => x.ApprovedBy)
            .HasColumnName("approved_by");

        builder.Property(x => x.ApprovedAt)
            .HasColumnName("approved_at")
            .HasColumnType("timestamptz");

        builder.Property(x => x.CreatedBy)
            .HasColumnName("created_by")
            .IsRequired();

        builder.Property(x => x.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("timestamptz")
            .HasDefaultValueSql("NOW()")
            .IsRequired();

        builder.Property(x => x.UpdatedAt)
            .HasColumnName("updated_at")
            .HasColumnType("timestamptz")
            .HasDefaultValueSql("NOW()")
            .IsRequired();

        builder.Property(x => x.DeletedAt)
            .HasColumnName("deleted_at")
            .HasColumnType("timestamptz");

        builder.HasIndex(x => x.DeliveryId)
            .IsUnique()
            .HasDatabaseName("ux_purchase_closures_delivery_id");

        builder.HasIndex(x => new { x.CompanyId, x.Status })
            .HasDatabaseName("ix_purchase_closures_company_id_status");

        builder.HasOne(x => x.Company)
            .WithMany()
            .HasForeignKey(x => x.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Delivery)
            .WithMany()
            .HasForeignKey(x => x.DeliveryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.GoldPrice)
            .WithMany()
            .HasForeignKey(x => x.GoldPriceId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Currency)
            .WithMany()
            .HasForeignKey(x => x.CurrencyId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.ApprovedByUser)
            .WithMany()
            .HasForeignKey(x => x.ApprovedBy)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.CreatedByUser)
            .WithMany()
            .HasForeignKey(x => x.CreatedBy)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasQueryFilter(x => x.DeletedAt == null);
    }
}
