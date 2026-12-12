using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Werewolf.Audio;
using Werewolf.Game;
using Werewolf.Multiplayer;

public sealed class VillageSoundscapeTests
{
    static readonly Guid Game = Guid.NewGuid(), Self = Guid.NewGuid(), Other = Guid.NewGuid();
    static GameView View(long revision, long turn = 1, GamePhase phase = GamePhase.Wolves,
        Guid? vote = null, SeerResultView seer = null, WitchView witch = null,
        GameSeat[] seats = null, GameOutcome outcome = GameOutcome.None, Guid[] winners = null,
        bool asleep = true, bool canVote = false, bool canConsult = false)
    {
        return new GameView(Guid.NewGuid(), Game, turn, revision, 1, phase, 1, 120, 100,
            Self, GameRole.Seer, GameCamp.Village,
            seats ?? new[] { new GameSeat(Self, "Moi", 0), new GameSeat(Other, "Autre", 1) },
            Array.Empty<GameSeat>(), false, false, asleep, canVote, false,
            ownVote: vote, scenePeriod: phase == GamePhase.Day ? ScenePeriod.Day : ScenePeriod.Night,
            outcome: outcome, winnerIds: winners, canConsult: canConsult,
            seerLastResult: seer, witch: witch);
    }
    [Test]
    public void VoteCuesDescribeOnlyRecipientsOwnBallotAndDeduplicateRevision()
    {
        var initial = View(1);
        Assert.That(VillageSoundCuePolicy.ForTransition(null, initial), Is.Empty);
        Assert.That(VillageSoundCuePolicy.ForTransition(initial, View(2)), Is.Empty,
            "Another wolf's private ballot must not become a local cue");
        var voted = View(3, vote: Other);
        Assert.That(VillageSoundCuePolicy.ForTransition(initial, voted), Does.Contain("vote"));
        Assert.That(VillageSoundCuePolicy.ForTransition(voted, View(4, vote: Self)),
            Does.Contain("vote-change"));
        Assert.That(VillageSoundCuePolicy.ForTransition(voted, View(4)),
            Does.Contain("vote-cancel"));
        Assert.That(VillageSoundCuePolicy.ForTransition(voted, voted), Is.Empty);
        Assert.That(VillageSoundCuePolicy.ForTransition(voted, View(5, turn: 2)), Does.Not.Contain("vote-cancel"),
            "A phase reset is not a deliberate vote cancellation");
    }
    [Test]
    public void PrivatePowersAndWarningsNeedActionableRecipientView()
    {
        var baseline = View(1, phase: GamePhase.Seer);
        var result = View(2, phase: GamePhase.Seer,
            seer: new SeerResultView(Other, GameRole.Wolf, 1));
        Assert.That(VillageSoundCuePolicy.ForTransition(baseline, result), Does.Contain("seer"));
        Assert.That(VillageSoundCuePolicy.ForTransition(result, View(3, phase: GamePhase.Seer,
            seer: new SeerResultView(Other, GameRole.Wolf, 1))), Does.Not.Contain("seer"));
        Assert.That(VillageSoundCuePolicy.CanWarn(baseline), Is.False);
        Assert.That(VillageSoundCuePolicy.CanWarn(View(2, turn: 2, phase: GamePhase.Seer,
            asleep: false, canConsult: true)), Is.True);
        var life = new WitchView(true, true, true, Other, 1);
        var usedLife = new WitchView(false, true, false, Other, 1);
        Assert.That(VillageSoundCuePolicy.ForTransition(View(1, phase: GamePhase.Witch, witch: life),
            View(2, phase: GamePhase.Witch, witch: usedLife)), Does.Contain("potion-life"));
        Assert.That(VillageSoundCuePolicy.ForTransition(View(1, phase: GamePhase.Witch, witch: life),
            View(2, phase: GamePhase.Witch, witch: new WitchView(false, true, false, Other, 2))),
            Does.Not.Contain("potion-life"), "A later-night snapshot cannot replay an old action");
    }
    [Test]
    public void PublicDeathAndPersonalOutcomeAreDistinct()
    {
        var before = View(1);
        var death = View(2, seats: new[] { new GameSeat(Self, "Moi", 0),
            new GameSeat(Other, "Autre", 1, alive: false) });
        Assert.That(VillageSoundCuePolicy.ForTransition(before, death).Count(c => c == "death"), Is.EqualTo(1));
        Assert.That(VillageSoundCuePolicy.ForTransition(death, View(3, seats: death.Seats.ToArray())),
            Does.Not.Contain("death"));
        Assert.That(VillageSoundCuePolicy.ForTransition(before,
            View(2, outcome: GameOutcome.Village, winners: new[] { Self })), Does.Contain("victory"));
        Assert.That(VillageSoundCuePolicy.ForTransition(before,
            View(2, outcome: GameOutcome.Wolves)), Does.Contain("defeat"));
        Assert.That(VillageSoundCuePolicy.ForTransition(before,
            View(2, outcome: GameOutcome.Draw)), Does.Contain("draw"));
    }
    [Test] public void MusicHasSmoothSilentIntervals()
    {
        Assert.AreEqual(1, VillageSoundscape.MusicBreath(70));
        Assert.That(VillageSoundscape.MusicBreath(76), Is.InRange(.4f,.6f));
        Assert.AreEqual(0, VillageSoundscape.MusicBreath(88));
        Assert.AreEqual(1, VillageSoundscape.MusicBreath(104));
    }
    [UnityTest]
    public IEnumerator AmbienceEffectsAndMusicHaveIndependentControls()
    {
        var settings = new LobbyUiPreferences(true);
        var oldMusic=settings.MusicVolume; var oldEffects=settings.EffectsVolume; var oldAmbience=settings.AmbienceVolume;
        var owner = new GameObject("Soundscape test"); var session = new LobbySession();
        try
        {
            foreach (var name in new[] { "fire", "wind", "day", "night", "music-day", "music-night",
                "vote", "vote-change", "vote-cancel", "seer", "dawn", "dusk", "death" })
                Assert.That(Resources.Load<AudioClip>("Audio/" + name), Is.Not.Null, name);
            settings.SetMusicVolume(0); settings.SetEffectsVolume(0); settings.SetAmbienceVolume(100);
            owner.AddComponent<VillageSoundscape>().Initialize(session, settings, null, null);
            yield return null;
            Assert.That(owner.transform.Find("fire").GetComponent<AudioSource>().volume, Is.GreaterThan(0));
            Assert.That(owner.transform.Find("music-day").GetComponent<AudioSource>().volume, Is.Zero);
            Assert.That(owner.transform.Find("Local sound cues").GetComponent<AudioSource>().volume, Is.Zero);
            settings.SetAmbienceVolume(0); settings.SetEffectsVolume(100);
            yield return null;
            Assert.That(owner.transform.Find("fire").GetComponent<AudioSource>().volume, Is.Zero);
            Assert.That(owner.transform.Find("Local sound cues").GetComponent<AudioSource>().volume, Is.EqualTo(1));
        }
        finally { UnityEngine.Object.DestroyImmediate(owner); session.Dispose(); settings.SetMusicVolume(oldMusic); settings.SetEffectsVolume(oldEffects); settings.SetAmbienceVolume(oldAmbience); }
    }
}
