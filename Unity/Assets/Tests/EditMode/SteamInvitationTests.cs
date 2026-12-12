using NUnit.Framework;
using Werewolf.Multiplayer;

namespace Werewolf.Multiplayer.Tests
{
    public sealed class SteamInvitationTests
    {
        [TestCase(null)]
        [TestCase("")]
        [TestCase("WG481:123")]
        [TestCase("WG480:")]
        [TestCase("WG480:0")]
        [TestCase("WG480:-1")]
        [TestCase("WG480:+1")]
        [TestCase("WG480:123abc")]
        [TestCase("WG480:123 ")]
        [TestCase(" WG480:123")]
        public void InvalidOrAmbiguousCodeIsRejected(string code)
        {
            Assert.IsFalse(SteamOnline.TryParseCode(code, out var id));
            Assert.AreEqual(0UL, id);
        }

        [Test]
        public void ValidCodeParsesExactLobbyId()
        {
            Assert.IsTrue(SteamOnline.TryParseCode("WG480:76561198000000001", out var id));
            Assert.AreEqual(76561198000000001UL, id);
        }
    }
}
