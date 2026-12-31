using NeonFrost.Core.Api;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Services
{
    // Mindestwucht gegen Schlösser, lauter Schlag beim Aufbrechen.
    /// <summary>
    /// Der einzige Weg, eine Kachel zu beschädigen oder auszutauschen. Der Kartenrand hält alles aus; an einer verriegelten
    /// Tür prallen schwache Treffer ab, statt sie langsam mürbe zu machen.
    /// </summary>
    internal static class TileService
    {
        private const string HeldSound = "door_locked";

        // Faktor auf die Lautstärke. Der Klang bestätigt nur, dass der Treffer nichts brachte. Kein Wert für die Balance.
        private const float HeldSoundLevel = 1.33f;

        private const string HeldNotice = "notices.door_held";

        /// <summary>Beschädigt eine Kachel; wahr, wenn sie dadurch zerbricht.</summary>
        /// <param name="isTool">Durchschlag, Säge oder Explosion: Gegen Schlösser zählt dann jeder Schaden.</param>
        public static bool Damage(FloorContext c, int x, int y, float damage, int sourceId, bool isTool = false)
        {
            TileDef tile = c.Map.At(x, y);
            if (!tile.IsDestructible || c.Map.IsBorder(x, y) || damage <= 0f || !isTool && IsHeldByLock(c, tile, damage))
            {
                return false;
            }

            float left = c.Map.HealthAt(x, y) - damage;
            if (left > 0f)
            {
                c.Map.SetHealth(x, y, left);
                return false;
            }

            Replace(c, x, y, tile.Becomes, sourceId);
            if (tile.BreakSound.Length > 0)
            {
                c.Emit(new SimEvent(SimEventKind.Sound, sourceId, pos: c.Map.CenterOf(x, y), amount: 1f, key: tile.BreakSound));
            }

            if (tile.Id == TileKeys.Door || tile.Id == TileKeys.LockedDoor)
            {
                NoiseService.Make(c, c.Map.CenterOf(x, y), c.Tuning.Doors.SlamNoiseRadiusPx, sourceId);
            }

            return true;
        }

        private static bool IsHeldByLock(FloorContext c, TileDef tile, float damage)
        {
            return tile.Id == TileKeys.LockedDoor && damage < c.Tuning.Doors.LockedMinHitDamage;
        }

        /// <summary>
        /// Meldet, dass eine verriegelte Tür dem Treffer eines Bruders standhält: Klang und DoorHeld, je Tür höchstens alle
        /// heldGapSeconds; beim ersten Mal im Lauf dazu der Hinweis, was sie öffnet.
        /// </summary>
        public static void ReportHeld(FloorContext c, int x, int y, int sourceId)
        {
            if (!(c.Floor.FindActor(sourceId) is Player))
            {
                return;
            }

            Door held = null;
            foreach (Door door in c.Floor.DoorList)
            {
                held = door.TileX == x && door.TileY == y ? door : held;
            }

            int gap = (int)(c.Tuning.Doors.HeldGapSeconds * Sim.TickRate);
            if (held == null || held.State.HeldTick > 0 && c.Floor.Tick - held.State.HeldTick < gap)
            {
                return;
            }

            held.State.HeldTick = System.Math.Max(1, c.Floor.Tick);
            Vec2 pos = c.Map.CenterOf(x, y);
            c.Emit(new SimEvent(SimEventKind.DoorHeld, sourceId, pos: pos));
            c.Emit(new SimEvent(SimEventKind.Sound, sourceId, pos: pos, amount: HeldSoundLevel, key: HeldSound));
            if (!c.Run.KnowsLockedDoors)
            {
                c.Run.KnowsLockedDoors = true;
                c.Notice(HeldNotice, sourceId);
            }
        }

        /// <summary>Tauscht eine Kachel aus, etwa beim Öffnen einer Tür, und meldet TileChanged.</summary>
        public static void Replace(FloorContext c, int x, int y, string kind, int sourceId)
        {
            int wasGlass = c.Map.At(x, y).Id == TileKeys.Window ? 1 : 0;
            c.Map.Replace(x, y, c.Tuning.Tiles.Kinds[kind]);
            c.Emit(new SimEvent(SimEventKind.TileChanged, sourceId, wasGlass, pos: c.Map.CenterOf(x, y), amount: x, amount2: y, key: kind));
        }
    }
}
