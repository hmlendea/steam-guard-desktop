using System;
using System.Collections.Generic;

using NuciLog.Core;

using SteamGuardDesktop.Client.Steam;
using SteamGuardDesktop.Domain.Account;
using SteamGuardDesktop.Domain.Authenticator;
using SteamGuardDesktop.Domain.Confirmations;
using SteamGuardDesktop.Domain.Login;
using SteamGuardDesktop.Domain.Steam;
using SteamGuardDesktop.Logging;
using SteamGuardDesktop.Service.Account;
using SteamGuardDesktop.Service.Time;

namespace SteamGuardDesktop.Service.Confirmations
{
    /// <summary>
    /// Coordinates the pending confirmations of an account.
    /// </summary>
    public sealed class ConfirmationService(
        ISteamConfirmationClient steamClient,
        ISteamAuthenticationClient authenticationClient,
        IAccountService accountService,
        IClock clock,
        ILogger logger) : IConfirmationService
    {
        private static TimeSpan TokenRenewalTolerance => TimeSpan.FromMinutes(5);
        /// <inheritdoc />
        public ConfirmationListResult GetConfirmations(SteamAccount account)
        {
            ArgumentNullException.ThrowIfNull(account, nameof(account));

            ConfirmationRequestContext? context = BuildContext(account);

            if (context is null)
            {
                logger.Warn(
                    SteamGuardOperation.LoadConfirmations,
                    OperationStatus.Failure,
                    new LogInfo(SteamGuardInfoKey.AccountIdentifier, account.Identifier));

                return ConfirmationListResult.Failed("The account secrets are unavailable.", false);
            }

            SteamClientResult<IEnumerable<Confirmation>> result = steamClient.GetConfirmations(context);

            if (!result.IsSuccessful)
            {
                return ConfirmationListResult.Failed(result.FailureReason, result.RequiresAuthentication);
            }

            return ConfirmationListResult.Successful(result.Value ?? []);
        }

        /// <inheritdoc />
        public ConfirmationDecisionResult ApplyDecision(SteamAccount account, ConfirmationDecision decision)
        {
            ArgumentNullException.ThrowIfNull(account, nameof(account));
            ArgumentNullException.ThrowIfNull(decision, nameof(decision));

            ConfirmationRequestContext? context = BuildContext(account);

            if (context is null)
            {
                return ConfirmationDecisionResult.Failed("The account secrets are unavailable.", false);
            }

            SteamClientResult<bool> result = steamClient.ApplyDecision(context, decision);

            if (!result.IsSuccessful)
            {
                logger.Warn(
                    SteamGuardOperation.ApplyConfirmationDecision,
                    OperationStatus.Failure,
                    new LogInfo(SteamGuardInfoKey.SteamOperation, decision.OperationName));

                return ConfirmationDecisionResult.Failed(result.FailureReason, result.RequiresAuthentication);
            }

            return ConfirmationDecisionResult.Successful();
        }

        /// <inheritdoc />
        public ConfirmationDetailsResult GetConfirmationDetails(SteamAccount account, string confirmationIdentifier)
        {
            ArgumentNullException.ThrowIfNull(account, nameof(account));
            ArgumentException.ThrowIfNullOrWhiteSpace(confirmationIdentifier, nameof(confirmationIdentifier));

            ConfirmationRequestContext? context = BuildContext(account);

            if (context is null)
            {
                return ConfirmationDetailsResult.Failed("The account secrets are unavailable.");
            }
            SteamClientResult<string> result = steamClient.GetConfirmationDetails(context, confirmationIdentifier);

            if (!result.IsSuccessful)
            {
                return ConfirmationDetailsResult.Failed(result.FailureReason);
            }

            return ConfirmationDetailsResult.Successful(result.Value ?? string.Empty);
        }

        private ConfirmationRequestContext? BuildContext(SteamAccount account)
        {
            AuthenticatorSecrets? secrets = accountService.GetSecrets(account);

            if (secrets is null || !secrets.AreSecretsPresent)
            {
                return null;
            }

            string accessToken = RenewAccessTokenIfExpired(account, secrets);

            return new ConfirmationRequestContext
            {
                DeviceIdentifier = account.DeviceIdentifier,
                IdentitySecret = secrets.IdentitySecret,
                Session = new SteamSession
                {
                    SteamIdentifier = account.SteamIdentifier,
                    AccessToken = accessToken
                }
            };
        }

        private string RenewAccessTokenIfExpired(SteamAccount account, AuthenticatorSecrets secrets)
        {
            if (!SteamTokenExpiryReader.IsExpired(secrets.AccessToken, TokenRenewalTolerance, clock.GetUtcNow()))
            {
                return secrets.AccessToken;
            }

            if (string.IsNullOrWhiteSpace(secrets.RefreshToken))
            {
                return secrets.AccessToken;
            }

            SteamClientResult<LoginTokens> refreshResult = authenticationClient.RefreshAccessToken(
                account.SteamIdentifier,
                secrets.RefreshToken);

            if (!refreshResult.IsSuccessful || refreshResult.Value is null)
            {
                logger.Warn(
                    SteamGuardOperation.RefreshAccessToken,
                    OperationStatus.Failure,
                    new LogInfo(SteamGuardInfoKey.AccountIdentifier, account.Identifier));

                return secrets.AccessToken;
            }

            accountService.SaveAccessToken(
                account.SteamIdentifier,
                refreshResult.Value.AccessToken,
                refreshResult.Value.RefreshToken);

            return refreshResult.Value.AccessToken;
        }
    }
}
