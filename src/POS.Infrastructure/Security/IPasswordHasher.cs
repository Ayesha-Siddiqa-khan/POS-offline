// -----------------------------------------------------------------------------
// File: Security/IPasswordHasher.cs
// Purpose: Defines password hashing and verification for local auth.
// Scope: Step 7 foundational auth infrastructure only.
// -----------------------------------------------------------------------------

namespace POS.Infrastructure.Security;

/// <summary>
/// Provides hashing and verification for local user credentials.
/// </summary>
public interface IPasswordHasher
{
    /// <summary>
    /// Hashes a plaintext password/PIN for storage.
    /// </summary>
    /// <param name="plainText">Plaintext password/PIN.</param>
    /// <returns>Encoded hash string.</returns>
    string Hash(string plainText);

    /// <summary>
    /// Verifies a plaintext password/PIN against a stored hash.
    /// </summary>
    /// <param name="plainText">Plaintext password/PIN.</param>
    /// <param name="storedHash">Stored hash value.</param>
    /// <returns><see langword="true"/> when verification succeeds.</returns>
    bool Verify(string plainText, string storedHash);
}
