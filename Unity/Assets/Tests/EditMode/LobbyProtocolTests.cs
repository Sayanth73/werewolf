using System;
using System.Linq;
using NUnit.Framework;
using Werewolf.Multiplayer;

namespace Werewolf.Multiplayer.Tests
{
    public sealed class LobbyProtocolTests
    {
        [TestCase("127.0.0.1")]
        [TestCase("::1")]
        [TestCase("friends.example.org")]
        public void InvitationRoundTripsAndRejectsTampering(string endpoint)
        {
            var source = new LobbyInvitation(endpoint, 28761, Guid.NewGuid(),
                Enumerable.Range(0, 32).Select(x => (byte)x).ToArray(),
                Enumerable.Range(0, 32).Select(x => (byte)(255 - x)).ToArray());
            var encoded = source.Encode();
            Assert.That(encoded, Does.StartWith("WW2"));
            Assert.That(encoded.Length, Is.LessThanOrEqualTo(2048));
            Assert.IsTrue(LobbyInvitation.TryParse("  " + encoded + "  ", out var decoded));
            Assert.AreEqual(source.Endpoint, decoded.Endpoint);
            Assert.AreEqual(source.Port, decoded.Port);
            Assert.AreEqual(source.LobbyId, decoded.LobbyId);
            Assert.AreEqual(LobbyProtocol.Version, decoded.ProtocolVersion);
            CollectionAssert.AreEqual(source.Secret, decoded.Secret);
            CollectionAssert.AreEqual(source.Fingerprint, decoded.Fingerprint);
            var changed = encoded.Substring(0, encoded.Length - 1) + (encoded.EndsWith("A") ? "B" : "A");
            Assert.IsFalse(LobbyInvitation.TryParse(changed, out _));
            Assert.IsFalse(LobbyInvitation.TryParse(encoded + "!", out _));
            Assert.IsFalse(LobbyInvitation.TryParse("\n" + encoded, out _));
            Assert.IsFalse(LobbyInvitation.TryParse(new string('A', 2049), out _));
        }

        [Test]
        public void NicknameNormalizesAndRejectsInvisibleOrMarkup()
        {
            Assert.IsTrue(LobbyProtocol.TryNormalizeNickname("  e\u0301  ", out var name));
            Assert.AreEqual("é", name);
            Assert.IsFalse(LobbyProtocol.TryNormalizeNickname("<b>Alice</b>", out _));
            Assert.IsFalse(LobbyProtocol.TryNormalizeNickname("Al\u200bice", out _));
            Assert.IsFalse(LobbyProtocol.TryNormalizeNickname("\nAlice", out _));
            Assert.IsTrue(LobbyProtocol.TryNormalizeNickname("🐺", out _));
            Assert.IsFalse(LobbyProtocol.TryNormalizeNickname("", out _));
        }

        [Test]
        public void NicknameMustFitTheWireAndRejectMalformedUtf16()
        {
            var manyCombiningMarks = string.Concat(Enumerable.Repeat("a\u0300\u0301\u0302\u0303\u0304", 24));
            Assert.IsFalse(LobbyProtocol.TryNormalizeNickname(manyCombiningMarks, out _));
            Assert.IsFalse(LobbyProtocol.TryNormalizeNickname("\uD800", out _));
        }
    }
}
