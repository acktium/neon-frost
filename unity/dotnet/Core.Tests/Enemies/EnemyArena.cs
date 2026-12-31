using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Enemies
{
    /// <summary>Eine leere Halle für Kämpfe gegen echte Gegnerarten, samt Prüfung aller Ruhegrenzen in jedem Schritt.</summary>
    internal sealed class EnemyArena
    {
        private const int Width = 26;
        private const int Height = 20;

        public EnemyArena(int floor = 1, ulong seed = 1, bool isCoop = true, bool isOutdoor = false, bool isRestricted = false)
        {
            var rows = new List<string>();
            for (int y = 0; y < Height; y++)
            {
                bool isWall = y == 0 || y == Height - 1;
                rows.Add(isWall ? new string('#', Width) : "#" + new string('.', Width - 2) + "#");
            }

            rows[Height / 2] = isCoop ? "#.........A......B" + new string('.', Width - 19) + "#"
                : "#............A" + new string('.', Width - 15) + "#";
            var map = new TestMap(rows.ToArray())
            {
                IsOutdoor = isOutdoor,
                RestrictedTiles = isRestricted ? "1, 1, " + (Width - 2) + ", " + (Height - 2) : null
            };
            World = new TestWorld(map, seed, floor);
            World.Step();
        }

        public TestWorld World { get; }
        public FloorState Floor => World.Floor;
        public Player Big => World.Big;
        public CalmTuning Calm => World.Context.Tuning.Calm;

        /// <summary>Meiste Gegnerkugeln, die je zugleich flogen.</summary>
        public int MostBullets { get; private set; }

        public int CountWindups => World.CountEvents(SimEventKind.WindupStarted);

        /// <summary>Stellt eine echte Art in einem Abstand rechts von Kai auf; sie blickt zu ihm.</summary>
        public Npc Spawn(string kind, Vec2 offset, SpawnRole role = SpawnRole.None)
        {
            Npc npc = Spawner.Spawn(World.Context, kind, new NpcOrigin(Big.Pos + offset, role));
            npc.Facing = -offset.Normalized;
            World.Step();
            return npc;
        }

        /// <summary>
        /// Kai trifft jemanden mitten im Schritt, wie im Spiel; Treffer zwischen zwei Schritten sähe kein System. Als kleine
        /// Sprengladung, damit Waffenwerte keine Rolle spielen.
        /// </summary>
        public void Strike(Actor target, float damage)
        {
            ZoneService.Explode(World.Context, new BlastRequest
            {
                Pos = target.Pos,
                Radius = 5f,
                Damage = damage,
                SourceId = Big.Id,
                Side = SourceSide.Brother,
                SparesWorld = true
            });
            World.Step(2);
        }

        /// <summary>Rechnet Schritte mit geheilten Brüdern und prüft nach jedem alle Ruhegrenzen.</summary>
        public void Fight(float seconds, System.Func<bool> until = null, System.Func<int, PlayerCommand> input = null)
        {
            for (int i = 0; i < seconds * Sim.TickRate && (until == null || !until()); i++)
            {
                foreach (Player player in Floor.Players)
                {
                    HealService.Heal(World.Context, player, player.MaxHealth);
                }

                PlayerCommand command = input == null ? default : input(i);
                World.Step(1, command, command);
                MostBullets = System.Math.Max(MostBullets, CalmCheck.All(World.Context));
            }
        }
    }
}
