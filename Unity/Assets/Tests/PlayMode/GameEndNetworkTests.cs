using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using NUnit.Framework;
using UnityEngine.TestTools;
using Werewolf.Multiplayer;

namespace Werewolf.Game.Tests
{
    public sealed class GameEndNetworkTests
    {
        [UnityTest]
        public IEnumerator TlsResultReturnsToSameLobbyAndRematchUsesFreshGameId()
        {
            using (var host = new LobbySession())
            {
                var opening = host.HostAsync(new HostOptions { Nickname = "Hote", BindPort = 0,
                    AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
                while (!opening.IsCompleted) yield return null;
                if (opening.IsFaulted) throw opening.Exception;
                var guests = new List<LobbySession>();
                try
                {
                    for (var i = 0; i < 5; i++)
                    {
                        var guest = new LobbySession(); guests.Add(guest);
                        var joining = guest.JoinAsync(host.HostInvitation, "Invite" + i, CancellationToken.None);
                        var until = DateTime.UtcNow.AddSeconds(10);
                        while (!joining.IsCompleted && DateTime.UtcNow < until) { host.Pump(); yield return null; }
                        Assert.That(guest.State, Is.EqualTo(LobbyState.Joined));
                    }
                    Assert.That(host.TryStartGame(Guid.NewGuid()), Is.True);
                    var all = new[] { host }.Concat(guests).ToArray();
                    var deadline = DateTime.UtcNow.AddSeconds(10);
                    while (all.Any(s => s.LocalGameView == null) && DateTime.UtcNow < deadline)
                    { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                    Assert.That(all.All(s => s.LocalGameView != null), Is.True);
                    var firstGame = host.LocalGameView.GameId;
                    var losers = guests.Where(s => s.LocalGameView.Camp != host.LocalGameView.Camp).ToArray();
                    foreach (var loser in losers)
                    {
                        var leave = loser.LeaveAsync();
                        while (!leave.IsCompleted) { host.Pump(); yield return null; }
                    }
                    deadline = DateTime.UtcNow.AddSeconds(10);
                    while (host.LocalGameView?.Phase != GamePhase.Result && DateTime.UtcNow < deadline)
                    { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                    Assert.That(host.LocalGameView.Phase, Is.EqualTo(GamePhase.Result));
                    Assert.That(host.LocalGameView.Seats.Count(s => !s.Connected), Is.EqualTo(losers.Length));
                    var returnMethod = typeof(LobbySession).GetMethod("TryReturnToLobby");
                    Assert.That(returnMethod, Is.Not.Null, "Host must explicitly return to lobby over the same TLS session");
                    Assert.That((bool)returnMethod.Invoke(host, null), Is.True);
                    Assert.That(host.LocalGameView, Is.Null);
                    Assert.That(host.PublicSnapshot.Players.Count, Is.EqualTo(6 - losers.Length));
                    for (var i = 0; i < losers.Length; i++)
                    {
                        var replacement = new LobbySession(); guests.Add(replacement);
                        var joining = replacement.JoinAsync(host.HostInvitation, "Nouveau" + i, CancellationToken.None);
                        deadline = DateTime.UtcNow.AddSeconds(10);
                        while (!joining.IsCompleted && DateTime.UtcNow < deadline) { host.Pump(); yield return null; }
                        Assert.That(replacement.State, Is.EqualTo(LobbyState.Joined));
                    }
                    Assert.That(host.TryStartGame(Guid.NewGuid()), Is.True);
                    Assert.That(host.LocalGameView.GameId, Is.Not.EqualTo(firstGame));
                    var stale = new GameCommand(host.SessionId, firstGame, 1, Guid.NewGuid(), 100,
                        GameCommandKind.ToggleVote, host.LocalPlayerId);
                    Assert.That(host.TryGameCommand(stale), Is.False);
                }
                finally { foreach (var guest in guests) guest.Dispose(); }
            }
        }
    }
}
