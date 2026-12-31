using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.World
{
    /// <summary>Führt aus, was mit einem Prop auf mehreren Wegen geschehen kann, damit jeder Weg dasselbe bewirkt.</summary>
    internal static class PropActions
    {
        // Abstand des Funds vom Ding und der freie Platz, den er braucht.
        private const float LootGapPx = 16f;
        private const float LootRadiusPx = 8f;

        /// <summary>
        /// Öffnet einen Tresor, gleich ob geknackt oder aufgesprengt: Die Credits liegen davor. Ein offener gibt nichts mehr.
        /// </summary>
        public static void OpenSafe(FloorContext c, Prop safe, int sourceId)
        {
            if (safe.State.IsUsed)
            {
                return;
            }

            safe.State.IsUsed = true;
            PropInteractionDef def = safe.Def.Interaction;
            int credits = c.Loot.RangeInt(def.CreditsMin, def.CreditsMax + 1);
            var front = new Vec2(safe.Body.Center.X, safe.Body.Bottom + LootGapPx);
            if (credits > 0)
            {
                LootService.Drop(c, PickupKeys.Credits, FreeSpot.Near(c.Floor, front, LootRadiusPx), credits);
            }

            LootService.DropFrom(c, safe);
            c.Emit(new SimEvent(SimEventKind.PropUsed, sourceId, safe.Id, safe.Pos, key: safe.Def.Id));
        }

        /// <summary>
        /// Steht das Ding in einer Explosion, die gerade in diesem Schritt wirkt? Daran erkennt PropDamageService eine
        /// Kettenreaktion; eine abgelaufene Explosion verschwindet erst am Ende des Schritts.
        /// </summary>
        public static bool IsInActiveBlast(FloorContext c, Prop prop)
        {
            foreach (Zone zone in c.Floor.ZoneList)
            {
                if (zone.Effect == ZoneEffect.Blast && zone.Removed && zone.State.DamagesWorld
                    && Vec2.Distance(prop.Body.ClosestPoint(zone.Pos), zone.Pos) <= zone.Radius + c.Tuning.Combat.ExplosionPropReachPx)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
