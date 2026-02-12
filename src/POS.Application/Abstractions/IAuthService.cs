// -----------------------------------------------------------------------------
// File: Abstractions/IAuthService.cs
// Purpose: Declares authentication/session contracts for the application layer.
// Scope: Step 4 service contract skeletons (no persistence implementation).
// -----------------------------------------------------------------------------

using POS.Domain.Enums;

namespace POS.Application.Abstractions;

/// <summary>
/// Provides local authentication and session operations.
/// </summary>
public interface IAuthService
{
    /// <summary>
    /// Attempts to sign in a user with local credentials.
    /// </summary>
    /// <param name="username">Username value.</param>
    /// <param name="pinOrPassword">PIN/password value.</param>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    /// <returns>A sign-in result containing success state and session payload.</returns>
    Task<AuthResult> SignInAsync(string username, string pinOrPassword, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ends the current user session.
    /// </summary>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    /// <returns>A task that completes when sign-out has finished.</returns>
    Task SignOutAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the currently active session if one exists.
    /// </summary>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    /// <returns>The active session, or <see langword="null"/> when no user is signed in.</returns>
    Task<AuthSession?> GetCurrentSessionAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks whether the user's role satisfies a required role.
    /// </summary>
    /// <param name="requiredRole">Required role for an operation.</param>
    /// <param name="actualRole">Actual role of the current user.</param>
    /// <returns><see langword="true"/> when authorization should be granted.</returns>
    bool IsAuthorizedFor(RoleType requiredRole, RoleType actualRole);
}

/// <summary>
/// Represents authenticated user session details.
/// </summary>
/// <param name="UserId">Stable user ID.</param>
/// <param name="Username">Username used for sign-in.</param>
/// <param name="Role">Resolved user role.</param>
/// <param name="SignedInAtUtc">UTC timestamp when sign-in occurred.</param>
public sealed record AuthSession(string UserId, string Username, RoleType Role, DateTime SignedInAtUtc);

/// <summary>
/// Represents a sign-in attempt result.
/// </summary>
public sealed record AuthResult
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AuthResult"/> class.
    /// </summary>
    /// <param name="isSuccess">Indicates whether sign-in succeeded.</param>
    /// <param name="failureReason">Optional failure reason.</param>
    /// <param name="session">Resolved session when sign-in succeeds.</param>
    public AuthResult(bool isSuccess, string? failureReason, AuthSession? session)
    {
        if (isSuccess && session is null)
        {
            throw new ArgumentException("Successful results must include a session.", nameof(session));
        }

        if (!isSuccess && string.IsNullOrWhiteSpace(failureReason))
        {
            throw new ArgumentException("Failed results must include a reason.", nameof(failureReason));
        }

        IsSuccess = isSuccess;
        FailureReason = failureReason;
        Session = session;
    }

    /// <summary>
    /// Gets a value indicating whether sign-in succeeded.
    /// </summary>
    public bool IsSuccess { get; }

    /// <summary>
    /// Gets failure reason when sign-in fails.
    /// </summary>
    public string? FailureReason { get; }

    /// <summary>
    /// Gets resolved session when sign-in succeeds.
    /// </summary>
    public AuthSession? Session { get; }

    /// <summary>
    /// Creates a successful authentication result.
    /// </summary>
    /// <param name="session">Established session payload.</param>
    /// <returns>A successful <see cref="AuthResult"/> instance.</returns>
    public static AuthResult Success(AuthSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        return new AuthResult(true, null, session);
    }

    /// <summary>
    /// Creates a failed authentication result.
    /// </summary>
    /// <param name="reason">Failure reason.</param>
    /// <returns>A failed <see cref="AuthResult"/> instance.</returns>
    public static AuthResult Fail(string reason)
    {
        return new AuthResult(false, reason, null);
    }
}