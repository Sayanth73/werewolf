using System;

namespace Werewolf.Game
{
    public enum CompositionMode : byte { VillageAndWolves = 1, FiveRoles = 2, Custom = 3 }

    // Public counts only. There is deliberately no player-to-role association here.
    public sealed class GameComposition
    {
        public int Villagers { get; }
        public int Wolves { get; }
        public int Seers { get; }
        public int Witches { get; }
        public int LittleGirls { get; }
        public CompositionMode Mode { get; }
        public int Total => Villagers + Wolves + Seers + Witches + LittleGirls;
        public GameComposition(int villagers, int wolves, int seers, int witches, int littleGirls,
            CompositionMode mode)
        { Villagers = villagers; Wolves = wolves; Seers = seers; Witches = witches;
          LittleGirls = littleGirls; Mode = mode; }
        public static GameComposition Preset(int count, CompositionMode mode)
        {
            var wolves = count <= 8 ? 2 : 3;
            var specials = mode == CompositionMode.FiveRoles ? 1 : 0;
            return new GameComposition(count - wolves - 3 * specials, wolves, specials, specials, specials, mode);
        }
    }
}
