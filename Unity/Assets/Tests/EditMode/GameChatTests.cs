using System;
using System.Linq;
using NUnit.Framework;

namespace Werewolf.Game.Tests
{
    public sealed class GameChatTests
    {
        [Test]
        public void LobbyCommonMessageIsAcceptedAndProjected()
        {
            var chat = new GameChat(); var actor = Guid.NewGuid(); var session = Guid.NewGuid();
            var command = new ChatCommand(session, Guid.Empty, 0, Guid.NewGuid(), 1,
                ChatChannel.Common, "Bonjour au village");
            Assert.That(chat.TrySend(actor, "Alice", session, null, true, command, 1).Status,
                Is.EqualTo(ChatStatus.Accepted));
            Assert.That(chat.GetView(ChatPermissions.For(null, actor, true)).Single().Text,
                Is.EqualTo("Bonjour au village"));
        }
    }
}
