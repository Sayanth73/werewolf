using System;
using System.Threading;
using System.Threading.Tasks;

namespace Werewolf.Multiplayer
{
    public sealed class LobbySession : IDisposable
    {
        public LobbyState State { get; private set; } = LobbyState.Idle;
        public LobbyError Error { get; private set; } = LobbyError.None;
        public Guid LocalPlayerId { get; private set; }
        public LobbySnapshot PublicSnapshot { get; private set; }
        public string HostInvitation { get; private set; }
        public Task HostAsync(HostOptions options, CancellationToken token) { return Task.CompletedTask; }
        public Task JoinAsync(string invitation, string nickname, CancellationToken token) { return Task.CompletedTask; }
        public Task LeaveAsync() { return Task.CompletedTask; }
        public void Pump() { }
        public void Dispose() { }
    }
}
