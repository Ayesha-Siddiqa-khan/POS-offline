// -----------------------------------------------------------------------------
// File: Entities/Sale.cs
// Purpose: Represents a POS sale transaction aggregate.
// Scope: Step 3 sales/cart/payment domain modeling.
// -----------------------------------------------------------------------------

using POS.Domain.Common;
using POS.Domain.Enums;
using POS.Domain.ValueObjects;

namespace POS.Domain.Entities;

/// <summary>
/// Sale aggregate root containing line and payment snapshots.
/// </summary>
public sealed class Sale : EntityBase
{
    private readonly List<SaleLine> _lines = new();
    private readonly List<Payment> _payments = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="Sale"/> class.
    /// </summary>
    /// <param name="id">Stable sale ID.</param>
    /// <param name="branchId">Branch ID.</param>
    /// <param name="registerId">Register ID.</param>
    /// <param name="cashierUserId">Cashier user ID.</param>
    /// <param name="currencyCode">Sale currency code.</param>
    /// <param name="createdAtUtc">Optional creation timestamp in UTC.</param>
    public Sale(
        string id,
        string branchId,
        string registerId,
        string cashierUserId,
        string currencyCode,
        DateTime? createdAtUtc = null)
        : base(id, createdAtUtc)
    {
        BranchId = EnsureRequiredText(branchId, nameof(branchId));
        RegisterId = EnsureRequiredText(registerId, nameof(registerId));
        CashierUserId = EnsureRequiredText(cashierUserId, nameof(cashierUserId));
        CurrencyCode = EnsureRequiredText(currencyCode, nameof(currencyCode)).ToUpperInvariant();

        Status = SaleStatus.Draft;
        Subtotal = Money.Zero(CurrencyCode);
        TaxTotal = Money.Zero(CurrencyCode);
        Total = Money.Zero(CurrencyCode);
        PaidTotal = Money.Zero(CurrencyCode);
    }

    /// <summary>
    /// Gets branch ID where this sale was created.
    /// </summary>
    public string BranchId { get; }

    /// <summary>
    /// Gets register ID where this sale was created.
    /// </summary>
    public string RegisterId { get; }

    /// <summary>
    /// Gets cashier user ID.
    /// </summary>
    public string CashierUserId { get; }

    /// <summary>
    /// Gets optional customer ID attached to this sale.
    /// </summary>
    public string? CustomerId { get; private set; }

    /// <summary>
    /// Gets sale currency code.
    /// </summary>
    public string CurrencyCode { get; }

    /// <summary>
    /// Gets sale status.
    /// </summary>
    public SaleStatus Status { get; private set; }

    /// <summary>
    /// Gets finalized timestamp in UTC.
    /// </summary>
    public DateTime? CompletedAtUtc { get; private set; }

    /// <summary>
    /// Gets void timestamp in UTC.
    /// </summary>
    public DateTime? VoidedAtUtc { get; private set; }

    /// <summary>
    /// Gets subtotal amount.
    /// </summary>
    public Money Subtotal { get; private set; }

    /// <summary>
    /// Gets tax total amount.
    /// </summary>
    public Money TaxTotal { get; private set; }

    /// <summary>
    /// Gets grand total amount.
    /// </summary>
    public Money Total { get; private set; }

    /// <summary>
    /// Gets total paid amount.
    /// </summary>
    public Money PaidTotal { get; private set; }

    /// <summary>
    /// Gets read-only line collection.
    /// </summary>
    public IReadOnlyList<SaleLine> Lines => _lines;

    /// <summary>
    /// Gets read-only payment collection.
    /// </summary>
    public IReadOnlyList<Payment> Payments => _payments;

    /// <summary>
    /// Attaches or clears a customer ID.
    /// </summary>
    /// <param name="customerId">Customer ID or null to clear.</param>
    /// <param name="updatedAtUtc">Optional update timestamp.</param>
    public void SetCustomer(string? customerId, DateTime? updatedAtUtc = null)
    {
        EnsureDraft();

        CustomerId = string.IsNullOrWhiteSpace(customerId) ? null : customerId.Trim();
        Touch(updatedAtUtc);
    }

    /// <summary>
    /// Adds a sale line while in draft state.
    /// </summary>
    /// <param name="line">Line to add.</param>
    /// <param name="updatedAtUtc">Optional update timestamp.</param>
    public void AddLine(SaleLine line, DateTime? updatedAtUtc = null)
    {
        EnsureDraft();

        ArgumentNullException.ThrowIfNull(line);
        EnsureSaleCurrency(line.LineTotal.CurrencyCode, nameof(line));

        if (_lines.Any(existing => existing.Id == line.Id))
        {
            throw new InvalidOperationException($"Line with ID '{line.Id}' already exists in sale '{Id}'.");
        }

        _lines.Add(line);
        RecalculateTotals();
        Touch(updatedAtUtc);
    }

    /// <summary>
    /// Removes a sale line while in draft state.
    /// </summary>
    /// <param name="lineId">Line ID to remove.</param>
    /// <param name="updatedAtUtc">Optional update timestamp.</param>
    public void RemoveLine(string lineId, DateTime? updatedAtUtc = null)
    {
        EnsureDraft();

        string normalizedLineId = EnsureRequiredText(lineId, nameof(lineId));
        SaleLine? line = _lines.FirstOrDefault(item => item.Id == normalizedLineId);
        if (line is null)
        {
            throw new KeyNotFoundException($"Line '{normalizedLineId}' was not found in sale '{Id}'.");
        }

        _lines.Remove(line);
        RecalculateTotals();
        Touch(updatedAtUtc);
    }

    /// <summary>
    /// Adds a payment while in draft state.
    /// </summary>
    /// <param name="payment">Payment to add.</param>
    /// <param name="updatedAtUtc">Optional update timestamp.</param>
    public void AddPayment(Payment payment, DateTime? updatedAtUtc = null)
    {
        EnsureDraft();

        ArgumentNullException.ThrowIfNull(payment);
        EnsureSaleCurrency(payment.Amount.CurrencyCode, nameof(payment));

        if (!payment.SaleId.Equals(Id, StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"Payment '{payment.Id}' does not belong to sale '{Id}'.");
        }

        if (_payments.Any(existing => existing.Id == payment.Id))
        {
            throw new InvalidOperationException($"Payment with ID '{payment.Id}' already exists in sale '{Id}'.");
        }

        _payments.Add(payment);
        RecalculateTotals();
        Touch(updatedAtUtc);
    }

    /// <summary>
    /// Finalizes sale when lines and payments satisfy constraints.
    /// </summary>
    /// <param name="completedAtUtc">Optional completion timestamp.</param>
    public void FinalizeSale(DateTime? completedAtUtc = null)
    {
        EnsureDraft();

        if (_lines.Count == 0)
        {
            throw new InvalidOperationException("Cannot finalize sale without line items.");
        }

        if (PaidTotal.MinorAmount < Total.MinorAmount)
        {
            throw new InvalidOperationException("Cannot finalize sale because payment total is less than sale total.");
        }

        Status = SaleStatus.Completed;
        CompletedAtUtc = EnsureUtc(completedAtUtc ?? DateTime.UtcNow, nameof(completedAtUtc));
        Touch(CompletedAtUtc);
    }

    /// <summary>
    /// Determines whether this sale can be voided at the supplied time.
    /// </summary>
    /// <param name="currentUtc">Current timestamp in UTC/local.</param>
    /// <returns>True when sale is completed on the same UTC date.</returns>
    public bool CanBeVoided(DateTime currentUtc)
    {
        if (Status != SaleStatus.Completed || CompletedAtUtc is null)
        {
            return false;
        }

        DateTime now = EnsureUtc(currentUtc, nameof(currentUtc));
        return CompletedAtUtc.Value.Date == now.Date;
    }

    /// <summary>
    /// Voids a completed sale if same-day policy allows it.
    /// </summary>
    /// <param name="currentUtc">Current timestamp.</param>
    /// <param name="updatedAtUtc">Optional update timestamp override.</param>
    public void Void(DateTime currentUtc, DateTime? updatedAtUtc = null)
    {
        if (!CanBeVoided(currentUtc))
        {
            throw new InvalidOperationException("Sale cannot be voided because it is either not completed or outside same-day policy.");
        }

        Status = SaleStatus.Voided;
        VoidedAtUtc = EnsureUtc(updatedAtUtc ?? currentUtc, nameof(updatedAtUtc));
        Touch(VoidedAtUtc);
    }

    /// <summary>
    /// Marks sale as partially or fully refunded.
    /// </summary>
    /// <param name="isFullyRefunded">True for full refund status; otherwise partial.</param>
    /// <param name="updatedAtUtc">Optional update timestamp.</param>
    public void MarkRefunded(bool isFullyRefunded, DateTime? updatedAtUtc = null)
    {
        if (Status is SaleStatus.Voided)
        {
            throw new InvalidOperationException("Voided sales cannot be marked as refunded.");
        }

        if (Status is not SaleStatus.Completed and not SaleStatus.RefundedPartially and not SaleStatus.RefundedFully)
        {
            throw new InvalidOperationException("Only completed sales can transition to a refunded state.");
        }

        Status = isFullyRefunded ? SaleStatus.RefundedFully : SaleStatus.RefundedPartially;
        Touch(updatedAtUtc);
    }

    private void EnsureDraft()
    {
        if (Status != SaleStatus.Draft)
        {
            throw new InvalidOperationException("Sale can only be edited while in Draft status.");
        }
    }

    private void EnsureSaleCurrency(string currencyCode, string parameterName)
    {
        if (!CurrencyCode.Equals(currencyCode, StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"Currency mismatch for '{parameterName}'. Expected '{CurrencyCode}', received '{currencyCode}'.");
        }
    }

    private void RecalculateTotals()
    {
        Subtotal = SumMoney(_lines.Select(line => line.LineSubtotal));
        TaxTotal = SumMoney(_lines.Select(line => line.TaxAmount));
        Total = SumMoney(_lines.Select(line => line.LineTotal));
        PaidTotal = SumMoney(_payments.Select(payment => payment.Amount));
    }

    private Money SumMoney(IEnumerable<Money> values)
    {
        long totalMinor = 0;

        foreach (Money value in values)
        {
            EnsureSaleCurrency(value.CurrencyCode, nameof(values));

            // checked preserves correctness for unexpected huge totals.
            totalMinor = checked(totalMinor + value.MinorAmount);
        }

        return new Money(totalMinor, CurrencyCode);
    }
}