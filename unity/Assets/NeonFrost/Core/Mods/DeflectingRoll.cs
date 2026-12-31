using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Mods
{
    /// <summary>
    /// Wer rollt, wirft Kugeln zurück, die ihn sonst durchquert hätten. Geprüft wird die Strecke, die sie in diesem Schritt
    /// fliegen; so entgeht auch eine schnelle Kugel nicht.
    /// </summary>
    internal sealed class DeflectingRoll : Passive
    {
        public DeflectingRoll(FieldReader r)
        {
        }

        public override void Step(FloorContext c, Actor owner, PassiveSlot slot)
        {
            if (!(owner is Player player) || player.Mode != PlayerMode.Rolling)
            {
                return;
            }

            foreach (Projectile projectile in c.Floor.ProjectileList)
            {
                if (!projectile.Removed && projectile.State.Damage > 0f && IsHostile(projectile.State.Side)
                    && Geometry.SegmentHitsCircle(projectile.Pos, projectile.Pos + projectile.Velocity * c.Dt, owner.Pos,
                        owner.Radius + projectile.Radius, out _))
                {
                    TurnAround(c, owner, projectile);
                }
            }
        }

        private static bool IsHostile(SourceSide side)
        {
            return side == SourceSide.Npc || side == SourceSide.World;
        }

        private static void TurnAround(FloorContext c, Actor owner, Projectile projectile)
        {
            CombatTuning combat = c.Tuning.Combat;
            ProjectileState state = projectile.State;
            projectile.Velocity = -projectile.Velocity * combat.DeflectedSpeedFactor;
            state.SourceId = owner.Id;
            state.Side = SourceSide.Brother;
            state.IsDeflected = true;
            state.AmbushFactor = 1f;
            state.RangeLeft = projectile.Velocity.Length * combat.DeflectedSeconds;
            state.HitList.Clear();
            c.Emit(new SimEvent(SimEventKind.Deflected, owner.Id, owner.Id, projectile.Pos, projectile.Velocity.Normalized));
        }
    }
}
