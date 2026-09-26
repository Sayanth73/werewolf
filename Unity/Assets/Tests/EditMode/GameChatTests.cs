using System;
using NUnit.Framework;

namespace Werewolf.Game.Tests
{
    public sealed class GameChatTests
    {
        [Test]
        public void AuthoritativeChatModelExistsForThreeIsolatedChannels()
        {
            var model = typeof(GameState).Assembly.GetType("Werewolf.Game.GameChat");
            Assert.That(model, Is.Not.Null, "Le chat autoritaire des trois canaux est absent");
        }
    }
}
