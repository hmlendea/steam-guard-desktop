using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SteamGuardDesktop.Client.Steam
{
    /// <summary>
    /// Reads the confirmation type reported by Steam, which is sent either as a number or as a name.
    /// </summary>
    /// <remarks>
    /// Steam has reported the field in both forms, and it also reports types that this application does not know.
    /// An unfamiliar value must not fail the whole list, because one unknown confirmation would then hide every
    /// other pending confirmation, so an unreadable value is reported as zero.
    /// </remarks>
    public sealed class ConfirmationTypeJsonConverter : JsonConverter<int>
    {
        private static int UnknownType => 0;

        /// <inheritdoc />
        public override int Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Number && reader.TryGetInt32(out int reportedType))
            {
                return reportedType;
            }

            if (reader.TokenType != JsonTokenType.String)
            {
                return UnknownType;
            }

            string? reportedName = reader.GetString();

            if (string.IsNullOrWhiteSpace(reportedName))
            {
                return UnknownType;
            }

            if (int.TryParse(reportedName, out int parsedType))
            {
                return parsedType;
            }

            return MapReportedName(reportedName);
        }

        /// <inheritdoc />
        public override void Write(Utf8JsonWriter writer, int value, JsonSerializerOptions options)
        {
            ArgumentNullException.ThrowIfNull(writer, nameof(writer));

            writer.WriteNumberValue(value);
        }

        private static int MapReportedName(string reportedName)
        {
            if (string.Equals(reportedName, "test", StringComparison.OrdinalIgnoreCase))
            {
                return 1;
            }

            if (string.Equals(reportedName, "trade", StringComparison.OrdinalIgnoreCase))
            {
                return 2;
            }

            if (string.Equals(reportedName, "market_sell_transaction", StringComparison.OrdinalIgnoreCase))
            {
                return 3;
            }

            if (string.Equals(reportedName, "feature_opt_out", StringComparison.OrdinalIgnoreCase))
            {
                return 4;
            }

            if (string.Equals(reportedName, "phone_number_change", StringComparison.OrdinalIgnoreCase))
            {
                return 5;
            }

            if (string.Equals(reportedName, "account_recovery", StringComparison.OrdinalIgnoreCase))
            {
                return 6;
            }

            if (string.Equals(reportedName, "api_key_creation", StringComparison.OrdinalIgnoreCase))
            {
                return 9;
            }

            if (string.Equals(reportedName, "join_steam_family", StringComparison.OrdinalIgnoreCase))
            {
                return 11;
            }

            return UnknownType;
        }
    }
}
