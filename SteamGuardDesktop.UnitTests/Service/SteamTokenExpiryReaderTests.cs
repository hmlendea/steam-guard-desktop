using System;

using NUnit.Framework;

using SteamGuardDesktop.Service.Confirmations;

namespace SteamGuardDesktop.UnitTests.Service
{
    [TestFixture]
    public sealed class SteamTokenExpiryReaderTests
    {
        private static readonly DateTimeOffset FixedMoment = DateTimeOffset.FromUnixTimeSeconds(1617591917);

        [Test]
        public void GivenATokenThatExpiresLater_WhenReadingItsExpiry_ThenTheExpiryIsReturned()
        {
            string token = BuildToken(FixedMoment.AddDays(1).ToUnixTimeSeconds());

            Assert.That(
                SteamTokenExpiryReader.ReadExpiry(token),
                Is.EqualTo(FixedMoment.AddDays(1).ToUnixTimeSeconds()));
        }

        [Test]
        public void GivenATokenThatExpiresLater_WhenCheckingWhetherItIsExpired_ThenItIsNot()
        {
            string token = BuildToken(FixedMoment.AddDays(1).ToUnixTimeSeconds());

            Assert.That(SteamTokenExpiryReader.IsExpired(token, TimeSpan.FromMinutes(5), FixedMoment), Is.False);
        }

        [Test]
        public void GivenATokenThatHasExpired_WhenCheckingWhetherItIsExpired_ThenItIs()
        {
            string token = BuildToken(FixedMoment.AddHours(-1).ToUnixTimeSeconds());

            Assert.That(SteamTokenExpiryReader.IsExpired(token, TimeSpan.FromMinutes(5), FixedMoment));
        }

        [Test]
        public void GivenATokenThatExpiresWithinTheTolerance_WhenCheckingWhetherItIsExpired_ThenItIs()
        {
            string token = BuildToken(FixedMoment.AddMinutes(2).ToUnixTimeSeconds());

            Assert.That(SteamTokenExpiryReader.IsExpired(token, TimeSpan.FromMinutes(5), FixedMoment));
        }

        [TestCase("")]
        [TestCase("   ")]
        [TestCase("not-a-token")]
        [TestCase("only.two")]
        public void GivenATokenThatIsNotAWebToken_WhenReadingItsExpiry_ThenNoExpiryIsReturned(string token)
            => Assert.That(SteamTokenExpiryReader.ReadExpiry(token), Is.Null);

        [Test]
        public void GivenAnEmptyToken_WhenCheckingWhetherItIsExpired_ThenItIsTreatedAsExpired()
            => Assert.That(SteamTokenExpiryReader.IsExpired(string.Empty, TimeSpan.Zero, FixedMoment));

        private static string BuildToken(long expiry)
        {
            string header = Encode("{\"alg\":\"none\"}");
            string payload = Encode($"{{\"exp\":{expiry},\"iss\":\"steam\"}}");

            return header + "." + payload + ".signature";
        }

        private static string Encode(string value) => Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(value))
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }
}