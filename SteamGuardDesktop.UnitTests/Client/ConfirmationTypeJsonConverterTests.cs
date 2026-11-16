using System.Text.Json;

using NUnit.Framework;

using SteamGuardDesktop.Client.Steam;

namespace SteamGuardDesktop.UnitTests.Client
{
    [TestFixture]
    public sealed class ConfirmationTypeJsonConverterTests
    {
        private static JsonSerializerOptions Options => new()
        {
            Converters = { new ConfirmationTypeJsonConverter() }
        };

        [Test]
        public void GivenANumericConfirmationType_WhenDeserialisingIt_ThenTheNumberIsPreserved()
        {
            ConfirmationDataObject? confirmation = JsonSerializer.Deserialize<ConfirmationDataObject>(
                "{\"type\":2}",
                Options);

            Assert.That(confirmation?.Type, Is.EqualTo(2));
        }

        [Test]
        public void GivenAKnownStringConfirmationType_WhenDeserialisingIt_ThenItsDomainNumberIsReturned()
        {
            ConfirmationDataObject? confirmation = JsonSerializer.Deserialize<ConfirmationDataObject>(
                "{\"type\":\"trade\"}",
                Options);

            Assert.That(confirmation?.Type, Is.EqualTo(2));
        }

        [Test]
        public void GivenAnUnknownConfirmationType_WhenDeserialisingIt_ThenTheConfirmationRemainsVisibleAsUnsupported()
        {
            ConfirmationDataObject? confirmation = JsonSerializer.Deserialize<ConfirmationDataObject>(
                "{\"type\":\"future_type\"}",
                Options);

            Assert.That(confirmation?.Type, Is.EqualTo(0));
        }
    }
}
