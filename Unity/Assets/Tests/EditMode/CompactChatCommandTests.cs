using NUnit.Framework;
using Werewolf.Game;
using Werewolf.Multiplayer;

namespace Werewolf.Tests.EditMode
{
    public sealed class CompactChatCommandTests
    {
        [Test]
        public void PrivateAndUnknownCommandsCannotFallThroughToPublic()
        {
            var publicOnly = new ChatPermissions(ChatChannel.Common, ChatChannel.Common);
            foreach (var draft in new[] { "/loup secret", "/morts secret", "/couple secret", "/inconnu secret" })
            {
                Assert.That(CompactChatCommand.TryParse(draft, publicOnly,
                    out var channel, out _, out var feedback), Is.False);
                Assert.That(channel, Is.Not.EqualTo(ChatChannel.Common));
                Assert.That(feedback, Is.Not.Empty);
            }
        }

        [Test]
        public void ExplicitCommandKeepsItsDestinationAndUsesAuthorityPermissions()
        {
            var wolf = new ChatPermissions(ChatChannel.Common | ChatChannel.Wolves,
                ChatChannel.Wolves);
            Assert.That(CompactChatCommand.TryParse("/loup  allons-y", wolf,
                out var channel, out var message, out _), Is.True);
            Assert.That(channel, Is.EqualTo(ChatChannel.Wolves));
            Assert.That(message, Is.EqualTo("allons-y"));
            Assert.That(CompactChatCommand.TryParse("/village secret", wolf,
                out channel, out _, out _), Is.False);
            Assert.That(channel, Is.EqualTo(ChatChannel.Common));
        }

        [Test]
        public void PlainTextUsesOnlyCurrentWritableChannel()
        {
            var dead = new ChatPermissions(ChatChannel.Common | ChatChannel.Dead,
                ChatChannel.Dead);
            Assert.That(CompactChatCommand.TryParse("bonjour", dead,
                out var channel, out _, out _), Is.True);
            Assert.That(channel, Is.EqualTo(ChatChannel.Dead));
            var silent = new ChatPermissions(ChatChannel.Common, ChatChannel.None);
            Assert.That(CompactChatCommand.TryParse("bonjour", silent,
                out channel, out _, out _), Is.False);
            Assert.That(channel, Is.EqualTo(ChatChannel.None));
        }
    }
}
