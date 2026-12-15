using System;

namespace SteamGuardDesktop.Service.Authenticator
{
    /// <summary>
    /// Produces the device identifier that Steam expects for a mobile authenticator.
    /// </summary>
    /// <remarks>
    /// Steam treats the identifier as an opaque value that the client chooses when it enrols, so it is generated
    /// once per account rather than derived from the account. It must stay stable for that account afterwards,
    /// because the confirmation endpoints report it and an issued identifier must never be replaced.
    /// </remarks>
    public sealed class DeviceIdentityProvider : IDeviceIdentityProvider
    {
        private static string DevicePrefix => "android:";

        /// <inheritdoc />
        public string DeriveDeviceIdentifier(string steamIdentifier)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(steamIdentifier, nameof(steamIdentifier));

            return DevicePrefix + Guid.NewGuid();
        }
    }
}
