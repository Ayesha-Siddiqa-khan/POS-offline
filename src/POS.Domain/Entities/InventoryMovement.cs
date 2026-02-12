// -----------------------------------------------------------------------------
// File: Entities/InventoryMovement.cs
// Purpose: Represents immutable inventory in/out/adjustment events.
// Scope: Step 3 inventory movement domain modeling.
// -----------------------------------------------------------------------------

using POS.Domain.Common;
using POS.Domain.Enums;

namespace POS.Domain.Entities;

/// <summary>
/// Immutable inventory movement event record.
/// </summary>
public sealed class InventoryMovement : EntityBase
{
    /// <summary>
    /// Initializes a new instance of the <see cref="InventoryMovement"/> class.
    /// </summary>
    /// <param name="id">Stable movement ID.</param>
    /// <param name="branchId">Branch ID.</param>
    /// <param name="productId">Product ID.</param>
    /// <param name="productVariantId">Optional variant ID.</param>
    /// <param name="movementType">Movement type.</param>
    /// <param name="quantityDelta">Signed quantity delta.</param>
    /// <param name="reasonCode">Optional reason code (required for adjustment).</param>
    /// <param name="sourceDocumentType">Optional source document type.</param>
    /// <param name="sourceDocumentId">Optional source document ID.</param>
    /// <param name="occurredAtUtc">Optional event timestamp in UTC.</param>
    public InventoryMovement(
        string id,
        string branchId,
        string productId,
        string? productVariantId,
        InventoryMovementType movementType,
        int quantityDelta,
        string? reasonCode = null,
        string? sourceDocumentType = null,
        string? sourceDocumentId = null,
        DateTime? occurredAtUtc = null)
        : base(id, occurredAtUtc)
    {
        if (quantityDelta == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(quantityDelta), "Quantity delta cannot be zero.");
        }

        BranchId = EnsureRequiredText(branchId, nameof(branchId));
        ProductId = EnsureRequiredText(productId, nameof(productId));
        ProductVariantId = string.IsNullOrWhiteSpace(productVariantId) ? null : productVariantId.Trim();

        MovementType = movementType;
        QuantityDelta = quantityDelta;
        ValidateQuantityDirection(movementType, quantityDelta);

        ReasonCode = NormalizeReasonCode(reasonCode, movementType);
        SourceDocumentType = string.IsNullOrWhiteSpace(sourceDocumentType) ? null : sourceDocumentType.Trim();
        SourceDocumentId = string.IsNullOrWhiteSpace(sourceDocumentId) ? null : sourceDocumentId.Trim();

        OccurredAtUtc = CreatedAtUtc;
    }

    /// <summary>
    /// Gets branch ID.
    /// </summary>
    public string BranchId { get; }

    /// <summary>
    /// Gets product ID.
    /// </summary>
    public string ProductId { get; }

    /// <summary>
    /// Gets optional variant ID.
    /// </summary>
    public string? ProductVariantId { get; }

    /// <summary>
    /// Gets movement type.
    /// </summary>
    public InventoryMovementType MovementType { get; }

    /// <summary>
    /// Gets signed quantity delta.
    /// </summary>
    public int QuantityDelta { get; }

    /// <summary>
    /// Gets optional reason code.
    /// </summary>
    public string? ReasonCode { get; }

    /// <summary>
    /// Gets optional source document type.
    /// </summary>
    public string? SourceDocumentType { get; }

    /// <summary>
    /// Gets optional source document ID.
    /// </summary>
    public string? SourceDocumentId { get; }

    /// <summary>
    /// Gets UTC timestamp when movement occurred.
    /// </summary>
    public DateTime OccurredAtUtc { get; }

    private static string? NormalizeReasonCode(string? reasonCode, InventoryMovementType movementType)
    {
        string? normalized = string.IsNullOrWhiteSpace(reasonCode) ? null : reasonCode.Trim();

        if (movementType == InventoryMovementType.Adjustment && normalized is null)
        {
            throw new ArgumentException("Adjustment movements require a reason code.", nameof(reasonCode));
        }

        return normalized;
    }

    private static void ValidateQuantityDirection(InventoryMovementType movementType, int quantityDelta)
    {
        // Direction is enforced so stock math remains deterministic across events.
        switch (movementType)
        {
            case InventoryMovementType.StockIn:
            case InventoryMovementType.RefundIn:
            case InventoryMovementType.VoidReversal:
                if (quantityDelta < 0)
                {
                    throw new InvalidOperationException($"Movement type '{movementType}' requires a positive quantity delta.");
                }
                break;

            case InventoryMovementType.StockOut:
            case InventoryMovementType.SaleOut:
                if (quantityDelta > 0)
                {
                    throw new InvalidOperationException($"Movement type '{movementType}' requires a negative quantity delta.");
                }
                break;

            case InventoryMovementType.Adjustment:
                // Adjustment can be positive or negative; non-zero is already enforced.
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(movementType), movementType, "Unsupported movement type.");
        }
    }
}