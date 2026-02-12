// -----------------------------------------------------------------------------
// File: Infrastructure/Sha256PasswordHasherTests.cs
// Purpose: Validates deterministic hashing and verification behavior for local auth.
// Scope: Step 42 infrastructure security test coverage.
// -----------------------------------------------------------------------------

using POS.Infrastructure.Security;
using Xunit;

namespace POS.Tests.Infrastructure;

/// <summary>
/// Tests for <see cref="Sha256PasswordHasher"/>.
/// </summary>
public sealed class Sha256PasswordHasherTests
{
    /// <summary>
    /// Verifies hashing returns a prefixed 64-character SHA-256 hex digest.
    /// </summary>
    [Fact]
    public void Hash_WithValidPlainText_ShouldReturnPrefixedHash()
    {
        var hasher = new Sha256PasswordHasher();

        string hash = hasher.Hash("1234");

        Assert.StartsWith("sha256:", hash, StringComparison.Ordinal);
        Assert.Equal("sha256:03ac674216f3e15c761ee1a5e255f067953623c8b388b4459e13f978d7c846f4", hash);
        Assert.Equal(71, hash.Length);
    }

    /// <summary>
    /// Verifies hashing is deterministic for the same plaintext input.
    /// </summary>
    [Fact]
    public void Hash_WithSameInput_ShouldReturnSameHash()
    {
        var hasher = new Sha256PasswordHasher();

        string first = hasher.Hash("manager-pin");
        string second = hasher.Hash("manager-pin");

        Assert.Equal(first, second);
    }

    /// <summary>
    /// Verifies null, empty, or whitespace inputs are rejected.
    /// </summary>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Hash_WithInvalidPlainText_ShouldThrowArgumentException(string? plainText)
    {
        var hasher = new Sha256PasswordHasher();

        ArgumentException exception = Assert.Throws<ArgumentException>(() => hasher.Hash(plainText!));

        Assert.Equal("plainText", exception.ParamName);
    }

    /// <summary>
    /// Verifies prefixed hash verification succeeds for a valid plaintext/hash pair.
    /// </summary>
    [Fact]
    public void Verify_WithMatchingHash_ShouldReturnTrue()
    {
        var hasher = new Sha256PasswordHasher();
        string storedHash = hasher.Hash("cashier-pass");

        bool isValid = hasher.Verify("cashier-pass", storedHash);

        Assert.True(isValid);
    }

    /// <summary>
    /// Verifies case-insensitive comparison for prefixed hash storage.
    /// </summary>
    [Fact]
    public void Verify_WithUppercaseStoredHash_ShouldReturnTrue()
    {
        var hasher = new Sha256PasswordHasher();
        string storedHash = hasher.Hash("offline-pos").ToUpperInvariant();

        bool isValid = hasher.Verify("offline-pos", storedHash);

        Assert.True(isValid);
    }

    /// <summary>
    /// Verifies legacy non-prefixed storage compares plaintext directly.
    /// </summary>
    [Fact]
    public void Verify_WithLegacyPlainValue_ShouldMatchUsingOrdinalComparison()
    {
        var hasher = new Sha256PasswordHasher();

        Assert.True(hasher.Verify("1234", "1234"));
        Assert.False(hasher.Verify("1234", "12345"));
    }

    /// <summary>
    /// Verifies verification fails when plaintext or stored hash values are missing.
    /// </summary>
    [Theory]
    [InlineData(null, "sha256:abc")]
    [InlineData("", "sha256:abc")]
    [InlineData(" ", "sha256:abc")]
    [InlineData("pin", null)]
    [InlineData("pin", "")]
    [InlineData("pin", " ")]
    public void Verify_WithMissingValues_ShouldReturnFalse(string? plainText, string? storedHash)
    {
        var hasher = new Sha256PasswordHasher();

        bool isValid = hasher.Verify(plainText!, storedHash!);

        Assert.False(isValid);
    }
}
