using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine.TestTools;
using Werewolf.Multiplayer;
using System.Threading;

namespace Werewolf.Game.Tests
{
    public sealed class GameChatNetworkTests
    {
        [UnityTest]
        public IEnumerator CommonLobbyMessageReachesFiveTlsGuests()
        {
            var host = new LobbySession();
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
                    var deadline = DateTime.UtcNow.AddSeconds(10);
                    while (!joining.IsCompleted && DateTime.UtcNow < deadline)
                    { host.Pump(); yield return null; }
                    Assert.That(guest.State, Is.EqualTo(LobbyState.Joined));
                }
                Assert.That(host.TrySendChat(ChatChannel.Common, "Bonjour depuis TLS", out _), Is.True);
                var until = DateTime.UtcNow.AddSeconds(10);
                while (guests.Exists(g => g.LocalChatEntries.Count == 0) && DateTime.UtcNow < until)
                { host.Pump(); foreach (var guest in guests) guest.Pump(); yield return null; }
                foreach (var guest in guests)
                    Assert.That(guest.LocalChatEntries[0].Text, Is.EqualTo("Bonjour depuis TLS"));
            }
            finally { foreach (var guest in guests) guest.Dispose(); host.Dispose(); }
        }
    }
}
