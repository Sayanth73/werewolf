using System;
using System.Collections;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Threading;
using NUnit.Framework;
using UnityEngine.TestTools;
using Werewolf.Multiplayer;

public sealed class BotDemoLoopbackTests
{
    // Plugin04 §§1–5: local demo uses the same authenticated, recipient-filtered sessions.
    [UnityTest]
    public IEnumerator DemoListenerIsLocalOnlyAndAcceptsItsBot()
    {
        using(var host=new LobbySession())using(var bot=new LobbySession())
        {
            var task=host.HostAsync(new HostOptions{Nickname="Demo",LoopbackOnly=true,BindPort=0,AdvertisedEndpoint="127.0.0.1"},CancellationToken.None);
            var end=DateTime.UtcNow.AddSeconds(15);
            while(!task.IsCompleted && DateTime.UtcNow<end)yield return null;
            Assert.IsTrue(task.IsCompleted);if(task.IsFaulted)throw task.Exception;
            var listener=(TcpListener)typeof(LobbySession).GetField("listener",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(host);
            Assert.AreEqual(IPAddress.Loopback,((IPEndPoint)listener.LocalEndpoint).Address);
            var join=bot.JoinAsync(host.HostInvitation,"Bot",CancellationToken.None);end=DateTime.UtcNow.AddSeconds(10);
            while(!join.IsCompleted && DateTime.UtcNow<end){host.Pump();yield return null;}
            Assert.IsTrue(join.IsCompleted);if(join.IsFaulted)throw join.Exception;
            Assert.AreEqual(LobbyState.Joined,bot.State);
        }
    }
}
