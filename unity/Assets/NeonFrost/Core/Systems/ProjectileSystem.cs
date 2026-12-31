using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Systems
{
    /// <summary>
    /// Lässt Geschosse fliegen. Je Schritt gilt der früheste Kontakt auf der ganzen Strecke, gleich ob Kachel, Prop oder
    /// Figur; so fliegt auch die schnellste Kugel durch nichts hindurch. Was am Kontakt geschieht, steht in ProjectileHits.
    /// </summary>
    internal static class ProjectileSystem
    {
        // Genug, um eine Ecke zu verlassen; mehr Abpraller in einem einzigen Schritt gibt es nicht.
        private const int MaxContactsPerStep = 4;

        internal static void Step(FloorContext c)
        {
            foreach (Projectile projectile in c.Floor.ProjectileList)
            {
                projectile.PrevPos = projectile.Pos;
                Fly(c, projectile);
            }
        }

        private static void Fly(FloorContext c, Projectile projectile)
        {
            ProjectileState state = projectile.State;
            if (state.IsLobbed)
            {
                projectile.Velocity *= System.MathF.Exp(-c.Tuning.Combat.GrenadeDragPerSecond * c.Dt);
            }

            float left = System.MathF.Min(projectile.Velocity.Length * c.Dt, state.RangeLeft);
            state.RangeLeft -= left;
            for (int contact = 0; contact < MaxContactsPerStep && left > 0f && !projectile.Removed; contact++)
            {
                Vec2 from = projectile.Pos;
                Vec2 to = from + projectile.Velocity.Normalized * left;
                bool hitsWorld = Collision.FindBulletHit(c.Floor, from, to, out WorldHit wall);
                Actor target = FindTarget(c, projectile, from, to, hitsWorld ? wall.T : 1f, out float t);
                if (target != null)
                {
                    projectile.Pos = Vec2.Lerp(from, to, t);
                    left *= 1f - t;
                    ProjectileHits.HitActor(c, projectile, target);
                }
                else if (hitsWorld)
                {
                    left *= 1f - wall.T;
                    ProjectileHits.HitWorld(c, projectile, wall);
                }
                else
                {
                    projectile.Pos = to;
                    left = 0f;
                }
            }

            if (!projectile.Removed && HasEnded(c, state))
            {
                ProjectileHits.End(c, projectile, null, "");
            }
        }

        private static bool HasEnded(FloorContext c, ProjectileState state)
        {
            if (state.FuseLeft > 0f)
            {
                state.FuseLeft -= c.Dt;
                return state.FuseLeft <= 0f;
            }

            return state.RangeLeft <= 0f;
        }

        private static Actor FindTarget(FloorContext c, Projectile projectile, Vec2 from, Vec2 to, float limit, out float t)
        {
            t = limit;
            Actor best = null;
            if (projectile.State.IsLobbed && projectile.State.FuseLeft > c.Tuning.Combat.GrenadeContactSeconds)
            {
                return null;
            }

            foreach (Player player in c.Floor.PlayerList)
            {
                // Durch einen rollenden Bruder fliegen Kugeln hindurch, außer er wirft sie zurück.
                if (player.Mode != PlayerMode.Rolling || ProjectileHits.Deflects(c, projectile, player))
                {
                    best = Nearer(c, projectile, player, from, to, best, ref t);
                }
            }

            foreach (Npc npc in c.Floor.NpcList)
            {
                best = Nearer(c, projectile, npc, from, to, best, ref t);
            }

            return best;
        }

        private static Actor Nearer(FloorContext c, Projectile projectile, Actor actor, Vec2 from, Vec2 to, Actor best, ref float t)
        {
            ProjectileState state = projectile.State;
            if (actor.Id == state.SourceId || !actor.IsStanding || state.HitList.Contains(actor.Id)
                || !TouchesBody(c.Tuning.Combat, projectile, actor, from, to, out float hit) || hit > t
                || IsTooWeakForBrother(c, state, actor) || !HitRules.IsAllowed(c, actor, ProjectileHits.RequestOf(c, projectile)))
            {
                return best;
            }

            t = hit;
            return actor;
        }

        /// <summary>
        /// Berührt die Strecke die Figur? Sie ist für Geschosse eine Ellipse, höher als breit: Man zielt auf den Körper, nicht auf
        /// die Füße. Gerechnet wird mit gestauchter Höhe, dann ist sie wieder ein Kreis.
        /// </summary>
        private static bool TouchesBody(CombatTuning combat, Projectile projectile, Actor actor, Vec2 from, Vec2 to, out float t)
        {
            float radius = actor.Radius + projectile.Radius;
            float halfWidth = radius + combat.BodyHitExtraWidthPx;
            float squash = halfWidth / (radius + combat.BodyHitExtraHeightPx);
            Vec2 start = from - actor.Pos;
            Vec2 end = to - actor.Pos;
            return Geometry.SegmentHitsCircle(new Vec2(start.X, start.Y * squash), new Vec2(end.X, end.Y * squash), Vec2.Zero,
                halfWidth, out t);
        }

        /// <summary>Schwache Kugeln des Bruders fliegen durch: Dauerfeuer soll den anderen nicht wie eine Wand aufhalten.</summary>
        private static bool IsTooWeakForBrother(FloorContext c, ProjectileState state, Actor actor)
        {
            return actor is Player && state.Side == SourceSide.Brother
                && state.Damage * state.BonusFactor < c.Tuning.Combat.BrotherBulletMinDamage;
        }
    }
}
