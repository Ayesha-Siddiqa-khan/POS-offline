// -----------------------------------------------------------------------------
// File: Services/AuthService.cs
// Purpose: SQLite-backed local authentication/session service.
// Scope: Step 7 foundational auth infrastructure only.
// -----------------------------------------------------------------------------

using POS.Application.Abstractions;
using POS.Domain.Enums;
using POS.Infrastructure.Data;
using POS.Infrastructure.Data.Rows;
using POS.Infrastructure.Security;

namespace POS.Infrastructure.Services;

/// <summary>
/// Provides local username/password sign-in backed by SQLite users table.
/// </summary>
public sealed class AuthService : IAuthService
{
    private readonly ISqliteConnectionFactory _connectionFactory;
    private readonly IPasswordHasher _passwordHasher;
    private readonly SemaphoreSlim _sessionLock = new(1, 1);
    private AuthSession? _currentSession;

    /// <summary>
    /// Initializes a new instance of the <see cref="AuthService"/> class.
    /// </summary>
    /// <param name="connectionFactory">SQLite connection factory.</param>
    /// <param name="passwordHasher">Credential hasher/verifier.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="connectionFactory"/> or <paramref name="passwordHasher"/> is <see langword="null"/>.
    /// </exception>
    public AuthService(ISqliteConnectionFactory connectionFactory, IPasswordHasher passwordHasher)
    {
        _connectionFactory = connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));
        _passwordHasher = passwordHasher ?? throw new ArgumentNullException(nameof(passwordHasher));
    }

    /// <inheritdoc />
    public async Task<AuthResult> SignInAsync(
        string username,
        string pinOrPassword,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(username))
        {
            return AuthResult.Fail("Username is required.");
        }

        if (string.IsNullOrWhiteSpace(pinOrPassword))
        {
            return AuthResult.Fail("Password or PIN is required.");
        }

        cancellationToken.ThrowIfCancellationRequested();
        SQLite.SQLiteAsyncConnection connection = await _connectionFactory
            .GetConnectionAsync(cancellationToken)
            .ConfigureAwait(false);

        List<UserRow> users = await connection.QueryAsync<UserRow>(
            @"SELECT *
                FROM users
               WHERE lower(username) = lower(?)
               LIMIT 1;",
            username.Trim()).ConfigureAwait(false);

        UserRow? row = users.Count > 0 ? users[0] : null;
        if (row is null || row.IsActive != 1)
        {
            return AuthResult.Fail("Invalid username or password.");
        }

        if (!_passwordHasher.Verify(pinOrPassword, row.PasswordHash))
        {
            return AuthResult.Fail("Invalid username or password.");
        }

        if (!Enum.IsDefined(typeof(RoleType), row.Role))
        {
            return AuthResult.Fail("User role is invalid.");
        }

        AuthSession session = new(
            row.Id,
            row.Username,
            (RoleType)row.Role,
            DateTime.UtcNow);

        await _sessionLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            _currentSession = session;
        }
        finally
        {
            _sessionLock.Release();
        }

        return AuthResult.Success(session);
    }

    /// <inheritdoc />
    public async Task SignOutAsync(CancellationToken cancellationToken = default)
    {
        await _sessionLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            _currentSession = null;
        }
        finally
        {
            _sessionLock.Release();
        }
    }

    /// <inheritdoc />
    public async Task<AuthSession?> GetCurrentSessionAsync(CancellationToken cancellationToken = default)
    {
        await _sessionLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            return _currentSession;
        }
        finally
        {
            _sessionLock.Release();
        }
    }

    /// <inheritdoc />
    public bool IsAuthorizedFor(RoleType requiredRole, RoleType actualRole)
    {
        // Role values are intentionally ordered by privilege level.
        return actualRole >= requiredRole;
    }
}
