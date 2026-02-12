// -----------------------------------------------------------------------------
// File: Infrastructure/RowMappingAttributeTests.cs
// Purpose: Verifies sqlite-net row mapping contracts and safe default values.
// Scope: Step 49 SQLite row model reliability coverage.
// -----------------------------------------------------------------------------

using System.Reflection;
using POS.Infrastructure.Data.Rows;
using SQLite;
using Xunit;

namespace POS.Tests.Infrastructure;

/// <summary>
/// Tests for sqlite-net row attribute mappings and baseline defaults.
/// </summary>
public sealed class RowMappingAttributeTests
{
    /// <summary>
    /// Verifies each row type maps to the expected SQLite table name.
    /// </summary>
    [Fact]
    public void RowTypes_ShouldDeclareExpectedTableNames()
    {
        var expectedMappings = new Dictionary<Type, string>
        {
            [typeof(AppSettingRow)] = "app_settings",
            [typeof(InventoryMovementRow)] = "inventory_movements",
            [typeof(PaymentRow)] = "payments",
            [typeof(ProductBarcodeRow)] = "product_barcodes",
            [typeof(ProductRow)] = "products",
            [typeof(ProductVariantRow)] = "product_variants",
            [typeof(SaleLineRow)] = "sale_lines",
            [typeof(SaleRow)] = "sales",
            [typeof(UserRow)] = "users"
        };

        foreach ((Type rowType, string expectedTableName) in expectedMappings)
        {
            TableAttribute? attribute = rowType.GetCustomAttribute<TableAttribute>();
            Assert.NotNull(attribute);
            Assert.Equal(expectedTableName, attribute!.Name);
        }
    }

    /// <summary>
    /// Verifies each row type uses <c>Id</c> as primary key with expected column mapping.
    /// </summary>
    [Fact]
    public void RowTypes_ShouldDeclareIdAsPrimaryKeyColumn()
    {
        Type[] rowTypes =
        [
            typeof(AppSettingRow),
            typeof(InventoryMovementRow),
            typeof(PaymentRow),
            typeof(ProductBarcodeRow),
            typeof(ProductRow),
            typeof(ProductVariantRow),
            typeof(SaleLineRow),
            typeof(SaleRow),
            typeof(UserRow)
        ];

        foreach (Type rowType in rowTypes)
        {
            PropertyInfo? idProperty = rowType.GetProperty("Id", BindingFlags.Public | BindingFlags.Instance);
            Assert.NotNull(idProperty);

            Assert.NotNull(idProperty!.GetCustomAttribute<PrimaryKeyAttribute>());
            ColumnAttribute? columnAttribute = idProperty.GetCustomAttribute<ColumnAttribute>();
            Assert.NotNull(columnAttribute);
            Assert.Equal("id", columnAttribute!.Name);
        }
    }

    /// <summary>
    /// Verifies required string fields default to empty values to avoid null materialization pitfalls.
    /// </summary>
    [Fact]
    public void RowTypes_ShouldInitializeRequiredStringsToEmpty()
    {
        var appSetting = new AppSettingRow();
        Assert.Equal(string.Empty, appSetting.Id);
        Assert.Equal(string.Empty, appSetting.Scope);
        Assert.Equal(string.Empty, appSetting.Key);
        Assert.Equal(string.Empty, appSetting.Value);
        Assert.Equal(string.Empty, appSetting.CreatedAtUtc);
        Assert.Equal(string.Empty, appSetting.UpdatedAtUtc);

        var inventoryMovement = new InventoryMovementRow();
        Assert.Equal(string.Empty, inventoryMovement.Id);
        Assert.Equal(string.Empty, inventoryMovement.BranchId);
        Assert.Equal(string.Empty, inventoryMovement.ProductId);
        Assert.Equal(string.Empty, inventoryMovement.OccurredAtUtc);
        Assert.Equal(string.Empty, inventoryMovement.CreatedAtUtc);
        Assert.Equal(string.Empty, inventoryMovement.UpdatedAtUtc);

        var payment = new PaymentRow();
        Assert.Equal(string.Empty, payment.Id);
        Assert.Equal(string.Empty, payment.SaleId);
        Assert.Equal(string.Empty, payment.CurrencyCode);
        Assert.Equal(string.Empty, payment.PaidAtUtc);
        Assert.Equal(string.Empty, payment.CreatedAtUtc);
        Assert.Equal(string.Empty, payment.UpdatedAtUtc);

        var productBarcode = new ProductBarcodeRow();
        Assert.Equal(string.Empty, productBarcode.Id);
        Assert.Equal(string.Empty, productBarcode.ProductId);
        Assert.Equal(string.Empty, productBarcode.Barcode);
        Assert.Equal(string.Empty, productBarcode.CreatedAtUtc);

        var product = new ProductRow();
        Assert.Equal(string.Empty, product.Id);
        Assert.Equal(string.Empty, product.Sku);
        Assert.Equal(string.Empty, product.Name);
        Assert.Equal(string.Empty, product.CategoryId);
        Assert.Equal(string.Empty, product.CurrencyCode);
        Assert.Equal(string.Empty, product.CreatedAtUtc);
        Assert.Equal(string.Empty, product.UpdatedAtUtc);

        var productVariant = new ProductVariantRow();
        Assert.Equal(string.Empty, productVariant.Id);
        Assert.Equal(string.Empty, productVariant.ProductId);
        Assert.Equal(string.Empty, productVariant.Sku);
        Assert.Equal(string.Empty, productVariant.CreatedAtUtc);
        Assert.Equal(string.Empty, productVariant.UpdatedAtUtc);

        var saleLine = new SaleLineRow();
        Assert.Equal(string.Empty, saleLine.Id);
        Assert.Equal(string.Empty, saleLine.SaleId);
        Assert.Equal(string.Empty, saleLine.ProductId);
        Assert.Equal(string.Empty, saleLine.TaxCode);
        Assert.Equal(string.Empty, saleLine.CurrencyCode);
        Assert.Equal(string.Empty, saleLine.CreatedAtUtc);
        Assert.Equal(string.Empty, saleLine.UpdatedAtUtc);

        var sale = new SaleRow();
        Assert.Equal(string.Empty, sale.Id);
        Assert.Equal(string.Empty, sale.BranchId);
        Assert.Equal(string.Empty, sale.RegisterId);
        Assert.Equal(string.Empty, sale.CashierUserId);
        Assert.Equal(string.Empty, sale.CurrencyCode);
        Assert.Equal(string.Empty, sale.CreatedAtUtc);
        Assert.Equal(string.Empty, sale.UpdatedAtUtc);

        var user = new UserRow();
        Assert.Equal(string.Empty, user.Id);
        Assert.Equal(string.Empty, user.Username);
        Assert.Equal(string.Empty, user.DisplayName);
        Assert.Equal(string.Empty, user.PasswordHash);
        Assert.Equal(string.Empty, user.CreatedAtUtc);
        Assert.Equal(string.Empty, user.UpdatedAtUtc);
    }

    /// <summary>
    /// Verifies optional properties default to <see langword="null"/> when not set.
    /// </summary>
    [Fact]
    public void RowTypes_ShouldLeaveOptionalPropertiesNullByDefault()
    {
        var appSetting = new AppSettingRow();
        Assert.Null(appSetting.ScopeId);

        var inventoryMovement = new InventoryMovementRow();
        Assert.Null(inventoryMovement.ProductVariantId);
        Assert.Null(inventoryMovement.ReasonCode);
        Assert.Null(inventoryMovement.SourceDocumentType);
        Assert.Null(inventoryMovement.SourceDocumentId);

        var payment = new PaymentRow();
        Assert.Null(payment.Reference);

        var productBarcode = new ProductBarcodeRow();
        Assert.Null(productBarcode.ProductVariantId);

        var product = new ProductRow();
        Assert.Null(product.TaxCode);

        var productVariant = new ProductVariantRow();
        Assert.Null(productVariant.Attribute1Name);
        Assert.Null(productVariant.Attribute1Value);
        Assert.Null(productVariant.Attribute2Name);
        Assert.Null(productVariant.Attribute2Value);
        Assert.Null(productVariant.PriceOverrideMinor);
        Assert.Null(productVariant.CurrencyCode);

        var saleLine = new SaleLineRow();
        Assert.Null(saleLine.ProductVariantId);

        var sale = new SaleRow();
        Assert.Null(sale.CustomerId);
        Assert.Null(sale.CompletedAtUtc);
        Assert.Null(sale.VoidedAtUtc);
    }

    /// <summary>
    /// Verifies username mapping retains the unique index contract used by authentication flows.
    /// </summary>
    [Fact]
    public void UserRow_UsernameProperty_ShouldDeclareExpectedUniqueIndex()
    {
        PropertyInfo? usernameProperty = typeof(UserRow).GetProperty(
            nameof(UserRow.Username),
            BindingFlags.Public | BindingFlags.Instance);

        Assert.NotNull(usernameProperty);

        IndexedAttribute? indexedAttribute = usernameProperty!.GetCustomAttribute<IndexedAttribute>();
        Assert.NotNull(indexedAttribute);
        Assert.Equal("ux_users_username", indexedAttribute!.Name);
        Assert.True(indexedAttribute.Unique);
    }
}
