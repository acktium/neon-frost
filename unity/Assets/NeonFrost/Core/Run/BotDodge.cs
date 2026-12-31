using NeonFrost.Core.Api;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Run
{
    /// <summary>
    /// Lässt den Bot ausweichen wie ein mittelmäßiger Mensch: Er sieht Kugeln, eingerastete Ansagen, Einschläge und Feuer,
    /// vergleicht acht Richtungen und geht in die sicherste. Reicht Gehen nicht, rollt er.
    /// </summary>
    internal static class BotDodge
    {
        private const int Directions = 8;
        private const float LookAheadSeconds = 0.7f;
        private const float SampleSeconds = 0.07f;
        private const float MarginPx = 6f;
        private const float ProbePx = 40f;
        private const float RollBelowSeconds = 0.3f;

        // Gewichte: Eine Ansage trifft härter als eine Kugel, Feuer schwächer. Der Wunschweg entscheidet nur bei Gleichstand.
        private const float PlanWeight = 3f;
        private const float BlastWeight = 3f;
        private const float FireWeight = 0.8f;
        private const float DetourWeight = 0.05f;

        /// <summary>Ändert die Laufrichtung, wenn der gewünschte Weg in eine Gefahr führt; sonst bleibt alles, wie es war.</summary>
        /// <param name="wantsRoll">Wahr: Gehen reicht nicht mehr, die Rolle ist bereit.</param>
        public static Vec2 Adjust(FloorContext c, Player player, Vec2 wanted, out bool wantsRoll)
        {
            wantsRoll = false;
            Vec2 wish = wanted.ClampLength(1f);
            float soonest = float.MaxValue;
            float least = DangerOf(c, player, wish, ref soonest);
            if (least <= 0f)
            {
                return wanted;
            }

            Vec2 best = wish;
            float ignored = 0f;
            for (int i = 0; i <= Directions; i++)
            {
                Vec2 way = i == Directions ? Vec2.Zero : Vec2.FromAngle(MathUtil.TwoPi * i / Directions);
                if (!SweepTest.IsClear(c.Floor, player.Pos, player.Pos + way * ProbePx, player.Radius, false, canOpenLocked: false))
                {
                    continue;
                }

                float danger = DangerOf(c, player, way, ref ignored) + Vec2.Distance(way, wish) * DetourWeight;
                if (danger < least)
                {
                    least = danger;
                    best = way;
                }
            }

            wantsRoll = least >= 1f && soonest < RollBelowSeconds && player.Motion.RollCooldown <= 0f && best.LengthSquared > 0f;
            return best;
        }

        /// <summary>Wie gefährlich ist es, in diese Richtung zu gehen? soonest nennt, wann der erste Treffer käme.</summary>
        private static float DangerOf(FloorContext c, Player player, Vec2 way, ref float soonest)
        {
            Vec2 velocity = way * player.Class.SpeedPxPerSecond;
            float danger = 0f;
            foreach (Projectile projectile in c.Floor.ProjectileList)
            {
                if (projectile.State.Side == SourceSide.Npc && !projectile.State.IsLobbed && !projectile.Removed)
                {
                    float hit = SecondsToHit(player, velocity, projectile);
                    danger += hit < LookAheadSeconds ? 2f - hit : 0f;
                    soonest = System.MathF.Min(soonest, hit);
                }
            }

            foreach (Npc npc in c.Floor.NpcList)
            {
                danger += npc.IsAlly ? 0f : DangerOfPlan(player, velocity, npc.Brain.Plan, ref soonest);
            }

            foreach (Prop prop in c.Floor.PropList)
            {
                danger += prop.State.AllyLeft > 0f ? 0f : DangerOfPlan(player, velocity, prop.State.Plan, ref soonest);
            }

            foreach (Zone zone in c.Floor.ZoneList)
            {
                float seconds = zone.Effect == ZoneEffect.Blast ? zone.State.FuseLeft : SampleSeconds;
                Vec2 spot = player.Pos + velocity * MathUtil.Clamp(seconds, SampleSeconds, LookAheadSeconds);
                if (!zone.Removed && Vec2.Distance(spot, zone.Pos) < zone.Radius + player.Radius + MarginPx)
                {
                    danger += zone.Effect == ZoneEffect.Blast ? BlastWeight : FireWeight;
                    soonest = System.MathF.Min(soonest, seconds);
                }
            }

            return danger;
        }

        // Vor dem Einrasten folgt eine Linie dem Ziel; dann wegzulaufen brächte nichts und sähe nur zappelig aus.
        private static float DangerOfPlan(Player player, Vec2 velocity, AttackPlan plan, ref float soonest)
        {
            if (plan == null || plan.Shape == AttackShape.Line && !plan.IsLocked)
            {
                return 0f;
            }

            Vec2 spot = player.Pos + velocity * MathUtil.Clamp(plan.WindupLeft, SampleSeconds, LookAheadSeconds);
            if (!plan.Covers(spot, player.Radius + MarginPx))
            {
                return 0f;
            }

            soonest = System.MathF.Min(soonest, plan.WindupLeft);
            return PlanWeight;
        }

        private static float SecondsToHit(Player player, Vec2 velocity, Projectile projectile)
        {
            float reach = player.Radius + projectile.Radius + MarginPx;
            for (float t = 0f; t < LookAheadSeconds; t += SampleSeconds)
            {
                Vec2 bullet = projectile.Pos + projectile.Velocity * t;
                if (Vec2.Distance(bullet, player.Pos + velocity * t) < reach
                    && projectile.Velocity.Length * t <= projectile.State.RangeLeft + reach)
                {
                    return t;
                }
            }

            return float.MaxValue;
        }
    }
}
