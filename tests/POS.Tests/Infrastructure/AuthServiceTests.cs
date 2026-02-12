// -----------------------------------------------------------------------------
// File: Infrastructure/AuthServiceTests.cs
// Purpose: Validates SQLite-backed authentication behavior.
// Scope: Step 7 foundational auth infrastructure tests.
// -----------------------------------------------------------------------------

using System.Globalization;
using POS.Infrastructure.Security;
using POS.Infrastructure.Services;
using Xunit;

namespace POS.Tests.Infrastructure;

/// <summary>
/// Tests for <see cref="AuthService"/>.
/// </summary>
public sealed class AuthServiceTests
{
    /// <summary>
    /// Verifies successful sign-in and session creation for valid credentials.
    /// </summary>
    [Fact]
    public async Task SignInAsync_WithValidCredentials_ShouldReturnSuccess()
    {
        await using TestDatabaseScope database = await TestDatabaseScope.CreateAsync();
        var hasher = new Sha256PasswordHasher();

        string now = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture);
        string userId = Guid.NewGuid().ToString("N");
        string username = "manager";
        string password = "1234";

        var connection = await database.GetConnectionAsync();
        await connection.ExecuteAsync(
            @"INSERT INTO users (
                  id, username, display_name, password_hash, role, is_active, created_at_utc, updated_at_utc
              ) VALUES (?, ?, ?, ?, ?, ?, ?, ?);",
            userId,
            username,
            "Store Manager",
            hasher.Hash(password),
            2,
            1,
            now,
            now);

        var service = new AuthService(database.ConnectionFactory, hasher);
        var result = await service.SignInAsync(username, password);

        Assert.True(result.IsSuccess, result.FailureReason);
        Assert.NotNull(result.Session);
        Assert.Equal(userId, result.Session!.UserId);
        Assert.Equal(username, result.Session.Username);
        Assert.True(service.IsAuthorizedFor(POS.Domain.Enums.RoleType.Cashier, result.Session.Role));
    }

    /// <summary>
    /// Verifies invalid credentials produce a failed result without a session.
    /// </summary>
    [Fact]
    public async Task SignInAsync_WithInvalidCredentials_ShouldFail()
    {
        await using TestDatabaseScope database = await TestDatabaseScope.CreateAsync();
        var hasher = new Sha256PasswordHasher();

        string now = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture);
        var connection = await database.GetConnectionAsync();
        await connection.ExecuteAsync(
            @"INSERT INTO users (
                  id, username, display_name, password_hash, role, is_active, created_at_utc, updated_at_utc
              ) VALUES (?, ?, ?, ?, ?, ?, ?, ?);",
            Guid.NewGuid().ToString("N"),
            "cashier",
            "Cashier One",
            hasher.Hash("9999"),
            1,
            1,
            now,
            now);

        var service = new AuthService(database.ConnectionFactory, hasher);
        var result = await service.SignInAsync("cashier", "wrong-password");

        Assert.False(result.IsSuccess);
        Assert.Null(result.Session);
        Assert.NotNull(result.FailureReason);
    }
}
