using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Services
{
    /// <summary>
    /// Zählt für die Statistik mit, was andere Dienste und Systeme melden. Die Zahlen stehen am Ende des Laufs auf dem
    /// Bildschirm und wandern von dort ins Profil. Eine Regel liest nur die Geheimräume: EndingRules für das geheime Ende.
    /// </summary>
    internal static class RunCounters
    {
        /// <summary>Nach jedem wirksamen Treffer: verlorenes Leben, und womit eine Figur fiel.</summary>
        public static void AfterHit(FloorContext c, Actor target, in HitRequest request, in HitResult result)
        {
            RunStatistics statistics = c.Run.Statistics;
            if (target is Player)
            {
                statistics.DamageTaken += result.HealthLost;
                return;
            }

            if (request.Side == SourceSide.Brother)
            {
                statistics.DamageDealt += result.HealthLost;
            }

            if (result.IsLethal && target.Health <= 0f)
            {
                ((Npc)target).KilledWith = WeaponOf(c, request);
            }
        }

        /// <summary>Einmal je Toten, aus DeathSystem. Bosse und Cyberpsychos zählen auch, wenn ein Helfer sie erledigt hat.</summary>
        public static void AfterDeath(FloorContext c, Npc npc)
        {
            RunStatistics statistics = c.Run.Statistics;
            if (npc.IsBoss)
            {
                StatisticCount.AddTo(statistics.BossKillList, npc.Kind);
            }
            else if (npc.Faction == Faction.Psycho)
            {
                statistics.Psychos++;
            }

            if (!(c.Floor.FindActor(npc.KilledBy) is Player))
            {
                return;
            }

            statistics.Kills++;
            if (npc.Faction != Faction.Civil && npc.KilledWith.Length > 0)
            {
                StatisticCount.AddTo(statistics.WeaponKillList, npc.KilledWith);
            }
        }

        /// <summary>Am Ende der Bewegung: gelaufener Weg der Brüder und ihr erster Schritt in einen Geheimraum.</summary>
        public static void AfterMove(FloorContext c)
        {
            foreach (Player player in c.Floor.PlayerList)
            {
                if (!player.IsStanding)
                {
                    continue;
                }

                c.Run.Statistics.DistancePx += Vec2.Distance(player.PrevPos, player.Pos);
                LevelRoom room = c.Floor.RoomAt(player.Pos);
                if (room != null && room.Kind == RoomKind.Secret)
                {
                    CountSecret(c.Run);
                }
            }
        }

        // Je Ebene und Etage einmal im ganzen Lauf: Nach einem Rückfall ist es wieder derselbe Ort, auch auf einer anderen Karte.
        private static void CountSecret(RunState run)
        {
            foreach (SecretPlace known in run.SecretPlaceList)
            {
                if (known.Floor == run.Floor && known.Stage == run.Stage)
                {
                    return;
                }
            }

            run.SecretPlaceList.Add(new SecretPlace(run.Floor, run.Stage));
            run.Statistics.SecretRooms++;
        }

        // Wer nachträglich verbrennt, fiel der Waffe zum Opfer, die der Bruder gerade hält. Fähigkeiten und Items zählen hier nicht.
        private static string WeaponOf(FloorContext c, in HitRequest request)
        {
            if (request.Weapon != null)
            {
                return request.Weapon.Id;
            }

            bool isBurning = (request.Flags & HitFlags.OverTime) != 0 && request.Type == DamageType.Fire;
            return isBurning && c.Floor.FindActor(request.SourceId) is Player player && player.Weapons.Active != null
                ? player.Weapons.Active.Def.Id : "";
        }
    }
}
