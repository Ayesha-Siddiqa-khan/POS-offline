// -----------------------------------------------------------------------------
// File: Infrastructure/SeedDataContractTests.cs
// Purpose: Verifies baseline migration seed data remains stable and idempotent.
// Scope: Step 56 seed-data contract coverage for offline bootstrap reliability.
// -----------------------------------------------------------------------------

using POS.Infrastructure.Data;
using SQLite;
using Xunit;

namespace POS.Tests.Infrastructure;

/// <summary>
/// Integration-style tests for migration seed-data contracts.
/// </summary>
public sealed class SeedDataContractTests
{
    /// <summary>
    /// Verifies default branch/register seed rows are present with expected values.
    /// </summary>
    [Fact]
    public async Task SeededDefaults_ShouldContainDefaultBranchAndRegister()
    {
        await using TestDatabaseScope database = await TestDatabaseScope.CreateAsync();
        SQLiteAsyncConnection connection = await database.GetConnectionAsync();

        BranchRow branch = Assert.Single(await connection.QueryAsync<BranchRow>(
            @"SELECT id AS Id, code AS Code, name AS Name
              FROM branches
              WHERE id = 'branch-default';"));

        RegisterRow register = Assert.Single(await connection.QueryAsync<RegisterRow>(
            @"SELECT id AS Id, branch_id AS BranchId, name AS Name, device_identifier AS DeviceIdentifier
              FROM registers
              WHERE id = 'register-default';"));

        Assert.Equal("DEF", branch.Code);
        Assert.Equal("Default Branch", branch.Name);

        Assert.Equal("branch-default", register.BranchId);
        Assert.Equal("Register 1", register.Name);
        Assert.Null(register.DeviceIdentifier);
    }

    /// <summary>
    /// Verifies global settings seeds contain expected default currency, tax, and assignment values.
    /// </summary>
    [Fact]
    public async Task SeededDefaults_ShouldContainExpectedGlobalSettings()
    {
        await using TestDatabaseScope database = await TestDatabaseScope.CreateAsync();
        SQLiteAsyncConnection connection = await database.GetConnectionAsync();

        List<SettingRow> rows = await connection.QueryAsync<SettingRow>(
            @"SELECT key AS Key, value AS Value
              FROM app_settings
              WHERE scope = 'global'
                AND key IN (
                    'currency.code',
                    'tax.default.code',
                    'tax.default.rate_bps',
                    'tax.default.inclusive',
                    'assignment.branch_id',
                    'assignment.register_id'
                );");

        Dictionary<string, string> actual = rows.ToDictionary(row => row.Key, row => row.Value, StringComparer.Ordinal);
        var expected = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["currency.code"] = "USD",
            ["tax.default.code"] = "VAT",
            ["tax.default.rate_bps"] = "500",
            ["tax.default.inclusive"] = "false",
            ["assignment.branch_id"] = "branch-default",
            ["assignment.register_id"] = "register-default"
        };

        Assert.Equal(expected.Count, actual.Count);
        Assert.Equal(expected, actual);
    }

    /// <summary>
    /// Verifies demo catalog seed includes products and primary barcodes used in smoke flows.
    /// </summary>
    [Fact]
    public async Task SeededDemoCatalog_ShouldContainExpectedProductsAndBarcodes()
    {
        await using TestDatabaseScope database = await TestDatabaseScope.CreateAsync();
        SQLiteAsyncConnection connection = await database.GetConnectionAsync();

        List<ProductSeedRow> products = await connection.QueryAsync<ProductSeedRow>(
            @"SELECT id AS Id, sku AS Sku, name AS Name, base_price_minor AS BasePriceMinor, currency_code AS CurrencyCode, tax_code AS TaxCode
              FROM products
              WHERE sku IN ('DEMO-COLA', 'DEMO-CHIPS')
              ORDER BY sku;");

        Assert.Equal(2, products.Count);

        ProductSeedRow chips = Assert.Single(products, static product => product.Sku == "DEMO-CHIPS");
        ProductSeedRow cola = Assert.Single(products, static product => product.Sku == "DEMO-COLA");

        Assert.Equal("Demo Cola", cola.Name);
        Assert.Equal(199, cola.BasePriceMinor);
        Assert.Equal("USD", cola.CurrencyCode);
        Assert.Equal("VAT", cola.TaxCode);

        Assert.Equal("Demo Chips", chips.Name);
        Assert.Equal(299, chips.BasePriceMinor);
        Assert.Equal("USD", chips.CurrencyCode);
        Assert.Equal("VAT", chips.TaxCode);

        List<BarcodeSeedRow> barcodes = await connection.QueryAsync<BarcodeSeedRow>(
            @"SELECT barcode AS Barcode, product_id AS ProductId, is_primary AS IsPrimary
              FROM product_barcodes
              WHERE barcode IN ('8901000000010', '8901000000027')
              ORDER BY barcode;");

        Assert.Equal(2, barcodes.Count);

        BarcodeSeedRow colaBarcode = Assert.Single(barcodes, static row => row.Barcode == "8901000000010");
        BarcodeSeedRow chipsBarcode = Assert.Single(barcodes, static row => row.Barcode == "8901000000027");

        Assert.Equal("product-demo-cola", colaBarcode.ProductId);
        Assert.Equal(1, colaBarcode.IsPrimary);

        Assert.Equal("product-demo-chips", chipsBarcode.ProductId);
        Assert.Equal(1, chipsBarcode.IsPrimary);
    }

    /// <summary>
    /// Verifies re-running database initialization does not duplicate seed rows.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_WhenRunAgain_ShouldNotDuplicateSeedRows()
    {
        await using TestDatabaseScope database = await TestDatabaseScope.CreateAsync();
        SQLiteAsyncConnection connection = await database.GetConnectionAsync();

        SeedCounts before = await ReadSeedCountsAsync(connection);

        using var initializer = new DatabaseInitializer(database.ConnectionFactory, new MigrationRunner());
        await initializer.InitializeAsync();

        SeedCounts after = await ReadSeedCountsAsync(connection);
        Assert.Equal(before, after);
    }

    private static async Task<SeedCounts> ReadSeedCountsAsync(SQLiteAsyncConnection connection)
    {
        int branchCount = await connection.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM branches WHERE id = 'branch-default';");

        int registerCount = await connection.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM registers WHERE id = 'register-default';");

        int userCount = await connection.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM users WHERE username IN ('demo_manager', 'demo_cashier');");

        int settingCount = await connection.ExecuteScalarAsync<int>(
            @"SELECT COUNT(*)
              FROM app_settings
              WHERE scope = 'global'
                AND key IN (
                    'currency.code',
                    'tax.default.code',
                    'tax.default.rate_bps',
                    'tax.default.inclusive',
                    'assignment.branch_id',
                    'assignment.register_id'
                );");

        int productCount = await connection.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM products WHERE sku IN ('DEMO-COLA', 'DEMO-CHIPS');");

        int barcodeCount = await connection.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM product_barcodes WHERE barcode IN ('8901000000010', '8901000000027');");

        return new SeedCounts(branchCount, registerCount, userCount, settingCount, productCount, barcodeCount);
    }

    private readonly record struct SeedCounts(
        int BranchCount,
        int RegisterCount,
        int UserCount,
        int SettingCount,
        int ProductCount,
        int BarcodeCount);

    private sealed class BranchRow
    {
        public string Id { get; init; } = string.Empty;

        public string Code { get; init; } = string.Empty;

        public string Name { get; init; } = string.Empty;
    }

    private sealed class RegisterRow
    {
        public string Id { get; init; } = string.Empty;

        public string BranchId { get; init; } = string.Empty;

        public string Name { get; init; } = string.Empty;

        public string? DeviceIdentifier { get; init; }
    }

    private sealed class SettingRow
    {
        public string Key { get; init; } = string.Empty;

        public string Value { get; init; } = string.Empty;
    }

    private sealed class ProductSeedRow
    {
        public string Id { get; init; } = string.Empty;

        public string Sku { get; init; } = string.Empty;

        public string Name { get; init; } = string.Empty;

        public long BasePriceMinor { get; init; }

        public string CurrencyCode { get; init; } = string.Empty;

        public string? TaxCode { get; init; }
    }

    private sealed class BarcodeSeedRow
    {
        public string Barcode { get; init; } = string.Empty;

        public string ProductId { get; init; } = string.Empty;

        public int IsPrimary { get; init; }
    }
}
