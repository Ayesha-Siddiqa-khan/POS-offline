// -----------------------------------------------------------------------------
// File: ViewModels/LoginPageViewModelTests.cs
// Purpose: Verifies LoginPageViewModel sign-in behavior and error handling.
// Scope: Step 27 baseline viewmodel test coverage for login workflows.
// -----------------------------------------------------------------------------

using POS.App.ViewModels;
using POS.Application.Abstractions;
using POS.Domain.Enums;
using Xunit;

namespace POS.App.Tests.ViewModels;

/// <summary>
/// Tests for <see cref="LoginPageViewModel"/>.
/// </summary>
public sealed class LoginPageViewModelTests
{
    /// <summary>
    /// Verifies a successful sign-in returns true and clears any prior error state.
    /// </summary>
    [Fact]
    public async Task SignInAsync_WhenAuthenticationSucceeds_ShouldReturnTrueAndClearError()
    {
        AuthSession session = new("cashier-1", "cashier", RoleType.Cashier, DateTime.UtcNow);
        var authService = new FakeAuthService();

        authService.EnqueueResult(AuthResult.Fail("Invalid username or PIN."));
        authService.EnqueueResult(AuthResult.Success(session));

        var viewModel = new LoginPageViewModel(authService)
        {
            Username = "cashier",
            Pin = "1234"
        };

        bool firstAttempt = await viewModel.SignInAsync();
        bool secondAttempt = await viewModel.SignInAsync();

        Assert.False(firstAttempt);
        Assert.True(secondAttempt);
        Assert.Equal(2, authService.SignInCallCount);
        Assert.False(viewModel.HasError);
        Assert.Equal(string.Empty, viewModel.ErrorMessage);
        Assert.False(viewModel.IsBusy);
    }

    /// <summary>
    /// Verifies failed authentication surfaces the returned failure reason.
    /// </summary>
    [Fact]
    public async Task SignInAsync_WhenAuthenticationFails_ShouldReturnFalseAndSetError()
    {
        var authService = new FakeAuthService();
        authService.EnqueueResult(AuthResult.Fail("Invalid username or PIN."));

        var viewModel = new LoginPageViewModel(authService)
        {
            Username = "cashier",
            Pin = "9999"
        };

        bool result = await viewModel.SignInAsync();

        Assert.False(result);
        Assert.True(viewModel.HasError);
        Assert.Equal("Invalid username or PIN.", viewModel.ErrorMessage);
        Assert.False(viewModel.IsBusy);
        Assert.Equal(1, authService.SignInCallCount);
    }

    /// <summary>
    /// Verifies exceptions from authentication are caught and surfaced as errors.
    /// </summary>
    [Fact]
    public async Task SignInAsync_WhenAuthenticationThrows_ShouldReturnFalseAndSetError()
    {
        var authService = new FakeAuthService
        {
            SignInHandler = static (_, _, _) => throw new InvalidOperationException("Authentication service unavailable.")
        };

        var viewModel = new LoginPageViewModel(authService)
        {
            Username = "cashier",
            Pin = "1234"
        };

        bool result = await viewModel.SignInAsync();

        Assert.False(result);
        Assert.True(viewModel.HasError);
        Assert.Equal("Authentication service unavailable.", viewModel.ErrorMessage);
        Assert.False(viewModel.IsBusy);
        Assert.Equal(1, authService.SignInCallCount);
    }

    /// <summary>
    /// Verifies empty exception messages are normalized to fallback error text.
    /// </summary>
    [Fact]
    public async Task SignInAsync_WhenAuthenticationThrowsEmptyMessage_ShouldUseFallbackError()
    {
        var authService = new FakeAuthService
        {
            SignInHandler = static (_, _, _) => throw new InvalidOperationException(string.Empty)
        };

        var viewModel = new LoginPageViewModel(authService)
        {
            Username = "cashier",
            Pin = "1234"
        };

        bool result = await viewModel.SignInAsync();

        Assert.False(result);
        Assert.True(viewModel.HasError);
        Assert.Equal("An unknown error occurred.", viewModel.ErrorMessage);
        Assert.False(viewModel.IsBusy);
        Assert.Equal(1, authService.SignInCallCount);
    }

    /// <summary>
    /// Verifies whitespace-only exception messages are normalized to fallback error text.
    /// </summary>
    [Fact]
    public async Task SignInAsync_WhenAuthenticationThrowsWhitespaceMessage_ShouldUseFallbackError()
    {
        var authService = new FakeAuthService
        {
            SignInHandler = static (_, _, _) => throw new InvalidOperationException("   ")
        };

        var viewModel = new LoginPageViewModel(authService)
        {
            Username = "cashier",
            Pin = "1234"
        };

        bool result = await viewModel.SignInAsync();

        Assert.False(result);
        Assert.True(viewModel.HasError);
        Assert.Equal("An unknown error occurred.", viewModel.ErrorMessage);
        Assert.False(viewModel.IsBusy);
        Assert.Equal(1, authService.SignInCallCount);
    }

    /// <summary>
    /// Verifies a second sign-in request is rejected while the first attempt is in progress.
    /// </summary>
    [Fact]
    public async Task SignInAsync_WhenAlreadyBusy_ShouldReturnFalseWithoutStartingSecondRequest()
    {
        AuthSession session = new("cashier-1", "cashier", RoleType.Cashier, DateTime.UtcNow);
        var firstCallStarted = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseFirstCall = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

        var authService = new FakeAuthService
        {
            SignInHandler = async (_, _, _) =>
            {
                firstCallStarted.TrySetResult(true);
                await releaseFirstCall.Task;
                return AuthResult.Success(session);
            }
        };

        var viewModel = new LoginPageViewModel(authService)
        {
            Username = "cashier",
            Pin = "1234"
        };

        Task<bool> firstAttemptTask = viewModel.SignInAsync();
        await firstCallStarted.Task;

        bool secondAttemptResult = await viewModel.SignInAsync();

        releaseFirstCall.TrySetResult(true);
        bool firstAttemptResult = await firstAttemptTask;

        Assert.True(firstAttemptResult);
        Assert.False(secondAttemptResult);
        Assert.Equal(1, authService.SignInCallCount);
        Assert.False(viewModel.HasError);
        Assert.False(viewModel.IsBusy);
    }

    private sealed class FakeAuthService : IAuthService
    {
        private readonly Queue<AuthResult> _queuedResults = new();

        public Func<string, string, CancellationToken, Task<AuthResult>>? SignInHandler { get; set; }

        public int SignInCallCount { get; private set; }

        public void EnqueueResult(AuthResult result)
        {
            _queuedResults.Enqueue(result);
        }

        public Task<AuthResult> SignInAsync(string username, string pinOrPassword, CancellationToken cancellationToken = default)
        {
            SignInCallCount++;

            if (SignInHandler is not null)
            {
                return SignInHandler(username, pinOrPassword, cancellationToken);
            }

            if (_queuedResults.Count > 0)
            {
                return Task.FromResult(_queuedResults.Dequeue());
            }

            return Task.FromResult(AuthResult.Fail("No fake authentication result configured."));
        }

        public Task SignOutAsync(CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        public Task<AuthSession?> GetCurrentSessionAsync(CancellationToken cancellationToken = default)
        {
            return Task.FromResult<AuthSession?>(null);
        }

        public bool IsAuthorizedFor(RoleType requiredRole, RoleType actualRole)
        {
            return actualRole >= requiredRole;
        }
    }
}
