// -----------------------------------------------------------------------------
// File: Infrastructure/EnumToSchemaContractTests.cs
// Purpose: Ensures domain enum numeric values remain aligned with SQLite schema constraints.
// Scope: Step 53 domain-to-database contract coverage.
// -----------------------------------------------------------------------------

using System.Text.RegularExpressions;
using POS.Domain.Enums;
using Xunit;

namespace POS.Tests.Infrastructure;

/// <summary>
/// Cross-layer contract tests that lock enum persistence values to SQL CHECK constraints.
/// </summary>
public sealed class EnumToSchemaContractTests
{
    /// <summary>
    /// Verifies <see cref="RoleType"/> values match the users.role constraint in schema migration.
    /// </summary>
    [Fact]
    public void RoleTypeValues_ShouldMatchUsersRoleConstraint()
    {
        int[] enumValues = GetSortedEnumValues<RoleType>();
        int[] schemaValues = ExtractConstraintValues("role");

        Assert.Equal(enumValues, schemaValues);
    }

    /// <summary>
    /// Verifies <see cref="PaymentMethod"/> values match the payments.method constraint in schema migration.
    /// </summary>
    [Fact]
    public void PaymentMethodValues_ShouldMatchPaymentsMethodConstraint()
    {
        int[] enumValues = GetSortedEnumValues<PaymentMethod>();
        int[] schemaValues = ExtractConstraintValues("method");

        Assert.Equal(enumValues, schemaValues);
    }

    /// <summary>
    /// Verifies <see cref="SaleStatus"/> values match the sales.status constraint in schema migration.
    /// </summary>
    [Fact]
    public void SaleStatusValues_ShouldMatchSalesStatusConstraint()
    {
        int[] enumValues = GetSortedEnumValues<SaleStatus>();
        int[] schemaValues = ExtractConstraintValues("status");

        Assert.Equal(enumValues, schemaValues);
    }

    /// <summary>
    /// Verifies <see cref="InventoryMovementType"/> values match the inventory movement constraint in schema migration.
    /// </summary>
    [Fact]
    public void InventoryMovementTypeValues_ShouldMatchInventoryMovementConstraint()
    {
        int[] enumValues = GetSortedEnumValues<InventoryMovementType>();
        int[] schemaValues = ExtractConstraintValues("movement_type");

        Assert.Equal(enumValues, schemaValues);
    }

    private static int[] GetSortedEnumValues<TEnum>()
        where TEnum : struct, Enum
    {
        return Enum.GetValues<TEnum>()
            .Select(static value => Convert.ToInt32(value))
            .OrderBy(static value => value)
            .ToArray();
    }

    private static int[] ExtractConstraintValues(string columnName)
    {
        string schemaSql = LoadInitialSchemaSql();
        string escapedName = Regex.Escape(columnName);
        string pattern =
            $@"\b{escapedName}\b\s+\w+\s+NOT NULL\s+CHECK\s*\(\s*{escapedName}\s+IN\s*\((?<values>[0-9,\s]+)\)\s*\)";

        Match match = Regex.Match(
            schemaSql,
            pattern,
            RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

        Assert.True(match.Success, $"Could not locate CHECK IN constraint for column '{columnName}'.");

        string valueGroup = match.Groups["values"].Value;
        return valueGroup
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(static token => int.Parse(token, System.Globalization.CultureInfo.InvariantCulture))
            .OrderBy(static value => value)
            .ToArray();
    }

    private static string LoadInitialSchemaSql()
    {
        string root = GetRepositoryRoot();
        string path = Path.Combine(
            root,
            "src",
            "POS.Infrastructure",
            "Data",
            "Migrations",
            "0001_initial_schema.sql");

        Assert.True(File.Exists(path), $"Initial schema migration file was not found: {path}");
        return File.ReadAllText(path);
    }

    private static string GetRepositoryRoot()
    {
        string path = AppContext.BaseDirectory;
        for (int i = 0; i < 8; i++)
        {
            if (File.Exists(Path.Combine(path, "POS.Offline.sln")))
            {
                return path;
            }

            path = Path.GetFullPath(Path.Combine(path, ".."));
        }

        throw new DirectoryNotFoundException("Could not locate repository root from test runtime base directory.");
    }
}
