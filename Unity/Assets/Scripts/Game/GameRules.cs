using System;
using System.Collections.Generic;
using Werewolf.Multiplayer;

namespace Werewolf.Game
{
    public sealed class GameRules
    {
        public GameState State { get; private set; }
        public GameRules(Guid sessionId, Guid hostId, IGameClock clock, IGameRandom random) { }
        public CommandResult TryStart(Guid actor, IReadOnlyList<PlayerPresence> roster, GameCommand command)
            => new CommandResult(command.CommandId, GameCommandStatus.Rejected, 0);
        public CommandResult Apply(Guid actorFromConnection, GameCommand command)
            => new CommandResult(command.CommandId, GameCommandStatus.Rejected, 0);
        public void Tick() { }
        public GameView Project(Guid recipient) => null;
        public void Disconnect(Guid participant) { }
    }
}
