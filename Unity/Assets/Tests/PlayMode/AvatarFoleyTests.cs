using System;
using NUnit.Framework;
using Werewolf.Audio;
using Werewolf.Game;

public sealed class AvatarFoleyTests
{
    readonly Guid self=Guid.NewGuid(), other=Guid.NewGuid();
    GameView View(ScenePeriod period, bool visible, bool alive=true, bool gaze=true)
    {
        return new GameView(Guid.NewGuid(),Guid.NewGuid(),1,1,1,GamePhase.Day,1,30,0,self,
            GameRole.Villager,GameCamp.Village,new[]{new GameSeat(self,"Self",0),new GameSeat(other,"Other",1,alive)},
            Array.Empty<GameSeat>(),gaze,true,visiblePlayerIds:visible?new[]{other}:Array.Empty<Guid>(),scenePeriod:period);
    }
    [Test] public void NightNeverEmitsFoleyEvenForVisibleAllyOrSelf()
    {var view=View(ScenePeriod.Night,true);Assert.IsFalse(AvatarFoley.Allowed(view,other));Assert.IsFalse(AvatarFoley.Allowed(view,self));}
    [Test] public void DayFoleyRequiresVisibleLivingParticipant()
    {Assert.IsTrue(AvatarFoley.Allowed(View(ScenePeriod.Day,true),other));Assert.IsFalse(AvatarFoley.Allowed(View(ScenePeriod.Day,false),other));Assert.IsFalse(AvatarFoley.Allowed(View(ScenePeriod.Day,true,false),other));Assert.IsFalse(AvatarFoley.Allowed(View(ScenePeriod.Day,true,true,false),other));}
}
