using System.Collections.Generic;

using NUnit.Framework;

using SteamGuardDesktop.Configuration;
using SteamGuardDesktop.Domain.Account;
using SteamGuardDesktop.Domain.Authenticator;
using SteamGuardDesktop.Domain.Confirmations;
using SteamGuardDesktop.Service.Account;
using SteamGuardDesktop.Service.Configuration;
using SteamGuardDesktop.Service.Confirmations;
using SteamGuardDesktop.Service.Platform;
using SteamGuardDesktop.Service.Storage;
using SteamGuardDesktop.Service.Theming;
using SteamGuardDesktop.Service.Time;
using SteamGuardDesktop.UnitTests.Utils;
using SteamGuardDesktop.ViewModels;

namespace SteamGuardDesktop.UnitTests.ViewModels
{
    [TestFixture]
    public sealed class MainViewModelRemovalTests
    {
        private const string ValidSteamIdentifier = "76561198028572203";

        private StubAccountService accountService = null!;

        private MainViewModel viewModel = null!;

        [SetUp]
        public void SetUp()
        {
            accountService = new StubAccountService();
            viewModel = new MainViewModel(
                accountService,
                new StubConfirmationService(),
                new AuthenticatorViewModel(
                    new SteamGuardDesktop.Service.Authenticator.OtpCodeGenerator(
                        new SteamGuard.TOTP.SteamGuard(),
                        new FixedClock(System.DateTimeOffset.UnixEpoch)),
                    new FixedClock(System.DateTimeOffset.UnixEpoch)),
                new AccountSetupViewModel(new SteamGuardSettings()),
                new RecoveryViewModel(
                    new StubLoginService(),
                    new StubAuthenticatorManagementService(),
                    accountService),
                new StubClipboardWriter(),
                new StubThemeService(),
                new StubClockDriftService(),
                new StubTicker(),
                new SteamGuardSettings(),
                new StubSettingsStore(),
                new NuciLog.Core.NullLogger());
        }

        [Test]
        public void GivenAnAccount_WhenRemovingItWithoutConfirmation_ThenNothingIsDeleted()
        {
            viewModel.Load();
            viewModel.SelectedAccount = viewModel.Accounts[0];

            viewModel.RemoveSelectedAccount();

            Assert.That(accountService.RemovedIdentifier, Is.Empty);
            Assert.That(viewModel.HasFailure);
            Assert.That(viewModel.StatusMessage, Does.Contain("Removing the account"));
        }

        [Test]
        public void GivenARecoverySuccess_WhenTheMainViewReportsAFailure_ThenTheFailureIsVisible()
        {
            viewModel.Load();

            viewModel.Recovery.SteamIdentifier = ValidSteamIdentifier;
            viewModel.Recovery.AccessToken = "access-token-value";
            viewModel.Recovery.RefreshAuthenticatorStatus();

            Assert.That(viewModel.HasSuccess);

            viewModel.Authenticator.Clear();
            viewModel.CopyCode();

            Assert.That(viewModel.HasSuccess, Is.False);
            Assert.That(viewModel.HasFailure);
            Assert.That(viewModel.OutcomeMessage, Does.Contain("no code"));
        }

        [Test]
        public void GivenAnAccount_WhenRemovingItAfterConfirmation_ThenItIsDeleted()
        {
            viewModel.Load();
            viewModel.SelectedAccount = viewModel.Accounts[0];

            viewModel.IsDiscardConfirmed = true;

            viewModel.RemoveSelectedAccount();
            viewModel.RemoveSelectedAccount();

            Assert.That(accountService.RemovedIdentifier, Is.EqualTo(ValidSteamIdentifier));
        }

        [Test]
        public void GivenAnotherAccount_WhenRemovingItAfterConfirmingADifferentOne_ThenNothingIsDeleted()
        {
            viewModel.Load();
            viewModel.SelectedAccount = viewModel.Accounts[0];
            viewModel.RemoveSelectedAccount();

            viewModel.IsDiscardConfirmed = true;
            viewModel.SelectedAccount = viewModel.Accounts[1];

            viewModel.RemoveSelectedAccount();

            Assert.That(accountService.RemovedIdentifier, Is.Empty);
        }

        private sealed class StubAccountService : IAccountService
        {
            public string RemovedIdentifier { get; private set; } = string.Empty;

            public IEnumerable<SteamAccount> GetAccounts() =>
            [
                new SteamAccount { Identifier = ValidSteamIdentifier, SteamIdentifier = ValidSteamIdentifier },
                new SteamAccount { Identifier = "76561198000000000", SteamIdentifier = "76561198000000000" }
            ];

            public AccountSaveResult SaveAccount(SteamAccount account, AuthenticatorSecrets secrets) =>
                AccountSaveResult.Successful(account);

            public AccountRemovalResult RemoveAccount(string accountIdentifier)
            {
                RemovedIdentifier = accountIdentifier;

                return AccountRemovalResult.Successful();
            }

            public AuthenticatorSecrets? GetSecrets(SteamAccount account) => new()
            {
                SharedSecret = "DPNAMYILQFCAOTVS32XGGV3DSX5JYSP3",
                IdentitySecret = "GQP46b73Ws7gr8GmZFR0sDuau5c="
            };

            public bool IsAccountConfigured(string steamIdentifier) => true;

            public AccountImportResult ImportAccount(string filePath) =>
                AccountImportResult.Failed("Not supported by this stub.");

            public AccountAccessTokenResult SaveAccessToken(string steamIdentifier, string accessToken) =>
                AccountAccessTokenResult.Successful();

            public AccountAccessTokenResult SaveAccessToken(
                string steamIdentifier,
                string accessToken,
                string refreshToken) => AccountAccessTokenResult.Successful();

            public SecretStoreAvailability GetSecretStoreAvailability() => SecretStoreAvailability.Available;
        }

        private sealed class StubConfirmationService : IConfirmationService
        {
            public ConfirmationListResult GetConfirmations(SteamAccount account) =>
                ConfirmationListResult.Successful([]);

            public ConfirmationDetailsResult GetConfirmationDetails(
                SteamAccount account,
                string confirmationIdentifier) => ConfirmationDetailsResult.Successful(string.Empty);

            public ConfirmationDecisionResult ApplyDecision(
                SteamAccount account,
                ConfirmationDecision decision) => ConfirmationDecisionResult.Successful();
        }

        private sealed class StubClipboardWriter : IClipboardWriter
        {
            public bool Copy(string value) => true;
        }

        private sealed class StubThemeService : IThemeService
        {
            public AppTheme ApplyTheme() => AppTheme.Standard;

            public AppTheme GetCurrentTheme() => AppTheme.Standard;
        }

        private sealed class StubClockDriftService : IClockDriftService
        {
            public ClockDriftReport? Evaluate() => new() { IsSynchronised = true };
        }

        private sealed class StubTicker : ITicker
        {
            public event System.EventHandler? Tick
            {
                add { }
                remove { }
            }

            public void Start()
            {
            }

            public void Stop()
            {
            }
        }

        private sealed class StubSettingsStore : ISettingsStore
        {
            public SettingsSnapshot Load() => new();

            public bool Save(SettingsSnapshot snapshot) => true;
        }

        private sealed class StubLoginService : SteamGuardDesktop.Service.Login.ILoginService
        {
            public SteamGuardDesktop.Service.Login.LoginStartResult BeginLogin(
                SteamGuardDesktop.Domain.Login.LoginCredentials credentials) =>
                SteamGuardDesktop.Service.Login.LoginStartResult.Failed("Not supported by this stub.");

            public SteamGuardDesktop.Service.Login.LoginGuardResult SubmitGuardCode(
                SteamGuardDesktop.Domain.Login.LoginChallenge challenge,
                string guardCode,
                SteamGuardDesktop.Domain.Login.LoginGuardType guardType) =>
                SteamGuardDesktop.Service.Login.LoginGuardResult.Failed("Not supported by this stub.");

            public SteamGuardDesktop.Service.Login.LoginCompletionResult CompleteLogin(
                SteamGuardDesktop.Domain.Login.LoginChallenge challenge) =>
                SteamGuardDesktop.Service.Login.LoginCompletionResult.Failed("Not supported by this stub.");
        }

        private sealed class StubAuthenticatorManagementService
            : SteamGuardDesktop.Service.Authenticator.IAuthenticatorManagementService
        {
            public SteamGuardDesktop.Service.Authenticator.AuthenticatorStatusResult GetStatus(
                string steamIdentifier,
                string accessToken) =>
                SteamGuardDesktop.Service.Authenticator.AuthenticatorStatusResult.Successful(
                    new SteamGuardDesktop.Domain.Login.AuthenticatorStatus
                    {
                        HasMobileAuthenticator = true,
                        RevocationAttemptsRemaining = 3
                    });

            public SteamGuardDesktop.Service.Authenticator.AuthenticatorOperationResult RemoveAuthenticator(
                string steamIdentifier,
                string accessToken,
                string revocationCode) =>
                SteamGuardDesktop.Service.Authenticator.AuthenticatorOperationResult.Successful();

            public SteamGuardDesktop.Service.Authenticator.AuthenticatorEnrolmentResult AddAuthenticator(
                string steamIdentifier,
                string accessToken) =>
                SteamGuardDesktop.Service.Authenticator.AuthenticatorEnrolmentResult.Failed(
                    "Not supported by this stub.");

            public SteamGuardDesktop.Service.Authenticator.AuthenticatorOperationResult
                StartLostDeviceRecovery(string steamIdentifier, string accessToken) =>
                SteamGuardDesktop.Service.Authenticator.AuthenticatorOperationResult.Successful();

            public SteamGuardDesktop.Service.Authenticator.AuthenticatorOperationResult FinalizeAuthenticator(
                string steamIdentifier,
                string accessToken,
                SteamGuardDesktop.Domain.Login.EnrolledAuthenticator enrolledAuthenticator,
                string smsActivationCode) =>
                SteamGuardDesktop.Service.Authenticator.AuthenticatorOperationResult.Successful();

            public SteamGuardDesktop.Service.Authenticator.AuthenticatorEnrolmentResult RecoverAuthenticator(
                string steamIdentifier,
                string accessToken,
                string smsCode) =>
                SteamGuardDesktop.Service.Authenticator.AuthenticatorEnrolmentResult.Failed(
                    "Not supported by this stub.");

            public SteamGuardDesktop.Service.Authenticator.AuthenticatorOperationResult RemoveAllGuardCookies(
                string accessToken) =>
                SteamGuardDesktop.Service.Authenticator.AuthenticatorOperationResult.Successful();

            public AuthenticatorSecrets CreateSecrets(
                SteamGuardDesktop.Domain.Login.EnrolledAuthenticator enrolledAuthenticator) => new();
        }
    }
}