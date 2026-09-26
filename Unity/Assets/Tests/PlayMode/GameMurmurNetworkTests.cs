using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using NUnit.Framework;
using UnityEngine.TestTools;
using Werewolf.Multiplayer;

namespace Werewolf.Game.Tests
{
    public sealed class GameMurmurNetworkTests
    {
        sealed class Clock : IGameClock { public double NowSeconds { get; set; } = 100; }
        sealed class PlaceGirlFirstGuest : IGameRandom
        {
            int draws;
            public int NextExclusive(int upperBound) => ++draws == 1 && upperBound == 6 ? 1 : upperBound - 1;
        }
        static void Pump(LobbySession host, IEnumerable<LobbySession> guests)
        { host.Pump(); foreach (var guest in guests) guest.Pump(); }
        static IEnumerator Until(Func<bool> ready, LobbySession host, List<LobbySession> guests)
        {
            var deadline = DateTime.UtcNow.AddSeconds(10);
            while (!ready() && DateTime.UtcNow < deadline)
            { Pump(host, guests); yield return null; }
            Assert.That(ready(), Is.True, "Production TLS state did not converge");
        }
        static TlsPeer PeerFor(LobbySession host, Guid id)
        {
            var members = (IEnumerable)typeof(LobbySession).GetField("members",
                BindingFlags.Instance | BindingFlags.NonPublic).GetValue(host);
            foreach (var member in members)
                if ((Guid)member.GetType().GetField("Id").GetValue(member) == id)
                    return (TlsPeer)member.GetType().GetField("Peer").GetValue(member);
            return null;
        }
        static SemaphoreSlim Writer(TlsPeer peer) => (SemaphoreSlim)typeof(TlsPeer)
            .GetField("writer", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(peer);
        static int SentFrames(TlsPeer peer) => (int)typeof(TlsPeer)
            .GetField("sendSequence", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(peer);

        [UnityTest]
        public IEnumerator FiveRoleAdmissionAndAnonymousTlsViewRevokeHeldWriter()
        {
            var host = new LobbySession(); var guests = new List<LobbySession>();
            var clock = new Clock();
            host.GameClockFactory = () => clock;
            host.GameRandomFactory = () => new PlaceGirlFirstGuest();
            SemaphoreSlim heldWriter = null;
            var opening = host.HostAsync(new HostOptions { Nickname = "Hote", BindPort = 0,
                AdvertisedEndpoint = "127.0.0.1" }, CancellationToken.None);
            while (!opening.IsCompleted) yield return null;
            if (opening.IsFaulted) throw opening.Exception;
            try
            {
                for (var i = 0; i < 5; i++)
                {
                    var guest = new LobbySession(); guests.Add(guest);
                    var joining = guest.JoinAsync(host.HostInvitation, "Invite" + i, CancellationToken.None);
                    var deadline = DateTime.UtcNow.AddSeconds(10);
                    while (!joining.IsCompleted && DateTime.UtcNow < deadline)
                    { host.Pump(); yield return null; }
                    Assert.That(guest.State, Is.EqualTo(LobbyState.Joined));
                }
                Assert.That(host.TrySetComposition(GameComposition.Preset(6, CompositionMode.FiveRoles)), Is.True);
                var rules = (GameRules)typeof(LobbySession).GetField("gameRules",
                    BindingFlags.Instance | BindingFlags.NonPublic).GetValue(host);
                Assert.That(host.TryStartGame(Guid.NewGuid()), Is.True);
                yield return Until(() => guests.All(g => g.LocalGameView != null), host, guests);
                var girl = guests.Single(g => g.LocalGameView.Role == GameRole.LittleGirl);
                Assert.That(girl, Is.SameAs(guests[0]));
                var wolf = guests.First(g => g.LocalGameView.Role == GameRole.Wolf);
                var bystander = guests.Single(g => g.LocalGameView.Role == GameRole.Seer);
                clock.NowSeconds = 111;
                yield return Until(() => guests.All(g => g.LocalGameView.Phase == GamePhase.RoleTransition), host, guests);
                clock.NowSeconds = 114;
                yield return Until(() => guests.All(g => g.LocalGameView.Phase == GamePhase.Seer), host, guests);
                clock.NowSeconds = 129;
                yield return Until(() => guests.All(g => g.LocalGameView.Phase == GamePhase.RoleTransition), host, guests);
                clock.NowSeconds = 132;
                yield return Until(() => guests.All(g => g.LocalGameView.Phase == GamePhase.Wolves), host, guests);
                yield return Until(() => girl.LocalChatPermissions.CanRead(ChatChannel.Murmurs) &&
                    wolf.LocalChatPermissions.CanWrite(ChatChannel.Wolves), host, guests);
                Assert.That(girl.LocalChatPermissions.CanWrite(ChatChannel.Murmurs), Is.False);
                Assert.That(girl.LocalChatPermissions.CanRead(ChatChannel.Wolves), Is.False);
                Assert.That(girl.LocalGameView.VisiblePlayerIds, Is.Empty,
                    "Listening does not wake the Little Girl visually");
                var received = new ConcurrentQueue<byte[]>();
                var upstream = (TlsPeer)typeof(LobbySession).GetField("upstream",
                    BindingFlags.Instance | BindingFlags.NonPublic).GetValue(girl);
                upstream.ReceivedPayload = (type, payload) =>
                { if (type == FrameType.ChatPage) received.Enqueue((byte[])payload.Clone()); };
                var villagePeer = PeerFor(host, bystander.LocalPlayerId);
                var villageBefore = SentFrames(villagePeer);
                const string text = "Secret du vieux puits";
                Assert.That(wolf.TrySendChat(ChatChannel.Wolves, text, out _), Is.True);
                yield return Until(() => girl.LocalMurmurs.Count == 1, host, guests);
                yield return Until(() => wolf.LocalChatEntries.Any(e => e.Text == text), host, guests);
                Assert.That(girl.LocalMurmurs.Single().Text, Is.EqualTo(text));
                Assert.That(girl.LocalMurmurs.Single().Alias, Is.InRange(1, 11));
                var murmurFrames = received.Select(GameChatWire.ReadPage)
                    .Where(p => p.Channel == ChatChannel.Murmurs).ToArray();
                Assert.That(murmurFrames.Any(p => p.Murmurs.Any(m => m.Text == text)), Is.True);
                var wolfName = "Invite" + guests.IndexOf(wolf);
                foreach (var frame in received.Where(p => GameChatWire.ReadPage(p).Channel == ChatChannel.Murmurs))
                {
                    Assert.That(ContainsBytes(frame, wolf.LocalPlayerId.ToByteArray()), Is.False);
                    Assert.That(System.Text.Encoding.UTF8.GetString(frame), Does.Not.Contain(wolfName));
                }
                Assert.That(girl.LocalChatEntries.Any(e => e.Text == text), Is.False);
                Assert.That(wolf.LocalChatEntries.Any(e => e.Text == text), Is.True);
                Assert.That(bystander.LocalMurmurs, Is.Empty);
                Assert.That(SentFrames(villagePeer), Is.EqualTo(villageBefore),
                    "A hidden wolf message emits no frame to a villager");
                using (var panel = new GameChatPanel(girl, null))
                {
                    Assert.That(panel.Select(ChatChannel.Murmurs), Is.True);
                    Assert.That(panel.CanWrite, Is.False);
                    Assert.That(panel.Entries, Is.Empty);
                    Assert.That(panel.Murmurs.Single().Text, Is.EqualTo(text));
                    panel.SetDraft("Forge");
                    Assert.That(panel.Draft, Is.Empty);
                    Assert.That(panel.Send(), Is.False);
                }
                heldWriter = Writer(PeerFor(host, girl.LocalPlayerId));
                heldWriter.Wait();
                Assert.That(wolf.TrySendChat(ChatChannel.Wolves, "Retenu", out _), Is.True);
                var authority = (GameChat)typeof(LobbySession).GetField("chat",
                    BindingFlags.Instance | BindingFlags.NonPublic).GetValue(host);
                yield return Until(() => authority.GetMurmurs(rules.State, girl.LocalPlayerId, true).Count == 2,
                    host, guests);
                var old = new ChatPage { GameId = rules.State.GameId, Context =
                    (long)typeof(LobbySession).GetField("receivedChatContext",
                        BindingFlags.Instance | BindingFlags.NonPublic).GetValue(girl),
                    TurnId = rules.State.TurnId, PermissionEpoch = girl.LocalGameView.PermissionEpoch,
                    Channel = ChatChannel.Murmurs, Total = 1, Index = 0,
                    Murmurs = authority.GetMurmurs(rules.State, girl.LocalPlayerId, true) };
                clock.NowSeconds = 163;
                host.Pump();
                heldWriter.Release(); heldWriter = null;
                yield return Until(() => girl.LocalGameView.Phase != GamePhase.Wolves, host, guests);
                for (var i = 0; i < 3; i++) { Pump(host, guests); yield return null; }
                Assert.That(received.Where(p => GameChatWire.ReadPage(p).Channel == ChatChannel.Murmurs)
                    .SelectMany(p => GameChatWire.ReadPage(p).Murmurs).Any(m => m.Text == "Retenu"), Is.False,
                    "The retained private page must never cross TLS after revocation");
                Assert.That(girl.LocalMurmurs, Is.Empty);
                typeof(LobbySession).GetMethod("ApplyChatPage", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(girl, new object[] { old });
                Assert.That(girl.LocalMurmurs, Is.Empty,
                    "A retained page arriving after the GameView revocation must be ignored");
            }
            finally
            {
                heldWriter?.Release();
                foreach (var guest in guests) guest.Dispose();
                host.Dispose();
            }
        }
        static bool ContainsBytes(byte[] payload, byte[] pattern)
        {
            for (var i = 0; i <= payload.Length - pattern.Length; i++)
                if (payload.Skip(i).Take(pattern.Length).SequenceEqual(pattern)) return true;
            return false;
        }
    }
}
