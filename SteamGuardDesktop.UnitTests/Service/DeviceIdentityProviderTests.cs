using NUnit.Framework;

using SteamGuardDesktop.Service.Authenticator;

namespace SteamGuardDesktop.UnitTests.Service
{
    [TestFixture]
    public sealed class DeviceIdentityProviderTests
    {
        [TestCase("76561198028572203")]
        [TestCase("76561197960287930")]
        public void GivenASteamIdentifier_WhenDerivingTheDeviceIdentifier_ThenItIsPrefixedAndWellFormed(
            string steamIdentifier)
        {
            DeviceIdentityProvider provider = new();

            string deviceIdentifier = provider.DeriveDeviceIdentifier(steamIdentifier);

            Assert.That(deviceIdentifier, Does.StartWith("android:"));
            Assert.That(deviceIdentifier, Has.Length.EqualTo("android:".Length + 36));
        }

        [Test]
        public void GivenASteamIdentifier_WhenDerivingTheDeviceIdentifierTwice_ThenADistinctValueIsProducedEachTime()
        {
            DeviceIdentityProvider provider = new();

            string firstIdentifier = provider.DeriveDeviceIdentifier("76561198028572203");
            string secondIdentifier = provider.DeriveDeviceIdentifier("76561198028572203");

            Assert.That(firstIdentifier, Is.Not.EqualTo(secondIdentifier));
        }

        [Test]
        public void GivenNoSteamIdentifier_WhenDerivingTheDeviceIdentifier_ThenAnExceptionIsThrown()
        {
            DeviceIdentityProvider provider = new();

            Assert.Throws<System.ArgumentException>(() => provider.DeriveDeviceIdentifier(string.Empty));
        }
    }
}
