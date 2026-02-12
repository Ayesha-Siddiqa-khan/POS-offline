// -----------------------------------------------------------------------------
// File: Enums/PaymentMethod.cs
// Purpose: Defines supported payment methods for v1 checkout.
// Scope: Step 3 sales/payment domain modeling.
// -----------------------------------------------------------------------------

namespace POS.Domain.Enums;

/// <summary>
/// Payment methods supported in the offline POS MVP.
/// </summary>
public enum PaymentMethod
{
    /// <summary>
    /// Cash payment recorded locally.
    /// </summary>
    Cash = 1,

    /// <summary>
    /// Manual card entry without gateway/device integration.
    /// </summary>
    ManualCard = 2
}