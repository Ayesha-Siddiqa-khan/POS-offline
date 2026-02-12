// -----------------------------------------------------------------------------
// File: SmokeTests.cs
// Purpose: Provides a baseline test to validate test infrastructure wiring.
// Scope: Step 1 scaffold verification only.
// -----------------------------------------------------------------------------

namespace POS.Tests;

using Xunit;

/// <summary>
/// Baseline smoke tests for solution scaffolding.
/// </summary>
public sealed class SmokeTests
{
    /// <summary>
    /// Verifies that the unit test project executes successfully.
    /// </summary>
    [Fact]
    public void SmokeTest_ShouldPass()
    {
        // The assertion intentionally validates the test pipeline only.
        Assert.True(true);
    }
}
