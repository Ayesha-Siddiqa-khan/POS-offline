// -----------------------------------------------------------------------------
// File: UseCases/ValidateRefundPolicyUseCase.cs
// Purpose: Evaluates refund policy constraints before refund execution.
// Scope: Step 4 use-case skeletons.
// -----------------------------------------------------------------------------

using POS.Domain.Entities;
using POS.Domain.Enums;

namespace POS.Application.UseCases;

/// <summary>
/// Validates whether a refund request satisfies policy requirements.
/// </summary>
public sealed class ValidateRefundPolicyUseCase
{
    /// <summary>
    /// Default refund window in days.
    /// </summary>
    public const int DefaultRefundWindowDays = 30;

    /// <summary>
    /// Evaluates refund eligibility for a sale.
    /// </summary>
    /// <param name="sale">Sale to evaluate.</param>
    /// <param name="requestUtc">Refund request timestamp.</param>
    /// <param name="isManagerApproved">Indicates whether manager approval is present.</param>
    /// <param name="refundWindowDays">Maximum allowed refund window in days.</param>
    /// <returns>Policy evaluation result.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="sale"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="refundWindowDays"/> is invalid.</exception>
    public RefundPolicyEvaluation Evaluate(
        Sale sale,
        DateTime requestUtc,
        bool isManagerApproved,
        int refundWindowDays = DefaultRefundWindowDays)
    {
        ArgumentNullException.ThrowIfNull(sale);

        if (refundWindowDays <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(refundWindowDays), "Refund window must be greater than zero.");
        }

        DateTime requestAt = EnsureUtc(requestUtc, nameof(requestUtc));

        if (!isManagerApproved)
        {
            return RefundPolicyEvaluation.Deny("Manager approval is required.");
        }

        if (sale.Status == SaleStatus.Voided)
        {
            return RefundPolicyEvaluation.Deny("Voided sales cannot be refunded.");
        }

        if (sale.Status == SaleStatus.RefundedFully)
        {
            return RefundPolicyEvaluation.Deny("Sale is already fully refunded.");
        }

        if (sale.CompletedAtUtc is null)
        {
            return RefundPolicyEvaluation.Deny("Only completed sales are eligible for refund.");
        }

        DateTime completedAt = EnsureUtc(sale.CompletedAtUtc.Value, nameof(sale.CompletedAtUtc));
        if (requestAt < completedAt)
        {
            return RefundPolicyEvaluation.Deny("Refund request time cannot be earlier than sale completion time.");
        }

        double elapsedDays = (requestAt - completedAt).TotalDays;
        if (elapsedDays > refundWindowDays)
        {
            return RefundPolicyEvaluation.Deny($"Refund window exceeded ({refundWindowDays} days).", refundWindowDays, elapsedDays);
        }

        return RefundPolicyEvaluation.Allow(refundWindowDays, elapsedDays);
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
/// Refund policy evaluation result.
/// </summary>
public sealed record RefundPolicyEvaluation
{
    /// <summary>
    /// Initializes a new instance of the <see cref="RefundPolicyEvaluation"/> class.
    /// </summary>
    /// <param name="isAllowed">Indicates whether refund is allowed.</param>
    /// <param name="reason">Optional reason when denied.</param>
    /// <param name="windowDays">Policy window in days.</param>
    /// <param name="elapsedDays">Elapsed time from sale completion to request in days.</param>
    public RefundPolicyEvaluation(bool isAllowed, string? reason, int? windowDays, double? elapsedDays)
    {
        if (!isAllowed && string.IsNullOrWhiteSpace(reason))
        {
            throw new ArgumentException("Denied evaluations must include a reason.", nameof(reason));
        }

        IsAllowed = isAllowed;
        Reason = reason;
        WindowDays = windowDays;
        ElapsedDays = elapsedDays;
    }

    /// <summary>
    /// Gets a value indicating whether refund is allowed.
    /// </summary>
    public bool IsAllowed { get; }

    /// <summary>
    /// Gets reason text for denied evaluations.
    /// </summary>
    public string? Reason { get; }

    /// <summary>
    /// Gets configured window in days.
    /// </summary>
    public int? WindowDays { get; }

    /// <summary>
    /// Gets elapsed days from completion to request.
    /// </summary>
    public double? ElapsedDays { get; }

    /// <summary>
    /// Creates an allowed evaluation result.
    /// </summary>
    /// <param name="windowDays">Configured refund window.</param>
    /// <param name="elapsedDays">Elapsed days value.</param>
    /// <returns>Allowed evaluation.</returns>
    public static RefundPolicyEvaluation Allow(int? windowDays = null, double? elapsedDays = null)
    {
        return new RefundPolicyEvaluation(true, null, windowDays, elapsedDays);
    }

    /// <summary>
    /// Creates a denied evaluation result.
    /// </summary>
    /// <param name="reason">Denial reason.</param>
    /// <param name="windowDays">Configured refund window.</param>
    /// <param name="elapsedDays">Elapsed days value.</param>
    /// <returns>Denied evaluation.</returns>
    public static RefundPolicyEvaluation Deny(string reason, int? windowDays = null, double? elapsedDays = null)
    {
        return new RefundPolicyEvaluation(false, reason, windowDays, elapsedDays);
    }
}