// -----------------------------------------------------------------------------
// File: Enums/RoleType.cs
// Purpose: Defines user roles supported by the offline POS domain.
// Scope: Step 3 user/authorization domain modeling.
// -----------------------------------------------------------------------------

namespace POS.Domain.Enums;

/// <summary>
/// Application role types for v1 POS operations.
/// </summary>
public enum RoleType
{
    /// <summary>
    /// Cashier role focused on sales operations.
    /// </summary>
    Cashier = 1,

    /// <summary>
    /// Manager role with override and operational privileges.
    /// </summary>
    Manager = 2
}