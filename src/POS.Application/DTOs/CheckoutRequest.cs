// -----------------------------------------------------------------------------
// File: DTOs/CheckoutRequest.cs
// Purpose: Defines checkout input payload used to finalize sales.
// Scope: Step 4 DTO skeletons.
// -----------------------------------------------------------------------------

using POS.Domain.Enums;

namespace POS.Application.DTOs;

/// <summary>
/// Request payload for finalizing a checkout transaction.
/// </summary>
public sealed class CheckoutRequest
{
    /// <summary>
    /// Initializes a new instance of the <see cref="CheckoutRequest"/> class.
    /// </summary>
    /// <param name="branchId">Branch identifier.</param>
    /// <param name="registerId">Register identifier.</param>
    /// <param name="cashierUserId">Cashier user identifier.</param>
    /// <param name="currencyCode">Currency code.</param>
    /// <param name="lines">Checkout lines.</param>
    /// <param name="payments">Payment entries.</param>
    /// <param name="customerId">Optional customer identifier.</param>
    /// <param name="customerDisplayName">Optional customer display name used for profile creation/update.</param>
    /// <param name="requestedAtUtc">Optional request timestamp in UTC.</param>
    public CheckoutRequest(
        string branchId,
        string registerId,
        string cashierUserId,
        string currencyCode,
        IReadOnlyCollection<CheckoutLineRequest> lines,
        IReadOnlyCollection<CheckoutPaymentRequest> payments,
        string? customerId = null,
        string? customerDisplayName = null,
        DateTime? requestedAtUtc = null)
    {
        BranchId = EnsureRequiredText(branchId, nameof(branchId));
        RegisterId = EnsureRequiredText(registerId, nameof(registerId));
        CashierUserId = EnsureRequiredText(cashierUserId, nameof(cashierUserId));
        CurrencyCode = EnsureCurrency(currencyCode);

        Lines = lines ?? throw new ArgumentNullException(nameof(lines));
        Payments = payments ?? throw new ArgumentNullException(nameof(payments));

        if (Lines.Count == 0)
        {
            throw new ArgumentException("At least one line is required to finalize checkout.", nameof(lines));
        }

        if (Payments.Count == 0)
        {
            throw new ArgumentException("At least one payment is required to finalize checkout.", nameof(payments));
        }

        CustomerId = string.IsNullOrWhiteSpace(customerId) ? null : customerId.Trim();
        CustomerDisplayName = string.IsNullOrWhiteSpace(customerDisplayName) ? null : customerDisplayName.Trim();
        RequestedAtUtc = EnsureUtc(requestedAtUtc ?? DateTime.UtcNow, nameof(requestedAtUtc));
    }

    /// <summary>
    /// Gets branch identifier.
    /// </summary>
    public string BranchId { get; }

    /// <summary>
    /// Gets register identifier.
    /// </summary>
    public string RegisterId { get; }

    /// <summary>
    /// Gets cashier user identifier.
    /// </summary>
    public string CashierUserId { get; }

    /// <summary>
    /// Gets currency code.
    /// </summary>
    public string CurrencyCode { get; }

    /// <summary>
    /// Gets optional customer identifier.
    /// </summary>
    public string? CustomerId { get; }

    /// <summary>
    /// Gets optional customer display name.
    /// </summary>
    public string? CustomerDisplayName { get; }

    /// <summary>
    /// Gets checkout lines.
    /// </summary>
    public IReadOnlyCollection<CheckoutLineRequest> Lines { get; }

    /// <summary>
    /// Gets payment entries.
    /// </summary>
    public IReadOnlyCollection<CheckoutPaymentRequest> Payments { get; }

    /// <summary>
    /// Gets UTC timestamp when request was created.
    /// </summary>
    public DateTime RequestedAtUtc { get; }

    private static string EnsureRequiredText(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Value is required.", parameterName);
        }

        return value.Trim();
    }

    private static string EnsureCurrency(string value)
    {
        string normalized = EnsureRequiredText(value, nameof(value)).ToUpperInvariant();
        if (normalized.Length != 3 || !normalized.All(char.IsLetter))
        {
            throw new ArgumentException("Currency code must be a 3-letter value.", nameof(value));
        }

        return normalized;
    }

    private static DateTime EnsureUtc(DateTime value, string parameterName)
    {
        if (value.Kind == DateTimeKind.Unspecified)
        {
            throw new ArgumentOutOfRangeException(parameterName, "Timestamp kind must be UTC or Local.");
        }

        return value.Kind == DateTimeKind.Utc ? value : value.ToUniversalTime();
    }
}

/// <summary>
/// Line payload for checkout finalization.
/// </summary>
public sealed record CheckoutLineRequest
{
    /// <summary>
    /// Initializes a new instance of the <see cref="CheckoutLineRequest"/> class.
    /// </summary>
    /// <param name="productId">Product identifier.</param>
    /// <param name="productVariantId">Optional variant identifier.</param>
    /// <param name="quantity">Line quantity.</param>
    /// <param name="unitPriceMinor">Unit price in minor units.</param>
    /// <param name="taxCode">Tax code.</param>
    /// <param name="taxRateBasisPoints">Tax rate in basis points.</param>
    /// <param name="isTaxInclusive">Whether unit price is tax-inclusive.</param>
    public CheckoutLineRequest(
        string productId,
        string? productVariantId,
        int quantity,
        long unitPriceMinor,
        string taxCode,
        int taxRateBasisPoints,
        bool isTaxInclusive)
    {
        if (string.IsNullOrWhiteSpace(productId))
        {
            throw new ArgumentException("Product ID is required.", nameof(productId));
        }

        if (quantity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be greater than zero.");
        }

        if (unitPriceMinor < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(unitPriceMinor), "Unit price cannot be negative.");
        }

        if (string.IsNullOrWhiteSpace(taxCode))
        {
            throw new ArgumentException("Tax code is required.", nameof(taxCode));
        }

        if (taxRateBasisPoints < 0 || taxRateBasisPoints > 100_000)
        {
            throw new ArgumentOutOfRangeException(nameof(taxRateBasisPoints), "Tax rate must be between 0 and 100000 basis points.");
        }

        ProductId = productId.Trim();
        ProductVariantId = string.IsNullOrWhiteSpace(productVariantId) ? null : productVariantId.Trim();
        Quantity = quantity;
        UnitPriceMinor = unitPriceMinor;
        TaxCode = taxCode.Trim();
        TaxRateBasisPoints = taxRateBasisPoints;
        IsTaxInclusive = isTaxInclusive;
    }

    /// <summary>
    /// Gets product identifier.
    /// </summary>
    public string ProductId { get; }

    /// <summary>
    /// Gets optional variant identifier.
    /// </summary>
    public string? ProductVariantId { get; }

    /// <summary>
    /// Gets quantity.
    /// </summary>
    public int Quantity { get; }

    /// <summary>
    /// Gets unit price in minor units.
    /// </summary>
    public long UnitPriceMinor { get; }

    /// <summary>
    /// Gets tax code.
    /// </summary>
    public string TaxCode { get; }

    /// <summary>
    /// Gets tax rate in basis points.
    /// </summary>
    public int TaxRateBasisPoints { get; }

    /// <summary>
    /// Gets a value indicating whether line is tax-inclusive.
    /// </summary>
    public bool IsTaxInclusive { get; }
}

/// <summary>
/// Payment payload for checkout finalization.
/// </summary>
public sealed record CheckoutPaymentRequest
{
    /// <summary>
    /// Initializes a new instance of the <see cref="CheckoutPaymentRequest"/> class.
    /// </summary>
    /// <param name="method">Payment method.</param>
    /// <param name="amountMinor">Payment amount in minor units.</param>
    /// <param name="reference">Optional payment reference.</param>
    public CheckoutPaymentRequest(PaymentMethod method, long amountMinor, string? reference = null)
    {
        if (amountMinor <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amountMinor), "Payment amount must be greater than zero.");
        }

        string? normalizedReference = string.IsNullOrWhiteSpace(reference) ? null : reference.Trim();
        if (method == PaymentMethod.ManualCard && normalizedReference is null)
        {
            throw new ArgumentException("Manual card payments require a reference.", nameof(reference));
        }

        Method = method;
        AmountMinor = amountMinor;
        Reference = normalizedReference;
    }

    /// <summary>
    /// Gets payment method.
    /// </summary>
    public PaymentMethod Method { get; }

    /// <summary>
    /// Gets payment amount in minor units.
    /// </summary>
    public long AmountMinor { get; }

    /// <summary>
    /// Gets optional reference value.
    /// </summary>
    public string? Reference { get; }
}
