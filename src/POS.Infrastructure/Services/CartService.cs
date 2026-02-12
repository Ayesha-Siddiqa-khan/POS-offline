// -----------------------------------------------------------------------------
// File: Services/CartService.cs
// Purpose: In-memory active cart service implementation.
// Scope: Step 12 cart infrastructure.
// -----------------------------------------------------------------------------

using POS.Application.Abstractions;
using POS.Domain.ValueObjects;

namespace POS.Infrastructure.Services;

/// <summary>
/// Provides thread-safe in-memory cart mutation and snapshot operations.
/// </summary>
public sealed class CartService : ICartService
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly List<MutableLine> _lines = [];
    private string? _currencyCode;

    /// <inheritdoc />
    public async Task<CartSnapshot> GetSnapshotAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            return BuildSnapshot();
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <inheritdoc />
    public async Task<CartSnapshot> AddLineAsync(CartLineInput line, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(line);

        ValidateLineInput(line);
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            EnsureCurrency(line.UnitPrice.CurrencyCode);

            _lines.Add(new MutableLine(
                Guid.NewGuid().ToString("N"),
                line.ProductId.Trim(),
                string.IsNullOrWhiteSpace(line.ProductVariantId) ? null : line.ProductVariantId.Trim(),
                line.Quantity,
                line.UnitPrice,
                line.TaxCode.Trim(),
                line.TaxRateBasisPoints,
                line.IsTaxInclusive));

            return BuildSnapshot();
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <inheritdoc />
    public async Task<CartSnapshot> UpdateLineQuantityAsync(
        string lineId,
        int quantity,
        CancellationToken cancellationToken = default)
    {
        string normalizedLineId = EnsureRequired(lineId, nameof(lineId));
        if (quantity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be greater than zero.");
        }

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            MutableLine? line = _lines.FirstOrDefault(item => item.LineId == normalizedLineId);
            if (line is null)
            {
                throw new KeyNotFoundException($"Cart line '{normalizedLineId}' was not found.");
            }

            line.Quantity = quantity;
            return BuildSnapshot();
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <inheritdoc />
    public async Task<CartSnapshot> RemoveLineAsync(string lineId, CancellationToken cancellationToken = default)
    {
        string normalizedLineId = EnsureRequired(lineId, nameof(lineId));

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            MutableLine? line = _lines.FirstOrDefault(item => item.LineId == normalizedLineId);
            if (line is null)
            {
                throw new KeyNotFoundException($"Cart line '{normalizedLineId}' was not found.");
            }

            _lines.Remove(line);
            if (_lines.Count == 0)
            {
                _currencyCode = null;
            }

            return BuildSnapshot();
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <inheritdoc />
    public async Task ClearAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            _lines.Clear();
            _currencyCode = null;
        }
        finally
        {
            _gate.Release();
        }
    }

    private CartSnapshot BuildSnapshot()
    {
        string currency = _currencyCode ?? "USD";
        Money subtotal = Money.Zero(currency);
        Money taxTotal = Money.Zero(currency);
        Money grandTotal = Money.Zero(currency);
        int itemCount = 0;
        List<CartLineSnapshot> lineSnapshots = new(_lines.Count);

        foreach (MutableLine line in _lines)
        {
            TaxRule taxRule = new(line.TaxCode, line.TaxRateBasisPoints, line.IsTaxInclusive);
            Money lineSubtotal = line.UnitPrice.Multiply(line.Quantity);
            Money lineTax = taxRule.CalculateTax(lineSubtotal);
            Money lineTotal = line.IsTaxInclusive ? lineSubtotal : lineSubtotal.Add(lineTax);

            subtotal = subtotal.Add(lineSubtotal);
            taxTotal = taxTotal.Add(lineTax);
            grandTotal = grandTotal.Add(lineTotal);
            itemCount = checked(itemCount + line.Quantity);

            lineSnapshots.Add(new CartLineSnapshot(
                line.LineId,
                line.ProductId,
                line.ProductVariantId,
                line.Quantity,
                line.UnitPrice,
                lineSubtotal,
                lineTax,
                lineTotal));
        }

        return new CartSnapshot(lineSnapshots, subtotal, taxTotal, grandTotal, itemCount);
    }

    private void EnsureCurrency(string currencyCode)
    {
        if (_currencyCode is null)
        {
            _currencyCode = currencyCode;
            return;
        }

        if (!_currencyCode.Equals(currencyCode, StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"Cart currency mismatch. Expected '{_currencyCode}', received '{currencyCode}'.");
        }
    }

    private static void ValidateLineInput(CartLineInput line)
    {
        _ = EnsureRequired(line.ProductId, nameof(line.ProductId));
        _ = EnsureRequired(line.TaxCode, nameof(line.TaxCode));

        if (line.Quantity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(line.Quantity), "Quantity must be greater than zero.");
        }

        if (line.UnitPrice.MinorAmount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(line.UnitPrice), "Unit price cannot be negative.");
        }

        if (line.TaxRateBasisPoints < 0 || line.TaxRateBasisPoints > 100_000)
        {
            throw new ArgumentOutOfRangeException(nameof(line.TaxRateBasisPoints), "Tax rate must be between 0 and 100000 basis points.");
        }
    }

    private static string EnsureRequired(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Value is required.", parameterName);
        }

        return value.Trim();
    }

    private sealed class MutableLine
    {
        public MutableLine(
            string lineId,
            string productId,
            string? productVariantId,
            int quantity,
            Money unitPrice,
            string taxCode,
            int taxRateBasisPoints,
            bool isTaxInclusive)
        {
            LineId = lineId;
            ProductId = productId;
            ProductVariantId = productVariantId;
            Quantity = quantity;
            UnitPrice = unitPrice;
            TaxCode = taxCode;
            TaxRateBasisPoints = taxRateBasisPoints;
            IsTaxInclusive = isTaxInclusive;
        }

        public string LineId { get; }

        public string ProductId { get; }

        public string? ProductVariantId { get; }

        public int Quantity { get; set; }

        public Money UnitPrice { get; }

        public string TaxCode { get; }

        public int TaxRateBasisPoints { get; }

        public bool IsTaxInclusive { get; }
    }
}
