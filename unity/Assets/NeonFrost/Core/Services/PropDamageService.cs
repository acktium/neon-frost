using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Services
{
    // Tresor springt auf, Lampe geht aus, Lunte der Kettenexplosion, Break.
    /// <summary>
    /// Der einzige Weg, ein Prop zu beschädigen. Ein Fass, das getroffen wird, explodiert sofort; eines, das eine andere
    /// Explosion erfasst, erst nach einem kurzen Zünder. So läuft eine Kette sichtbar von Fass zu Fass.
    /// </summary>
    internal static class PropDamageService
    {
        /// <summary>Beschädigt ein Prop; wahr, wenn es dadurch zerbricht. Ein gezündetes wartet nur noch auf seinen Zünder.</summary>
        public static bool Damage(FloorContext c, Prop prop, float damage, int sourceId, SourceSide side)
        {
            if (prop.IsDestroyed || damage <= 0f || prop.State.FuseLeft > 0f)
            {
                return false;
            }

            PropInteractionDef use = prop.Def.Interaction;
            if (use != null && use.Kind == PropInteractionKind.Safe && damage >= use.OpensAtHitDamage)
            {
                PropActions.OpenSafe(c, prop, sourceId);
            }

            if (!prop.Def.IsDestructible)
            {
                return false;
            }

            if (prop.Def.Explosion != null && PropActions.IsInActiveBlast(c, prop))
            {
                LightFuse(c, prop, sourceId, side);
                return false;
            }

            prop.Health = MathUtil.Clamp(prop.Health - damage, 0f, prop.Def.Health);
            if (prop.Health > 0f)
            {
                return false;
            }

            Break(c, prop, sourceId, side);
            return true;
        }

        /// <summary>Zerbricht ein Prop auf jeden Fall: Ansage abbrechen, Licht aus, Beute, Explosion.</summary>
        public static void Break(FloorContext c, Prop prop, int sourceId, SourceSide side)
        {
            if (prop.IsDestroyed)
            {
                return;
            }

            prop.Health = 0f;
            LampService.OnBroken(c, prop, sourceId);
            prop.State.IsLit = false;
            prop.IsDestroyed = true;
            AttackDirector.CancelAll(c, prop.Id);
            c.Emit(new SimEvent(SimEventKind.PropDestroyed, sourceId, prop.Id, prop.Pos, key: prop.Def.Id));
            LootService.DropFrom(c, prop);
            if (prop.Def.Explosion != null)
            {
                ZoneService.Explode(c, new BlastRequest
                {
                    Pos = prop.Pos,
                    Radius = prop.Def.Explosion.RadiusPx,
                    Damage = prop.Def.Explosion.Damage,
                    SourceId = sourceId,
                    Side = side
                });
            }
        }

        private static void LightFuse(FloorContext c, Prop prop, int sourceId, SourceSide side)
        {
            prop.State.FuseLeft = c.World.Range(c.Tuning.Combat.BarrelFuseMinSeconds, c.Tuning.Combat.BarrelFuseMaxSeconds);
            prop.State.FuseSourceId = sourceId;
            prop.State.FuseSide = side;
            if (prop.State.FuseLeft <= 0f)
            {
                Break(c, prop, sourceId, side);
            }
        }
    }
}
