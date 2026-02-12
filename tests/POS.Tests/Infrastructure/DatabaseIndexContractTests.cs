// -----------------------------------------------------------------------------
// File: Infrastructure/DatabaseIndexContractTests.cs
// Purpose: Verifies SQLite named indexes from migrations are present and correctly configured.
// Scope: Step 55 schema index contract coverage.
// -----------------------------------------------------------------------------

using SQLite;
using Xunit;

namespace POS.Tests.Infrastructure;

/// <summary>
/// Integration-style tests for SQLite index contracts created by migrations.
/// </summary>
public sealed class DatabaseIndexContractTests
{
    /// <summary>
    /// Verifies initialized schema contains all expected named indexes and no unexpected named indexes.
    /// </summary>
    [Fact]
    public async Task InitializedDatabase_ShouldContainExpectedNamedIndexes()
    {
        await using TestDatabaseScope database = await TestDatabaseScope.CreateAsync();
        SQLiteAsyncConnection connection = await database.GetConnectionAsync();

        HashSet<string> actual = (await connection.QueryAsync<IndexNameRow>(
                "SELECT name AS Name FROM sqlite_master WHERE type = 'index' AND name NOT LIKE 'sqlite_autoindex_%';"))
            .Select(static row => row.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        HashSet<string> expected = GetExpectedIndexNames();

        Assert.Equal(expected.Count, actual.Count);
        Assert.Equal(expected, actual);
    }

    /// <summary>
    /// Verifies unique indexes are marked unique in SQLite metadata.
    /// </summary>
    [Theory]
    [InlineData("branches", "ux_branches_code")]
    [InlineData("registers", "ux_registers_branch_name")]
    [InlineData("registers", "ux_registers_device_identifier")]
    [InlineData("products", "ux_products_sku")]
    [InlineData("product_variants", "ux_product_variants_sku")]
    [InlineData("product_barcodes", "ux_product_barcodes_barcode")]
    [InlineData("users", "ux_users_username")]
    [InlineData("app_settings", "ux_app_settings_scope_key")]
    [InlineData("sale_lines", "ux_sale_lines_sale_line_number")]
    public async Task UniqueIndexes_ShouldBeMarkedUnique(string tableName, string indexName)
    {
        await using TestDatabaseScope database = await TestDatabaseScope.CreateAsync();
        SQLiteAsyncConnection connection = await database.GetConnectionAsync();

        List<IndexListRow> rows = await connection.QueryAsync<IndexListRow>($"PRAGMA index_list('{tableName}');");
        IndexListRow row = Assert.Single(rows, candidate =>
            string.Equals(candidate.Name, indexName, StringComparison.OrdinalIgnoreCase));

        Assert.Equal(1, row.UniqueFlag);
    }

    /// <summary>
    /// Verifies the device-identifier index remains partial to ignore NULL register device identifiers.
    /// </summary>
    [Fact]
    public async Task RegistersDeviceIdentifierIndex_ShouldRemainPartial()
    {
        await using TestDatabaseScope database = await TestDatabaseScope.CreateAsync();
        SQLiteAsyncConnection connection = await database.GetConnectionAsync();

        List<IndexListRow> rows = await connection.QueryAsync<IndexListRow>("PRAGMA index_list('registers');");
        IndexListRow row = Assert.Single(rows, candidate =>
            string.Equals(candidate.Name, "ux_registers_device_identifier", StringComparison.OrdinalIgnoreCase));

        Assert.Equal(1, row.PartialFlag);
    }

    private static HashSet<string> GetExpectedIndexNames()
    {
        return
        [
            "ux_branches_code",
            "ix_branches_name",
            "ux_registers_branch_name",
            "ux_registers_device_identifier",
            "ix_registers_branch_id",
            "ix_categories_name",
            "ux_products_sku",
            "ix_products_name",
            "ix_products_category_id",
            "ix_products_is_active",
            "ux_product_variants_sku",
            "ix_product_variants_product_id",
            "ix_product_variants_is_active",
            "ux_product_barcodes_barcode",
            "ix_product_barcodes_product_id",
            "ix_product_barcodes_product_variant_id",
            "ix_customers_display_name",
            "ix_customers_phone",
            "ix_customers_email",
            "ux_users_username",
            "ix_users_is_active",
            "ux_app_settings_scope_key",
            "ix_sales_branch_id_created_at",
            "ix_sales_register_id_created_at",
            "ix_sales_status_created_at",
            "ix_sales_customer_id",
            "ix_sales_completed_at",
            "ux_sale_lines_sale_line_number",
            "ix_sale_lines_sale_id",
            "ix_sale_lines_product_id",
            "ix_payments_sale_id",
            "ix_payments_method_paid_at",
            "ix_inventory_movements_branch_product_occurred",
            "ix_inventory_movements_type_occurred",
            "ix_inventory_movements_source",
            "ix_audit_logs_occurred_at",
            "ix_audit_logs_action_occurred_at",
            "ix_audit_logs_actor_occurred_at"
        ];
    }

    private sealed class IndexNameRow
    {
        public string Name { get; init; } = string.Empty;
    }

    private sealed class IndexListRow
    {
        [Column("name")]
        public string Name { get; init; } = string.Empty;

        [Column("unique")]
        public int UniqueFlag { get; init; }

        [Column("partial")]
        public int PartialFlag { get; init; }
    }
}
