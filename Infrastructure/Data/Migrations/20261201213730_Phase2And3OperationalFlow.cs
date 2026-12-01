using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ErpMinero.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class Phase2And3OperationalFlow : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "gold_prices",
                schema: "production",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    company_id = table.Column<Guid>(type: "uuid", nullable: false),
                    price_usd_oz = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    exchange_rate_cop = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    price_cop_gram = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    source = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    effective_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false, defaultValueSql: "NOW()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_gold_prices", x => x.id);
                    table.CheckConstraint("ck_gold_prices_exchange_rate_cop", "exchange_rate_cop > 0");
                    table.CheckConstraint("ck_gold_prices_price_cop_gram", "price_cop_gram > 0");
                    table.CheckConstraint("ck_gold_prices_price_usd_oz", "price_usd_oz > 0");
                    table.ForeignKey(
                        name: "FK_gold_prices_companies_company_id",
                        column: x => x.company_id,
                        principalSchema: "production",
                        principalTable: "companies",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_gold_prices_users_created_by",
                        column: x => x.created_by,
                        principalSchema: "production",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "phones",
                schema: "production",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    party_id = table.Column<Guid>(type: "uuid", nullable: false),
                    country_code = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false, defaultValue: "+57"),
                    number = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    phone_type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    is_primary = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    is_verified = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false, defaultValueSql: "NOW()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_phones", x => x.id);
                    table.CheckConstraint("ck_phones_phone_type", "phone_type IN ('MOBILE', 'WHATSAPP', 'LANDLINE')");
                    table.ForeignKey(
                        name: "FK_phones_parties_party_id",
                        column: x => x.party_id,
                        principalSchema: "production",
                        principalTable: "parties",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "suppliers",
                schema: "production",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    company_id = table.Column<Guid>(type: "uuid", nullable: false),
                    party_id = table.Column<Guid>(type: "uuid", nullable: false),
                    risk_level = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false, defaultValue: "LOW"),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false, defaultValueSql: "NOW()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false, defaultValueSql: "NOW()"),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_suppliers", x => x.id);
                    table.CheckConstraint("ck_suppliers_risk_level", "risk_level IN ('LOW', 'MEDIUM', 'HIGH')");
                    table.ForeignKey(
                        name: "FK_suppliers_companies_company_id",
                        column: x => x.company_id,
                        principalSchema: "production",
                        principalTable: "companies",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_suppliers_parties_party_id",
                        column: x => x.party_id,
                        principalSchema: "production",
                        principalTable: "parties",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "deliveries",
                schema: "production",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    company_id = table.Column<Guid>(type: "uuid", nullable: false),
                    supplier_id = table.Column<Guid>(type: "uuid", nullable: false),
                    wet_weight_g = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    dry_weight_g = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    calculated_purity = table.Column<decimal>(type: "numeric(7,4)", precision: 7, scale: 4, nullable: true),
                    final_purity = table.Column<decimal>(type: "numeric(7,4)", precision: 7, scale: 4, nullable: true),
                    method = table.Column<string>(type: "character varying(15)", maxLength: 15, nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "PENDING"),
                    approved_by = table.Column<Guid>(type: "uuid", nullable: true),
                    approved_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true),
                    created_by = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false, defaultValueSql: "NOW()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false, defaultValueSql: "NOW()"),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_deliveries", x => x.id);
                    table.CheckConstraint("ck_deliveries_calculated_purity", "calculated_purity IS NULL OR (calculated_purity >= 0 AND calculated_purity <= 100)");
                    table.CheckConstraint("ck_deliveries_dry_weight_g", "dry_weight_g > 0 AND dry_weight_g <= wet_weight_g");
                    table.CheckConstraint("ck_deliveries_final_purity", "final_purity IS NULL OR (final_purity >= 0 AND final_purity <= 100)");
                    table.CheckConstraint("ck_deliveries_method", "method IN ('DENSITY', 'XRF')");
                    table.CheckConstraint("ck_deliveries_status", "status IN ('PENDING', 'APPROVED', 'REJECTED')");
                    table.CheckConstraint("ck_deliveries_wet_weight_g", "wet_weight_g > 0");
                    table.ForeignKey(
                        name: "FK_deliveries_companies_company_id",
                        column: x => x.company_id,
                        principalSchema: "production",
                        principalTable: "companies",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_deliveries_suppliers_supplier_id",
                        column: x => x.supplier_id,
                        principalSchema: "production",
                        principalTable: "suppliers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_deliveries_users_approved_by",
                        column: x => x.approved_by,
                        principalSchema: "production",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_deliveries_users_created_by",
                        column: x => x.created_by,
                        principalSchema: "production",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "purchase_closures",
                schema: "production",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    company_id = table.Column<Guid>(type: "uuid", nullable: false),
                    delivery_id = table.Column<Guid>(type: "uuid", nullable: false),
                    gold_price_id = table.Column<Guid>(type: "uuid", nullable: false),
                    purchase_pct = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    fine_grams = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    currency_id = table.Column<Guid>(type: "uuid", nullable: false),
                    total_amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "PENDING"),
                    approved_by = table.Column<Guid>(type: "uuid", nullable: true),
                    approved_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true),
                    created_by = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false, defaultValueSql: "NOW()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false, defaultValueSql: "NOW()"),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_purchase_closures", x => x.id);
                    table.CheckConstraint("ck_purchase_closures_fine_grams", "fine_grams > 0");
                    table.CheckConstraint("ck_purchase_closures_purchase_pct", "purchase_pct > 0 AND purchase_pct <= 100");
                    table.CheckConstraint("ck_purchase_closures_status", "status IN ('PENDING', 'APPROVED', 'CONFIRMED', 'REJECTED')");
                    table.CheckConstraint("ck_purchase_closures_total_amount", "total_amount > 0");
                    table.ForeignKey(
                        name: "FK_purchase_closures_companies_company_id",
                        column: x => x.company_id,
                        principalSchema: "production",
                        principalTable: "companies",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_purchase_closures_currencies_currency_id",
                        column: x => x.currency_id,
                        principalSchema: "production",
                        principalTable: "currencies",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_purchase_closures_deliveries_delivery_id",
                        column: x => x.delivery_id,
                        principalSchema: "production",
                        principalTable: "deliveries",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_purchase_closures_gold_prices_gold_price_id",
                        column: x => x.gold_price_id,
                        principalSchema: "production",
                        principalTable: "gold_prices",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_purchase_closures_users_approved_by",
                        column: x => x.approved_by,
                        principalSchema: "production",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_purchase_closures_users_created_by",
                        column: x => x.created_by,
                        principalSchema: "production",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "xrf_readings",
                schema: "production",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    delivery_id = table.Column<Guid>(type: "uuid", nullable: false),
                    reading_order = table.Column<short>(type: "smallint", nullable: false),
                    au_pct = table.Column<decimal>(type: "numeric(7,4)", precision: 7, scale: 4, nullable: false),
                    ag_pct = table.Column<decimal>(type: "numeric(7,4)", precision: 7, scale: 4, nullable: false, defaultValue: 0m),
                    cu_pct = table.Column<decimal>(type: "numeric(7,4)", precision: 7, scale: 4, nullable: false, defaultValue: 0m),
                    is_anomaly = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    recorded_by = table.Column<Guid>(type: "uuid", nullable: false),
                    recorded_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false, defaultValueSql: "NOW()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_xrf_readings", x => x.id);
                    table.CheckConstraint("ck_xrf_readings_ag_pct", "ag_pct >= 0 AND ag_pct <= 100");
                    table.CheckConstraint("ck_xrf_readings_au_pct", "au_pct >= 0 AND au_pct <= 100");
                    table.CheckConstraint("ck_xrf_readings_cu_pct", "cu_pct >= 0 AND cu_pct <= 100");
                    table.CheckConstraint("ck_xrf_readings_reading_order", "reading_order > 0");
                    table.ForeignKey(
                        name: "FK_xrf_readings_deliveries_delivery_id",
                        column: x => x.delivery_id,
                        principalSchema: "production",
                        principalTable: "deliveries",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_xrf_readings_users_recorded_by",
                        column: x => x.recorded_by,
                        principalSchema: "production",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_deliveries_approved_by",
                schema: "production",
                table: "deliveries",
                column: "approved_by");

            migrationBuilder.CreateIndex(
                name: "ix_deliveries_company_id_status",
                schema: "production",
                table: "deliveries",
                columns: new[] { "company_id", "status" });

            migrationBuilder.CreateIndex(
                name: "IX_deliveries_created_by",
                schema: "production",
                table: "deliveries",
                column: "created_by");

            migrationBuilder.CreateIndex(
                name: "IX_deliveries_supplier_id",
                schema: "production",
                table: "deliveries",
                column: "supplier_id");

            migrationBuilder.CreateIndex(
                name: "ix_gold_prices_company_id_effective_at",
                schema: "production",
                table: "gold_prices",
                columns: new[] { "company_id", "effective_at" });

            migrationBuilder.CreateIndex(
                name: "IX_gold_prices_created_by",
                schema: "production",
                table: "gold_prices",
                column: "created_by");

            migrationBuilder.CreateIndex(
                name: "IX_phones_party_id",
                schema: "production",
                table: "phones",
                column: "party_id");

            migrationBuilder.CreateIndex(
                name: "IX_purchase_closures_approved_by",
                schema: "production",
                table: "purchase_closures",
                column: "approved_by");

            migrationBuilder.CreateIndex(
                name: "ix_purchase_closures_company_id_status",
                schema: "production",
                table: "purchase_closures",
                columns: new[] { "company_id", "status" });

            migrationBuilder.CreateIndex(
                name: "IX_purchase_closures_created_by",
                schema: "production",
                table: "purchase_closures",
                column: "created_by");

            migrationBuilder.CreateIndex(
                name: "IX_purchase_closures_currency_id",
                schema: "production",
                table: "purchase_closures",
                column: "currency_id");

            migrationBuilder.CreateIndex(
                name: "IX_purchase_closures_gold_price_id",
                schema: "production",
                table: "purchase_closures",
                column: "gold_price_id");

            migrationBuilder.CreateIndex(
                name: "ux_purchase_closures_delivery_id",
                schema: "production",
                table: "purchase_closures",
                column: "delivery_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_suppliers_party_id",
                schema: "production",
                table: "suppliers",
                column: "party_id");

            migrationBuilder.CreateIndex(
                name: "ux_suppliers_company_id_party_id",
                schema: "production",
                table: "suppliers",
                columns: new[] { "company_id", "party_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_xrf_readings_delivery_id",
                schema: "production",
                table: "xrf_readings",
                column: "delivery_id");

            migrationBuilder.CreateIndex(
                name: "IX_xrf_readings_recorded_by",
                schema: "production",
                table: "xrf_readings",
                column: "recorded_by");

            migrationBuilder.Sql(Seeding.RbacSeedSql.UpSql);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(Seeding.RbacSeedSql.DownSql);

            migrationBuilder.DropTable(
                name: "phones",
                schema: "production");

            migrationBuilder.DropTable(
                name: "purchase_closures",
                schema: "production");

            migrationBuilder.DropTable(
                name: "xrf_readings",
                schema: "production");

            migrationBuilder.DropTable(
                name: "gold_prices",
                schema: "production");

            migrationBuilder.DropTable(
                name: "deliveries",
                schema: "production");

            migrationBuilder.DropTable(
                name: "suppliers",
                schema: "production");
        }
    }
}
