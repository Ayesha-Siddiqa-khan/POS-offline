// -----------------------------------------------------------------------------
// File: Security/Sha256PasswordHasher.cs
// Purpose: Implements deterministic local hashing for credential verification.
// Scope: Step 7 foundational auth infrastructure only.
// -----------------------------------------------------------------------------

using System.Security.Cryptography;
using System.Text;

namespace POS.Infrastructure.Security;

/// <summary>
/// SHA-256 based password hasher for local offline credential verification.
/// </summary>
/// <remarks>
/// V1 intentionally uses a deterministic format for compatibility with seeded/manual users.
/// A stronger KDF migration can be introduced in a future schema version.
/// </remarks>
public sealed class Sha256PasswordHasher : IPasswordHasher
{
    private const string Prefix = "sha256:";

    /// <inheritdoc />
    public string Hash(string plainText)
    {
        if (string.IsNullOrWhiteSpace(plainText))
        {
            throw new ArgumentException("Credential value is required.", nameof(plainText));
        }

        byte[] data = Encoding.UTF8.GetBytes(plainText);
        byte[] hash = SHA256.HashData(data);
        string hex = Convert.ToHexString(hash).ToLowerInvariant();
        return $"{Prefix}{hex}";
    }

    /// <inheritdoc />
    public bool Verify(string plainText, string storedHash)
    {
        if (string.IsNullOrWhiteSpace(plainText) || string.IsNullOrWhiteSpace(storedHash))
        {
            return false;
        }

        // Backward-compatible path: if legacy/plain hash format exists, compare directly.
        if (!storedHash.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase))
        {
            return string.Equals(storedHash, plainText, StringComparison.Ordinal);
        }

        string computed = Hash(plainText);
        return string.Equals(computed, storedHash, StringComparison.OrdinalIgnoreCase);
    }
}
