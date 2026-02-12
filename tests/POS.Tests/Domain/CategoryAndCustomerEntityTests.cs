// -----------------------------------------------------------------------------
// File: Domain/CategoryAndCustomerEntityTests.cs
// Purpose: Verifies Category and Customer domain behavior and guard clauses.
// Scope: Step 38 domain test coverage for category/customer entities.
// -----------------------------------------------------------------------------

using POS.Domain.Entities;
using Xunit;

namespace POS.Tests.Domain;

/// <summary>
/// Tests for <see cref="Category"/> and <see cref="Customer"/>.
/// </summary>
public sealed class CategoryAndCustomerEntityTests
{
    /// <summary>
    /// Verifies category constructor and mutation methods normalize and persist expected values.
    /// </summary>
    [Fact]
    public void Category_WhenMutated_ShouldUpdateExpectedState()
    {
        var createdAtLocal = new DateTime(2026, 2, 12, 9, 0, 0, DateTimeKind.Local);
        var category = new Category(
            id: " category-1 ",
            name: " Beverages ",
            description: " Cold drinks ",
            isActive: true,
            createdAtUtc: createdAtLocal);

        category.Rename("Drinks");
        category.SetDescription(" Bottled and canned ");
        category.Deactivate();
        category.Activate();

        Assert.Equal("category-1", category.Id);
        Assert.Equal("Drinks", category.Name);
        Assert.Equal("Bottled and canned", category.Description);
        Assert.True(category.IsActive);
        Assert.Equal(createdAtLocal.ToUniversalTime(), category.CreatedAtUtc);
    }

    /// <summary>
    /// Verifies category required-name guard clauses.
    /// </summary>
    [Fact]
    public void Category_WhenNameInvalid_ShouldThrowArgumentException()
    {
        Assert.Throws<ArgumentException>(() => new Category(
            id: "category-1",
            name: " ",
            description: null));

        var category = new Category(
            id: "category-1",
            name: "Beverages");

        Assert.Throws<ArgumentException>(() => category.Rename(" "));
    }

    /// <summary>
    /// Verifies setting category description to whitespace clears the description.
    /// </summary>
    [Fact]
    public void Category_SetDescription_WhenWhitespace_ShouldClearDescription()
    {
        var category = new Category(
            id: "category-1",
            name: "Beverages",
            description: "Cold drinks");

        category.SetDescription(" ");

        Assert.Equal(string.Empty, category.Description);
    }

    /// <summary>
    /// Verifies customer constructor normalizes display name, phone, and email.
    /// </summary>
    [Fact]
    public void CustomerConstructor_WhenValid_ShouldNormalizeValues()
    {
        var createdAtLocal = new DateTime(2026, 2, 12, 10, 30, 0, DateTimeKind.Local);
        var customer = new Customer(
            id: " customer-1 ",
            displayName: " Alice Johnson ",
            phone: " +1-555-0100 ",
            email: " alice@example.com ",
            createdAtUtc: createdAtLocal);

        Assert.Equal("customer-1", customer.Id);
        Assert.Equal("Alice Johnson", customer.DisplayName);
        Assert.Equal("+1-555-0100", customer.Phone);
        Assert.Equal("alice@example.com", customer.Email);
        Assert.Equal(createdAtLocal.ToUniversalTime(), customer.CreatedAtUtc);
    }

    /// <summary>
    /// Verifies customer rename, phone, and email mutation methods update state.
    /// </summary>
    [Fact]
    public void Customer_WhenMutated_ShouldUpdateExpectedState()
    {
        var customer = new Customer(
            id: "customer-1",
            displayName: "Alice",
            phone: "5551234",
            email: "alice@example.com");

        customer.Rename("Alice B.");
        customer.SetPhone(" 5558888 ");
        customer.SetEmail(" aliceb@example.com ");
        customer.SetPhone(" ");
        customer.SetEmail(" ");

        Assert.Equal("Alice B.", customer.DisplayName);
        Assert.Null(customer.Phone);
        Assert.Null(customer.Email);
    }

    /// <summary>
    /// Verifies customer validation rules for display name, phone length, and email format.
    /// </summary>
    [Fact]
    public void Customer_WhenFieldsInvalid_ShouldThrow()
    {
        Assert.Throws<ArgumentException>(() => new Customer(
            id: "customer-1",
            displayName: " ",
            phone: null,
            email: null));

        Assert.Throws<ArgumentOutOfRangeException>(() => new Customer(
            id: "customer-1",
            displayName: "Alice",
            phone: "12345",
            email: null));

        Assert.Throws<ArgumentOutOfRangeException>(() => new Customer(
            id: "customer-1",
            displayName: "Alice",
            phone: new string('1', 25),
            email: null));

        Assert.Throws<ArgumentException>(() => new Customer(
            id: "customer-1",
            displayName: "Alice",
            phone: null,
            email: "invalid-email"));
    }
}
