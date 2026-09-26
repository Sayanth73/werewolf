using System;
using System.Collections.Generic;
using System.Linq;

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
            if (count < 1 || count > 12 || (mode != CompositionMode.VillageAndWolves &&
                mode != CompositionMode.FiveRoles)) throw new ArgumentOutOfRangeException(nameof(count));
            var wolves = count < 6 ? Math.Min(count - 1, 2) : count <= 8 ? 2 : 3;
            var specials = mode == CompositionMode.FiveRoles && count >= 6 ? 1 : 0;
            return new GameComposition(count - wolves - 3 * specials, wolves, specials, specials, specials, mode);
        }
        public string Issue(int rosterCount, IReadOnlyCollection<GameRole> supportedRoles)
        {
            if (Mode != CompositionMode.VillageAndWolves && Mode != CompositionMode.FiveRoles &&
                Mode != CompositionMode.Custom) return "Mode de composition inconnu.";
            if (rosterCount < 6 || rosterCount > 12) return "Il faut 6 à 12 joueurs connectés.";
            if (Villagers < 0 || Villagers > 12 || Wolves < 0 || Wolves > 12 ||
                Seers < 0 || Seers > 1 || Witches < 0 || Witches > 1 ||
                LittleGirls < 0 || LittleGirls > 1)
                return "Chaque nombre doit rester entre 0 et 12 ; chaque rôle spécial est limité à 1.";
            if (Mode != CompositionMode.Custom && rosterCount >= 1 && rosterCount <= 12)
            {
                var preset = Preset(rosterCount, Mode);
                if (Villagers != preset.Villagers || Wolves != preset.Wolves ||
                    Seers != preset.Seers || Witches != preset.Witches || LittleGirls != preset.LittleGirls)
                    return "Le preset doit correspondre au nombre de joueurs.";
            }
            if (Total != rosterCount) return "Total " + Total + " / " + rosterCount + " joueurs : ajustez la composition.";
            if (Wolves < 1) return "La composition doit contenir au moins un Loup-Garou.";
            if (Villagers + Seers + Witches + LittleGirls < 1)
                return "La composition doit contenir au moins un membre du village.";
            if (supportedRoles != null && ((Villagers > 0 && !supportedRoles.Contains(GameRole.Villager)) ||
                (Wolves > 0 && !supportedRoles.Contains(GameRole.Wolf)) ||
                (Seers > 0 && !supportedRoles.Contains(GameRole.Seer)) ||
                (Witches > 0 && !supportedRoles.Contains(GameRole.Witch)) ||
                (LittleGirls > 0 && !supportedRoles.Contains(GameRole.LittleGirl))))
                return "Ces rôles ne sont pas encore jouables dans cette version.";
            return "";
        }
    }
}
