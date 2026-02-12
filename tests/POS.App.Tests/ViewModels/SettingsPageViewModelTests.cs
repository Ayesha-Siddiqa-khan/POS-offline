// -----------------------------------------------------------------------------
// File: ViewModels/SettingsPageViewModelTests.cs
// Purpose: Verifies SettingsPageViewModel save/backup/auth behavior.
// Scope: Step 23 baseline viewmodel test coverage for settings workflows.
// -----------------------------------------------------------------------------

using POS.App.ViewModels;
using POS.Application.Abstractions;
using POS.Domain.Entities;
using POS.Domain.Enums;
using POS.Domain.ValueObjects;
using Xunit;

namespace POS.App.Tests.ViewModels;

/// <summary>
/// Tests for <see cref="SettingsPageViewModel"/>.
/// </summary>
public sealed class SettingsPageViewModelTests
{
    /// <summary>
    /// Verifies a second initialize call is ignored while the first load is in progress.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_WhenAlreadyBusy_ShouldSkipSecondLoad()
    {
        var started = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

        var settingsService = new FakeSettingsService
        {
            GetCurrencyCodeHandler = async cancellationToken =>
            {
                _ = cancellationToken;
                started.TrySetResult(true);
                await release.Task;
                return "USD";
            }
        };
        var authService = new FakeAuthService(
            new AuthSession("manager-1", "manager", RoleType.Manager, DateTime.UtcNow));
        var backupService = new FakeDatabaseBackupService();

        var viewModel = new SettingsPageViewModel(settingsService, authService, backupService);

        Task firstCall = viewModel.InitializeAsync();
        await started.Task;

        await viewModel.InitializeAsync();

        release.TrySetResult(true);
        await firstCall;

        Assert.Equal(1, settingsService.GetCurrencyCodeCallCount);
        Assert.False(viewModel.HasStatusError);
        Assert.Equal("Settings loaded.", viewModel.StatusMessage);
    }

    /// <summary>
    /// Verifies initialize loads persisted values and applies defaults for missing receipt text.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_WhenSettingsLoaded_ShouldPopulateFieldsAndApplyReceiptDefaults()
    {
        var settingsService = new FakeSettingsService
        {
            CurrencyCode = "EUR",
            DefaultTaxRule = new TaxRule("GST", 1500, true),
            AssignedBranchId = "branch-22",
            AssignedRegisterId = "register-09",
            ReceiptHeader = null,
            ReceiptFooter = null
        };
        var authService = new FakeAuthService(
            new AuthSession("manager-1", "manager", RoleType.Manager, DateTime.UtcNow));
        var backupService = new FakeDatabaseBackupService();

        var viewModel = new SettingsPageViewModel(settingsService, authService, backupService);

        await viewModel.InitializeAsync();

        Assert.False(viewModel.HasStatusError);
        Assert.Equal("Settings loaded.", viewModel.StatusMessage);
        Assert.Equal("EUR", viewModel.CurrencyCode);
        Assert.Equal("GST", viewModel.TaxCode);
        Assert.Equal("1500", viewModel.TaxRateBasisPoints);
        Assert.True(viewModel.IsTaxInclusive);
        Assert.Equal("branch-22", viewModel.AssignedBranchId);
        Assert.Equal("register-09", viewModel.AssignedRegisterId);
        Assert.Equal("OFFLINE POS RECEIPT", viewModel.ReceiptHeader);
        Assert.Equal("Thank you.", viewModel.ReceiptFooter);
    }

    /// <summary>
    /// Verifies save requires manager authorization and does not persist settings for cashier sessions.
    /// </summary>
    [Fact]
    public async Task SaveAsync_WhenUserIsNotManager_ShouldSetErrorAndSkipPersistence()
    {
        var settingsService = new FakeSettingsService();
        var authService = new FakeAuthService(
            new AuthSession("cashier-1", "cashier", RoleType.Cashier, DateTime.UtcNow));
        var backupService = new FakeDatabaseBackupService();

        var viewModel = new SettingsPageViewModel(settingsService, authService, backupService);

        await viewModel.SaveAsync();

        Assert.True(viewModel.HasStatusError);
        Assert.Equal("Manager sign-in is required to change settings.", viewModel.StatusMessage);
        Assert.Empty(settingsService.SavedSettings);
    }

    /// <summary>
    /// Verifies save validates currency format before persistence.
    /// </summary>
    [Fact]
    public async Task SaveAsync_WhenCurrencyIsInvalid_ShouldSetValidationError()
    {
        var settingsService = new FakeSettingsService();
        var authService = new FakeAuthService(
            new AuthSession("manager-1", "manager", RoleType.Manager, DateTime.UtcNow));
        var backupService = new FakeDatabaseBackupService();

        var viewModel = new SettingsPageViewModel(settingsService, authService, backupService)
        {
            CurrencyCode = "US"
        };

        await viewModel.SaveAsync();

        Assert.True(viewModel.HasStatusError);
        Assert.Equal("Currency code must be a 3-letter value.", viewModel.StatusMessage);
        Assert.Empty(settingsService.SavedSettings);
    }

    /// <summary>
    /// Verifies save validates tax code before persistence.
    /// </summary>
    [Fact]
    public async Task SaveAsync_WhenTaxCodeIsMissing_ShouldSetValidationError()
    {
        var settingsService = new FakeSettingsService();
        var authService = new FakeAuthService(
            new AuthSession("manager-1", "manager", RoleType.Manager, DateTime.UtcNow));
        var backupService = new FakeDatabaseBackupService();

        var viewModel = new SettingsPageViewModel(settingsService, authService, backupService)
        {
            TaxCode = "   "
        };

        await viewModel.SaveAsync();

        Assert.True(viewModel.HasStatusError);
        Assert.Equal("Tax code is required.", viewModel.StatusMessage);
        Assert.Empty(settingsService.SavedSettings);
    }

    /// <summary>
    /// Verifies save validates tax-rate numeric range before persistence.
    /// </summary>
    [Fact]
    public async Task SaveAsync_WhenTaxRateIsOutOfRange_ShouldSetValidationError()
    {
        var settingsService = new FakeSettingsService();
        var authService = new FakeAuthService(
            new AuthSession("manager-1", "manager", RoleType.Manager, DateTime.UtcNow));
        var backupService = new FakeDatabaseBackupService();

        var viewModel = new SettingsPageViewModel(settingsService, authService, backupService)
        {
            TaxRateBasisPoints = "100001"
        };

        await viewModel.SaveAsync();

        Assert.True(viewModel.HasStatusError);
        Assert.Equal("Tax rate must be an integer between 0 and 100000.", viewModel.StatusMessage);
        Assert.Empty(settingsService.SavedSettings);
    }

    /// <summary>
    /// Verifies save validates assigned branch identifier when empty.
    /// </summary>
    [Fact]
    public async Task SaveAsync_WhenAssignedBranchIdIsMissing_ShouldSetValidationError()
    {
        var settingsService = new FakeSettingsService();
        var authService = new FakeAuthService(
            new AuthSession("manager-1", "manager", RoleType.Manager, DateTime.UtcNow));
        var backupService = new FakeDatabaseBackupService();

        var viewModel = new SettingsPageViewModel(settingsService, authService, backupService)
        {
            AssignedBranchId = "   "
        };

        await viewModel.SaveAsync();

        Assert.True(viewModel.HasStatusError);
        Assert.Equal("Assigned branch ID is required.", viewModel.StatusMessage);
        Assert.Empty(settingsService.SavedSettings);
    }

    /// <summary>
    /// Verifies save validates assigned branch identifier maximum length.
    /// </summary>
    [Fact]
    public async Task SaveAsync_WhenAssignedBranchIdTooLong_ShouldSetValidationError()
    {
        var settingsService = new FakeSettingsService();
        var authService = new FakeAuthService(
            new AuthSession("manager-1", "manager", RoleType.Manager, DateTime.UtcNow));
        var backupService = new FakeDatabaseBackupService();

        var viewModel = new SettingsPageViewModel(settingsService, authService, backupService)
        {
            AssignedBranchId = new string('B', 65)
        };

        await viewModel.SaveAsync();

        Assert.True(viewModel.HasStatusError);
        Assert.Equal("Assigned branch ID must be 64 characters or fewer.", viewModel.StatusMessage);
        Assert.Empty(settingsService.SavedSettings);
    }

    /// <summary>
    /// Verifies save validates assigned register identifier maximum length.
    /// </summary>
    [Fact]
    public async Task SaveAsync_WhenAssignedRegisterIdTooLong_ShouldSetValidationError()
    {
        var settingsService = new FakeSettingsService();
        var authService = new FakeAuthService(
            new AuthSession("manager-1", "manager", RoleType.Manager, DateTime.UtcNow));
        var backupService = new FakeDatabaseBackupService();

        var viewModel = new SettingsPageViewModel(settingsService, authService, backupService)
        {
            AssignedRegisterId = new string('R', 65)
        };

        await viewModel.SaveAsync();

        Assert.True(viewModel.HasStatusError);
        Assert.Equal("Assigned register ID must be 64 characters or fewer.", viewModel.StatusMessage);
        Assert.Empty(settingsService.SavedSettings);
    }

    /// <summary>
    /// Verifies save validates assigned register identifier when empty.
    /// </summary>
    [Fact]
    public async Task SaveAsync_WhenAssignedRegisterIdIsMissing_ShouldSetValidationError()
    {
        var settingsService = new FakeSettingsService();
        var authService = new FakeAuthService(
            new AuthSession("manager-1", "manager", RoleType.Manager, DateTime.UtcNow));
        var backupService = new FakeDatabaseBackupService();

        var viewModel = new SettingsPageViewModel(settingsService, authService, backupService)
        {
            AssignedRegisterId = "   "
        };

        await viewModel.SaveAsync();

        Assert.True(viewModel.HasStatusError);
        Assert.Equal("Assigned register ID is required.", viewModel.StatusMessage);
        Assert.Empty(settingsService.SavedSettings);
    }

    /// <summary>
    /// Verifies save validates receipt header text when empty.
    /// </summary>
    [Fact]
    public async Task SaveAsync_WhenReceiptHeaderMissing_ShouldSetValidationError()
    {
        var settingsService = new FakeSettingsService();
        var authService = new FakeAuthService(
            new AuthSession("manager-1", "manager", RoleType.Manager, DateTime.UtcNow));
        var backupService = new FakeDatabaseBackupService();

        var viewModel = new SettingsPageViewModel(settingsService, authService, backupService)
        {
            ReceiptHeader = "   "
        };

        await viewModel.SaveAsync();

        Assert.True(viewModel.HasStatusError);
        Assert.Equal("Receipt header is required.", viewModel.StatusMessage);
        Assert.Empty(settingsService.SavedSettings);
    }

    /// <summary>
    /// Verifies save validates receipt header maximum length.
    /// </summary>
    [Fact]
    public async Task SaveAsync_WhenReceiptHeaderTooLong_ShouldSetValidationError()
    {
        var settingsService = new FakeSettingsService();
        var authService = new FakeAuthService(
            new AuthSession("manager-1", "manager", RoleType.Manager, DateTime.UtcNow));
        var backupService = new FakeDatabaseBackupService();

        var viewModel = new SettingsPageViewModel(settingsService, authService, backupService)
        {
            ReceiptHeader = new string('H', 81)
        };

        await viewModel.SaveAsync();

        Assert.True(viewModel.HasStatusError);
        Assert.Equal("Receipt header must be 80 characters or fewer.", viewModel.StatusMessage);
        Assert.Empty(settingsService.SavedSettings);
    }

    /// <summary>
    /// Verifies save validates receipt footer maximum length.
    /// </summary>
    [Fact]
    public async Task SaveAsync_WhenReceiptFooterTooLong_ShouldSetValidationError()
    {
        var settingsService = new FakeSettingsService();
        var authService = new FakeAuthService(
            new AuthSession("manager-1", "manager", RoleType.Manager, DateTime.UtcNow));
        var backupService = new FakeDatabaseBackupService();

        var viewModel = new SettingsPageViewModel(settingsService, authService, backupService)
        {
            ReceiptFooter = new string('F', 81)
        };

        await viewModel.SaveAsync();

        Assert.True(viewModel.HasStatusError);
        Assert.Equal("Receipt footer must be 80 characters or fewer.", viewModel.StatusMessage);
        Assert.Empty(settingsService.SavedSettings);
    }

    /// <summary>
    /// Verifies save validates receipt footer text when empty.
    /// </summary>
    [Fact]
    public async Task SaveAsync_WhenReceiptFooterMissing_ShouldSetValidationError()
    {
        var settingsService = new FakeSettingsService();
        var authService = new FakeAuthService(
            new AuthSession("manager-1", "manager", RoleType.Manager, DateTime.UtcNow));
        var backupService = new FakeDatabaseBackupService();

        var viewModel = new SettingsPageViewModel(settingsService, authService, backupService)
        {
            ReceiptFooter = "   "
        };

        await viewModel.SaveAsync();

        Assert.True(viewModel.HasStatusError);
        Assert.Equal("Receipt footer is required.", viewModel.StatusMessage);
        Assert.Empty(settingsService.SavedSettings);
    }

    /// <summary>
    /// Verifies save requires an active session before manager authorization checks.
    /// </summary>
    [Fact]
    public async Task SaveAsync_WhenNoSession_ShouldSetSignInRequiredErrorAndSkipPersistence()
    {
        var settingsService = new FakeSettingsService();
        var authService = new FakeAuthService(session: null);
        var backupService = new FakeDatabaseBackupService();

        var viewModel = new SettingsPageViewModel(settingsService, authService, backupService);

        await viewModel.SaveAsync();

        Assert.True(viewModel.HasStatusError);
        Assert.Equal("Sign in is required to change settings.", viewModel.StatusMessage);
        Assert.Empty(settingsService.SavedSettings);
    }

    /// <summary>
    /// Verifies persistence exceptions are surfaced as status errors.
    /// </summary>
    [Fact]
    public async Task SaveAsync_WhenSetThrows_ShouldSetErrorAndKeepStatusAsFailure()
    {
        var settingsService = new FakeSettingsService
        {
            SetException = new InvalidOperationException("persist failed")
        };
        var authService = new FakeAuthService(
            new AuthSession("manager-1", "manager", RoleType.Manager, DateTime.UtcNow));
        var backupService = new FakeDatabaseBackupService();

        var viewModel = new SettingsPageViewModel(settingsService, authService, backupService);
        await viewModel.SaveAsync();

        Assert.True(viewModel.HasStatusError);
        Assert.Equal("persist failed", viewModel.StatusMessage);
    }

    /// <summary>
    /// Verifies persistence exceptions with blank messages use fallback settings error text.
    /// </summary>
    [Fact]
    public async Task SaveAsync_WhenSetThrowsBlankMessage_ShouldUseFallbackErrorText()
    {
        var settingsService = new FakeSettingsService
        {
            SetException = new InvalidOperationException("   ")
        };
        var authService = new FakeAuthService(
            new AuthSession("manager-1", "manager", RoleType.Manager, DateTime.UtcNow));
        var backupService = new FakeDatabaseBackupService();

        var viewModel = new SettingsPageViewModel(settingsService, authService, backupService);
        await viewModel.SaveAsync();

        Assert.True(viewModel.HasStatusError);
        Assert.Equal("Settings operation failed.", viewModel.StatusMessage);
    }

    /// <summary>
    /// Verifies a second save call is ignored while the first save is in progress.
    /// </summary>
    [Fact]
    public async Task SaveAsync_WhenAlreadyBusy_ShouldSkipSecondSave()
    {
        var started = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        AuthSession session = new("manager-1", "manager", RoleType.Manager, DateTime.UtcNow);

        var settingsService = new FakeSettingsService();
        var authService = new FakeAuthService(session)
        {
            GetCurrentSessionHandler = async cancellationToken =>
            {
                _ = cancellationToken;
                started.TrySetResult(true);
                await release.Task;
                return session;
            }
        };
        var backupService = new FakeDatabaseBackupService();

        var viewModel = new SettingsPageViewModel(settingsService, authService, backupService);

        Task firstCall = viewModel.SaveAsync();
        await started.Task;

        await viewModel.SaveAsync();

        release.TrySetResult(true);
        await firstCall;

        Assert.Equal(1, authService.GetCurrentSessionCallCount);
        Assert.Equal(8, settingsService.SavedSettings.Count);
        Assert.False(viewModel.HasStatusError);
        Assert.Equal("Settings saved.", viewModel.StatusMessage);
    }

    /// <summary>
    /// Verifies save persists all expected keys with normalized values for manager sessions.
    /// </summary>
    [Fact]
    public async Task SaveAsync_WhenManagerAndInputsAreValid_ShouldPersistAllSettings()
    {
        var settingsService = new FakeSettingsService();
        var authService = new FakeAuthService(
            new AuthSession("manager-1", "manager", RoleType.Manager, DateTime.UtcNow));
        var backupService = new FakeDatabaseBackupService();

        var viewModel = new SettingsPageViewModel(settingsService, authService, backupService)
        {
            CurrencyCode = " usd ",
            TaxCode = " vat ",
            TaxRateBasisPoints = "750",
            IsTaxInclusive = true,
            AssignedBranchId = " branch-02 ",
            AssignedRegisterId = " register-07 ",
            ReceiptHeader = "  My Store  ",
            ReceiptFooter = "  Thanks!  "
        };

        await viewModel.SaveAsync();

        Assert.False(viewModel.HasStatusError);
        Assert.Equal("Settings saved.", viewModel.StatusMessage);
        Assert.Equal(8, settingsService.SavedSettings.Count);

        Dictionary<string, string> byKey = settingsService.SavedSettings
            .ToDictionary(static setting => setting.Key, static setting => setting.Value, StringComparer.Ordinal);

        Assert.Equal("USD", byKey["currency.code"]);
        Assert.Equal("vat", byKey["tax.default.code"]);
        Assert.Equal("750", byKey["tax.default.rate_bps"]);
        Assert.Equal("true", byKey["tax.default.inclusive"]);
        Assert.Equal("branch-02", byKey["assignment.branch_id"]);
        Assert.Equal("register-07", byKey["assignment.register_id"]);
        Assert.Equal("My Store", byKey["receipt.header"]);
        Assert.Equal("Thanks!", byKey["receipt.footer"]);
    }

    /// <summary>
    /// Verifies backup requires manager authorization.
    /// </summary>
    [Fact]
    public async Task CreateBackupAsync_WhenUserIsNotManager_ShouldFailAndSkipServiceCall()
    {
        var settingsService = new FakeSettingsService();
        var authService = new FakeAuthService(
            new AuthSession("cashier-1", "cashier", RoleType.Cashier, DateTime.UtcNow));
        var backupService = new FakeDatabaseBackupService();

        var viewModel = new SettingsPageViewModel(settingsService, authService, backupService);
        string? result = await viewModel.CreateBackupAsync();

        Assert.Null(result);
        Assert.True(viewModel.HasStatusError);
        Assert.Equal("Manager sign-in is required to change settings.", viewModel.StatusMessage);
        Assert.Equal(0, backupService.CreateBackupCallCount);
    }

    /// <summary>
    /// Verifies backup requires an active session before manager authorization checks.
    /// </summary>
    [Fact]
    public async Task CreateBackupAsync_WhenNoSession_ShouldSetSignInRequiredErrorAndSkipServiceCall()
    {
        var settingsService = new FakeSettingsService();
        var authService = new FakeAuthService(session: null);
        var backupService = new FakeDatabaseBackupService();

        var viewModel = new SettingsPageViewModel(settingsService, authService, backupService);
        string? result = await viewModel.CreateBackupAsync();

        Assert.Null(result);
        Assert.True(viewModel.HasStatusError);
        Assert.Equal("Sign in is required to change settings.", viewModel.StatusMessage);
        Assert.Equal(0, backupService.CreateBackupCallCount);
    }

    /// <summary>
    /// Verifies backup returns directory path and updates success status for managers.
    /// </summary>
    [Fact]
    public async Task CreateBackupAsync_WhenManager_ShouldReturnBackupPath()
    {
        var settingsService = new FakeSettingsService();
        var authService = new FakeAuthService(
            new AuthSession("manager-1", "manager", RoleType.Manager, DateTime.UtcNow));
        var backupService = new FakeDatabaseBackupService
        {
            NextResult = new DatabaseBackupResult(
                backupDirectory: @"C:\offline-pos\backups\20260212_220000",
                databaseFilePath: @"C:\offline-pos\backups\20260212_220000\pos.db",
                copiedFiles:
                [
                    @"C:\offline-pos\backups\20260212_220000\pos.db",
                    @"C:\offline-pos\backups\20260212_220000\pos.db-shm",
                    @"C:\offline-pos\backups\20260212_220000\pos.db-wal"
                ],
                createdAtUtc: DateTime.UtcNow)
        };

        var viewModel = new SettingsPageViewModel(settingsService, authService, backupService);
        string? backupPath = await viewModel.CreateBackupAsync();

        Assert.Equal(@"C:\offline-pos\backups\20260212_220000", backupPath);
        Assert.False(viewModel.HasStatusError);
        Assert.Equal("Backup created: 20260212_220000", viewModel.StatusMessage);
        Assert.Equal(1, backupService.CreateBackupCallCount);
    }

    /// <summary>
    /// Verifies backup failures are surfaced and return a null result.
    /// </summary>
    [Fact]
    public async Task CreateBackupAsync_WhenBackupThrows_ShouldSetErrorAndReturnNull()
    {
        var settingsService = new FakeSettingsService();
        var authService = new FakeAuthService(
            new AuthSession("manager-1", "manager", RoleType.Manager, DateTime.UtcNow));
        var backupService = new FakeDatabaseBackupService
        {
            CreateBackupException = new InvalidOperationException("backup service unavailable")
        };

        var viewModel = new SettingsPageViewModel(settingsService, authService, backupService);
        string? backupPath = await viewModel.CreateBackupAsync();

        Assert.Null(backupPath);
        Assert.True(viewModel.HasStatusError);
        Assert.Equal("backup service unavailable", viewModel.StatusMessage);
        Assert.Equal(1, backupService.CreateBackupCallCount);
    }

    /// <summary>
    /// Verifies backup exceptions with blank messages use fallback settings error text.
    /// </summary>
    [Fact]
    public async Task CreateBackupAsync_WhenBackupThrowsBlankMessage_ShouldSetFallbackErrorAndReturnNull()
    {
        var settingsService = new FakeSettingsService();
        var authService = new FakeAuthService(
            new AuthSession("manager-1", "manager", RoleType.Manager, DateTime.UtcNow));
        var backupService = new FakeDatabaseBackupService
        {
            CreateBackupException = new InvalidOperationException(" ")
        };

        var viewModel = new SettingsPageViewModel(settingsService, authService, backupService);
        string? backupPath = await viewModel.CreateBackupAsync();

        Assert.Null(backupPath);
        Assert.True(viewModel.HasStatusError);
        Assert.Equal("Settings operation failed.", viewModel.StatusMessage);
        Assert.Equal(1, backupService.CreateBackupCallCount);
    }

    /// <summary>
    /// Verifies a second backup call is ignored while the first backup workflow is in progress.
    /// </summary>
    [Fact]
    public async Task CreateBackupAsync_WhenAlreadyBusy_ShouldSkipSecondBackup()
    {
        var started = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        AuthSession session = new("manager-1", "manager", RoleType.Manager, DateTime.UtcNow);

        var settingsService = new FakeSettingsService();
        var authService = new FakeAuthService(session)
        {
            GetCurrentSessionHandler = async cancellationToken =>
            {
                _ = cancellationToken;
                started.TrySetResult(true);
                await release.Task;
                return session;
            }
        };
        var backupService = new FakeDatabaseBackupService();

        var viewModel = new SettingsPageViewModel(settingsService, authService, backupService);

        Task<string?> firstCall = viewModel.CreateBackupAsync();
        await started.Task;

        string? secondResult = await viewModel.CreateBackupAsync();

        release.TrySetResult(true);
        string? firstResult = await firstCall;

        Assert.Null(secondResult);
        Assert.NotNull(firstResult);
        Assert.Equal(1, authService.GetCurrentSessionCallCount);
        Assert.Equal(1, backupService.CreateBackupCallCount);
    }

    /// <summary>
    /// Verifies initialize surfaces dependency failures as status errors.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_WhenSettingsServiceThrows_ShouldSetErrorStatus()
    {
        var settingsService = new FakeSettingsService
        {
            GetCurrencyCodeException = new InvalidOperationException("load failed")
        };
        var authService = new FakeAuthService(
            new AuthSession("manager-1", "manager", RoleType.Manager, DateTime.UtcNow));
        var backupService = new FakeDatabaseBackupService();

        var viewModel = new SettingsPageViewModel(settingsService, authService, backupService);
        await viewModel.InitializeAsync();

        Assert.True(viewModel.HasStatusError);
        Assert.Equal("load failed", viewModel.StatusMessage);
    }

    /// <summary>
    /// Verifies initialize exceptions with blank messages use fallback settings error text.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_WhenSettingsServiceThrowsBlankMessage_ShouldSetFallbackErrorStatus()
    {
        var settingsService = new FakeSettingsService
        {
            GetCurrencyCodeException = new InvalidOperationException("   ")
        };
        var authService = new FakeAuthService(
            new AuthSession("manager-1", "manager", RoleType.Manager, DateTime.UtcNow));
        var backupService = new FakeDatabaseBackupService();

        var viewModel = new SettingsPageViewModel(settingsService, authService, backupService);
        await viewModel.InitializeAsync();

        Assert.True(viewModel.HasStatusError);
        Assert.Equal("Settings operation failed.", viewModel.StatusMessage);
    }

    /// <summary>
    /// Verifies sign-out success writes an informational status.
    /// </summary>
    [Fact]
    public async Task SignOutAsync_WhenSuccessful_ShouldSetSignedOutStatus()
    {
        var settingsService = new FakeSettingsService();
        var authService = new FakeAuthService(
            new AuthSession("manager-1", "manager", RoleType.Manager, DateTime.UtcNow));
        var backupService = new FakeDatabaseBackupService();

        var viewModel = new SettingsPageViewModel(settingsService, authService, backupService);
        await viewModel.SignOutAsync();

        Assert.False(viewModel.HasStatusError);
        Assert.Equal("Signed out.", viewModel.StatusMessage);
    }

    /// <summary>
    /// Verifies sign-out surfaces authentication service failures as status errors.
    /// </summary>
    [Fact]
    public async Task SignOutAsync_WhenAuthServiceThrows_ShouldSetErrorStatus()
    {
        var settingsService = new FakeSettingsService();
        var authService = new FakeAuthService(
            new AuthSession("manager-1", "manager", RoleType.Manager, DateTime.UtcNow))
        {
            SignOutException = new InvalidOperationException("sign-out failed")
        };
        var backupService = new FakeDatabaseBackupService();

        var viewModel = new SettingsPageViewModel(settingsService, authService, backupService);
        await viewModel.SignOutAsync();

        Assert.True(viewModel.HasStatusError);
        Assert.Equal("sign-out failed", viewModel.StatusMessage);
    }

    /// <summary>
    /// Verifies sign-out exceptions with blank messages use fallback settings error text.
    /// </summary>
    [Fact]
    public async Task SignOutAsync_WhenAuthServiceThrowsBlankMessage_ShouldSetFallbackErrorStatus()
    {
        var settingsService = new FakeSettingsService();
        var authService = new FakeAuthService(
            new AuthSession("manager-1", "manager", RoleType.Manager, DateTime.UtcNow))
        {
            SignOutException = new InvalidOperationException(" ")
        };
        var backupService = new FakeDatabaseBackupService();

        var viewModel = new SettingsPageViewModel(settingsService, authService, backupService);
        await viewModel.SignOutAsync();

        Assert.True(viewModel.HasStatusError);
        Assert.Equal("Settings operation failed.", viewModel.StatusMessage);
    }

    private sealed class FakeSettingsService : ISettingsService
    {
        public string CurrencyCode { get; set; } = "USD";

        public TaxRule? DefaultTaxRule { get; set; } = new("VAT", 500, false);

        public string? ReceiptHeader { get; set; } = "OFFLINE POS RECEIPT";

        public string? ReceiptFooter { get; set; } = "Thank you.";

        public string AssignedBranchId { get; set; } = "branch-default";

        public string AssignedRegisterId { get; set; } = "register-default";

        public Exception? GetCurrencyCodeException { get; set; }

        public Exception? SetException { get; set; }

        public Func<CancellationToken, Task<string>>? GetCurrencyCodeHandler { get; set; }

        public int GetCurrencyCodeCallCount { get; private set; }

        public List<AppSetting> SavedSettings { get; } = [];

        public Task<AppSetting?> GetAsync(string scope, string? scopeId, string key, CancellationToken cancellationToken = default)
        {
            return Task.FromResult<AppSetting?>(null);
        }

        public Task SetAsync(AppSetting setting, CancellationToken cancellationToken = default)
        {
            if (SetException is not null)
            {
                throw SetException;
            }

            SavedSettings.Add(setting);
            return Task.CompletedTask;
        }

        public Task<string> GetCurrencyCodeAsync(CancellationToken cancellationToken = default)
        {
            GetCurrencyCodeCallCount++;

            if (GetCurrencyCodeException is not null)
            {
                throw GetCurrencyCodeException;
            }

            if (GetCurrencyCodeHandler is not null)
            {
                return GetCurrencyCodeHandler(cancellationToken);
            }

            return Task.FromResult(CurrencyCode);
        }

        public Task<TaxRule?> GetDefaultTaxRuleAsync(CancellationToken cancellationToken = default)
        {
            return Task.FromResult(DefaultTaxRule);
        }

        public Task<string?> GetReceiptHeaderAsync(CancellationToken cancellationToken = default)
        {
            return Task.FromResult(ReceiptHeader);
        }

        public Task<string?> GetReceiptFooterAsync(CancellationToken cancellationToken = default)
        {
            return Task.FromResult(ReceiptFooter);
        }

        public Task<string> GetAssignedBranchIdAsync(CancellationToken cancellationToken = default)
        {
            return Task.FromResult(AssignedBranchId);
        }

        public Task<string> GetAssignedRegisterIdAsync(CancellationToken cancellationToken = default)
        {
            return Task.FromResult(AssignedRegisterId);
        }
    }

    private sealed class FakeAuthService : IAuthService
    {
        private readonly AuthSession? _session;

        public Exception? SignOutException { get; set; }

        public Func<CancellationToken, Task<AuthSession?>>? GetCurrentSessionHandler { get; set; }

        public int GetCurrentSessionCallCount { get; private set; }

        public FakeAuthService(AuthSession? session)
        {
            _session = session;
        }

        public Task<AuthResult> SignInAsync(string username, string pinOrPassword, CancellationToken cancellationToken = default)
        {
            return _session is null
                ? Task.FromResult(AuthResult.Fail("No fake session configured."))
                : Task.FromResult(AuthResult.Success(_session));
        }

        public Task SignOutAsync(CancellationToken cancellationToken = default)
        {
            if (SignOutException is not null)
            {
                throw SignOutException;
            }

            return Task.CompletedTask;
        }

        public Task<AuthSession?> GetCurrentSessionAsync(CancellationToken cancellationToken = default)
        {
            GetCurrentSessionCallCount++;

            if (GetCurrentSessionHandler is not null)
            {
                return GetCurrentSessionHandler(cancellationToken);
            }

            return Task.FromResult(_session);
        }

        public bool IsAuthorizedFor(RoleType requiredRole, RoleType actualRole)
        {
            // Mirrors runtime policy: higher enum value implies higher privilege.
            return actualRole >= requiredRole;
        }
    }

    private sealed class FakeDatabaseBackupService : IDatabaseBackupService
    {
        public int CreateBackupCallCount { get; private set; }

        public Exception? CreateBackupException { get; set; }

        public DatabaseBackupResult NextResult { get; set; } = new(
            backupDirectory: @"C:\offline-pos\backups\default",
            databaseFilePath: @"C:\offline-pos\backups\default\pos.db",
            copiedFiles:
            [
                @"C:\offline-pos\backups\default\pos.db"
            ],
            createdAtUtc: DateTime.UtcNow);

        public Task<DatabaseBackupResult> CreateBackupAsync(CancellationToken cancellationToken = default)
        {
            CreateBackupCallCount++;

            if (CreateBackupException is not null)
            {
                throw CreateBackupException;
            }

            return Task.FromResult(NextResult);
        }
    }
}
