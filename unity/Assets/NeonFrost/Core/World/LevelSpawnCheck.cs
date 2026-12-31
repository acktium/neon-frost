using System;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;

namespace NeonFrost.Core.World
{
    /// <summary>
    /// Prüft die Figuren einer Karte: Niemand steckt fest, kein Gegner wartet am Start, und der Schlüssel liegt vor der Tür.
    /// </summary>
    internal sealed class LevelSpawnCheck
    {
        // Siebeneinhalb Kacheln: Wer aus dem Aufzug kommt, soll sich erst umsehen können. Die ausgelieferten Karten haben ab 390.
        private const float MinEnemyDistancePx = 360f;

        private readonly ContentDb content;
        private readonly LevelProbe probe;
        private readonly LevelDef level;
        private readonly FloorState floor;

        private LevelSpawnCheck(ContentDb content, LevelProbe probe)
        {
            this.content = content;
            this.probe = probe;
            level = probe.Level;
            floor = probe.Floor;
        }

        public static void Run(ContentDb content, LevelProbe probe)
        {
            var check = new LevelSpawnCheck(content, probe);
            check.CheckSpawns();
            check.CheckKeycard();
        }

        private void CheckSpawns()
        {
            foreach (LevelSpawn spawn in level.Spawns)
            {
                bool isBoss = content.Bosses.Contains(spawn.Kind);
                float radius = (isBoss ? content.Bosses[spawn.Kind].RadiusPx : content.Enemies[spawn.Kind].RadiusPx)
                    * content.Tuning.Enemies.CollisionRadiusFactor;
                bool isFlying = !isBoss && content.Enemies[spawn.Kind].IsFlying;
                string name = "Figur " + spawn.Kind + " (" + spawn.Id + ")";
                CheckDistanceToStart(spawn, name);
                if (!SweepTest.IsClear(floor, spawn.Position, spawn.Position, radius, isFlying, canOpenLocked: true))
                {
                    probe.Report("Eine Figur steckt fest", name, spawn.Position, LevelProbe.BlockedRemedy);
                }

                foreach (Vec2 point in spawn.PatrolPoints)
                {
                    if (!SweepTest.IsClear(floor, point, point, radius, isFlying, canOpenLocked: true))
                    {
                        probe.Report("Ein Wegpunkt ist verstellt", name, point, "Verschiebe den Punkt der Wachroute auf freien Boden.");
                    }
                }

                if (!isFlying && !probe.IsInSecretRoom(spawn.Position))
                {
                    probe.Need(probe.IsNear(spawn.Position, LevelProbe.ReachPx), name, spawn.Position);
                }
            }
        }

        // Zivilisten tun niemandem etwas; sie dürfen am Start stehen.
        private void CheckDistanceToStart(LevelSpawn spawn, string name)
        {
            float distance = MathF.Min(Vec2.Distance(spawn.Position, level.BigStart), Vec2.Distance(spawn.Position, level.SmallStart));
            if (spawn.Faction != Faction.Civil && distance < MinEnemyDistancePx)
            {
                probe.Report("Ein Gegner steht zu nah am Start", name + ", " + (int)distance + " Pixel", spawn.Position,
                    "Rücke ihn mindestens " + (int)MinEnemyDistancePx + " Pixel vom Start weg. Gut sind 500, etwa 10 Kacheln.");
            }
        }

        /// <summary>Gibt es verriegelte Türen, muss eine Schlüsselkarte davor liegen; dahinter nützte sie niemandem.</summary>
        private void CheckKeycard()
        {
            LevelDoor locked = null;
            foreach (LevelDoor door in level.Doors)
            {
                locked = locked ?? (door.IsLocked ? door : null);
            }

            if (locked == null)
            {
                return;
            }

            var withoutKey = new ReachMap(floor, LevelChecker.CheckRadiusPx, canOpenLocked: false);
            withoutKey.FloodFrom(level.BigStart);
            foreach (LevelPickup pickup in level.Pickups)
            {
                if (pickup.Item == PickupKeys.Keycard && withoutKey.Touches(LevelProbe.PointRect(pickup.Position), LevelProbe.ReachPx))
                {
                    return;
                }
            }

            foreach (LevelSpawn spawn in level.Spawns)
            {
                if (spawn.Drops == PickupKeys.Keycard && withoutKey.Touches(LevelProbe.PointRect(spawn.Position), LevelProbe.ReachPx))
                {
                    return;
                }
            }

            probe.Report("Keine Schlüsselkarte vor den verriegelten Türen", "Tür " + locked.Id,
                floor.Map.CenterOf(locked.TileX, locked.TileY),
                "Lege eine keycard in pickups oder als drops bei einer Figur an, die man ohne Schlüssel erreicht.");
        }
    }
}
