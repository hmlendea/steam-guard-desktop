using System;
using System.Text;
using System.Text.Json;

namespace SteamGuardDesktop.Service.Confirmations
{
    /// <summary>
    /// Reads the expiry of a Steam JSON web token so that an expired access token can be renewed before it is used.
    /// </summary>
    public static class SteamTokenExpiryReader
    {
        private static int TokenComponentCount => 3;

        private static int PayloadComponentIndex => 1;

        private static int Base64PaddingBoundary => 4;

        /// <summary>
        /// Determines whether the specified token is expired, or expires within the supplied tolerance.
        /// </summary>
        /// <param name="token">The token to inspect.</param>
        /// <param name="tolerance">How long before its expiry the token should be treated as expired.</param>
        /// <param name="now">The current moment.</param>
        /// <returns><c>true</c> when the token is expired or expires within the tolerance.</returns>
        public static bool IsExpired(string token, TimeSpan tolerance, DateTimeOffset now)
        {
            if (string.IsNullOrWhiteSpace(token))
            {
                return true;
            }

            long? expiry = ReadExpiry(token);

            if (expiry is null)
            {
                return false;
            }

            return now.Add(tolerance).ToUnixTimeSeconds() >= expiry.Value;
        }

        /// <summary>
        /// Reads the expiry of the specified token.
        /// </summary>
        /// <param name="token">The token to inspect.</param>
        /// <returns>The expiry as a Unix timestamp, or <c>null</c> when it cannot be read.</returns>
        public static long? ReadExpiry(string token)
        {
            if (string.IsNullOrWhiteSpace(token))
            {
                return null;
            }

            string[] components = token.Split('.');

            if (components.Length != TokenComponentCount)
            {
                return null;
            }

            string payload = components[PayloadComponentIndex]
                .Replace('-', '+')
                .Replace('_', '/');

            int paddingLength = payload.Length % Base64PaddingBoundary;

            if (paddingLength > 0)
            {
                payload = payload.PadRight(payload.Length + Base64PaddingBoundary - paddingLength, '=');
            }

            try
            {
                byte[] payloadBytes = Convert.FromBase64String(payload);

                using JsonDocument document = JsonDocument.Parse(payloadBytes);

                if (!document.RootElement.TryGetProperty("exp", out JsonElement expiryElement))
                {
                    return null;
                }

                if (!expiryElement.TryGetInt64(out long expiry))
                {
                    return null;
                }

                return expiry;
            }
            catch (FormatException)
            {
                return null;
            }
            catch (JsonException)
            {
                return null;
            }
        }
    }
}
