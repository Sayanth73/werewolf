using System;
using NUnit.Framework;
using Werewolf.Multiplayer;

namespace Werewolf.Game.Tests
{
    public sealed class GameChatNetworkTests
    {
        [Test]
        public void TlsSessionExposesChatIntentionAndReceivedProjection()
        {
            Assert.That(typeof(LobbySession).GetMethod("TrySendChat"), Is.Not.Null,
                "Aucune intention chat n'entre dans la session TLS");
            Assert.That(typeof(LobbySession).GetEvent("ChatChanged"), Is.Not.Null,
                "Aucune projection chat par destinataire ne peut être reçue");
        }
    }
}
