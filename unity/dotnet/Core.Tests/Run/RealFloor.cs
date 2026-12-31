using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Registry;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Tests.Run
{
    /// <summary>Baut eine echte Karte mit beiden Brüdern, samt Zugriff auf FloorContext.</summary>
    internal static class RealFloor
    {
        private static readonly System.Lazy<BlockLibrary> Blocks = new System.Lazy<BlockLibrary>(() => new BlockLibrary(TestContent.Real));

        /// <param name="gun">Zusätzliche Waffe für Kai; leer ohne.</param>
        public static FloorContext Of(LevelDef level, ulong seed = 1, string gun = "")
        {
            var run = new RunState(seed, new RunOptions())
            {
                Floor = level.Floor, Stage = TestContent.Real.Floors.All[level.Floor - 1].StageOf(level.Id), Level = level.Id, Chips = 2,
                MaxChips = 2
            };
            run.SetLoadout(LoadoutService.CreateStart(TestContent.Real, BrotherId.Big, "runner"));
            run.SetLoadout(LoadoutService.CreateStart(TestContent.Real, BrotherId.Small, "ghost"));
            if (gun.Length > 0)
            {
                // Einmal bauen und das Gepäck übernehmen: So trägt Kai die Waffe wie nach einer gespielten Ebene.
                FloorContext first = FloorBuilder.Build(TestContent.Real, Blocks.Value, run, new List<SimEvent>());
                Player big = first.Floor.PlayerOf(BrotherId.Big);
                big.Weapons.GunList.Clear();
                big.Weapons.GunList.Add(new WeaponSlot(TestContent.Real.Weapons[gun]));
                big.Weapons.ActiveGun = 0;
                run.SetLoadout(LoadoutService.Store(big));
            }

            return FloorBuilder.Build(TestContent.Real, Blocks.Value, run, new List<SimEvent>());
        }

        public static Vec2 CenterOf(FloorContext c, LevelRoom room)
        {
            return new Vec2(room.Tiles.X + room.Tiles.Width / 2f, room.Tiles.Y + room.Tiles.Height / 2f) * c.Map.TileSize;
        }
    }
}
