using System;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Services
{
    /// <summary>
    /// Der einzige Weg, eine Figur zu bewegen. Kein Weg führt in eine Wand hinein; wer durch eine Verschiebung doch einmal
    /// steckt, darf sich hinaus-, aber nicht weiter hineinbewegen.
    /// </summary>
    internal static class MotionService
    {
        // Ein Teilschritt ist kleiner als der Körper, damit auch bei hohem Tempo keine Ecke übersprungen wird.
        private const float SubstepRadiusFactor = 0.65f;
        private const float SubstepMinPx = 3f;
        private const float SubstepMaxPx = 8f;

        // Halbierungen des letzten Teilschritts vor einer Wand; danach steht die Figur auf 0,1 px genau an ihr.
        private const int FlushHalvings = 6;

        // Unter so viel Rest eines gewollten Weges gilt ein Rückstoß als von der Wand aufgehalten.
        private const float StoppedShare = 0.5f;

        // Rundung beim Hinausgehen aus einer Überschneidung.
        private const float StuckTolerance = 1e-4f;

        private const string WallHitSound = "door_bash";

        /// <summary>
        /// Bewegt um eine Strecke in Pixeln, je Achse getrennt, damit man an Wänden entlanggleitet; um eine Ecke, die nur
        /// der Rand des Körpers streift, rutscht man herum. Gibt den echten Weg zurück.
        /// </summary>
        public static Vec2 Move(FloorContext c, Actor actor, Vec2 distance)
        {
            if (IsHidden(actor))
            {
                return Vec2.Zero;
            }

            if (actor is Player player && c.Run.Options.KeepTogether)
            {
                distance = Leash.Limit(c, player, distance);
            }

            Vec2 start = actor.Pos;
            float length = distance.Length;
            if (length <= 0f)
            {
                return Vec2.Zero;
            }

            float radius = CollisionRadius(c.Tuning, actor);
            float step = MathUtil.Clamp(radius * SubstepRadiusFactor, SubstepMinPx, SubstepMaxPx);
            int count = (int)MathF.Ceiling(length / step);
            Vec2 part = distance / count;
            for (int i = 0; i < count; i++)
            {
                bool movedX = TryStep(c.Floor, actor, new Vec2(part.X, 0f), radius, part.Y == 0f);
                bool movedY = TryStep(c.Floor, actor, new Vec2(0f, part.Y), radius, part.X == 0f);
                if (!movedX && !movedY)
                {
                    break;
                }
            }

            WalkAroundVehicle(c, actor, distance, radius);
            return actor.Pos - start;
        }

        /// <summary>
        /// Gibt einen Stoß. Brüder und Körperarten nehmen ihn verschieden auf, Bosse gar nicht; die Summe ist gedeckelt.
        /// </summary>
        public static void Push(FloorContext c, Actor actor, Vec2 direction, float pxPerSecond)
        {
            float factor = PushFactor(c.Tuning.Combat, actor);
            if (factor > 0f)
            {
                Vec2 sum = actor.Knockback + direction.Normalized * (pxPerSecond * factor);
                actor.Knockback = sum.ClampLength(c.Tuning.Combat.KnockbackMaxPxPerSecond);
            }
        }

        /// <summary>
        /// Bewegt einen Schritt lang durch Rückstoß und lässt ihn abklingen; einmal je Figur und Schritt. Eine Wand nimmt
        /// ihm die Richtung, in die sie steht; ein harter Aufprall ist zu hören, verletzt aber nicht.
        /// </summary>
        public static void StepKnockback(FloorContext c, Actor actor)
        {
            CombatTuning combat = c.Tuning.Combat;
            if (actor.Knockback.Length < combat.KnockbackStopPxPerSecond)
            {
                actor.Knockback = Vec2.Zero;
                return;
            }

            Vec2 wanted = actor.Knockback * c.Dt;
            Vec2 moved = Move(c, actor, wanted);
            var left = new Vec2(
                IsStopped(wanted.X, moved.X) ? 0f : actor.Knockback.X,
                IsStopped(wanted.Y, moved.Y) ? 0f : actor.Knockback.Y);
            if ((actor.Knockback - left).Length >= combat.WallHitPxPerSecond)
            {
                c.Emit(new SimEvent(SimEventKind.Sound, actor.Id, pos: actor.Pos, amount: 1f, key: WallHitSound));
            }

            actor.Knockback = left * MathF.Exp(-combat.KnockbackDecayPerSecond * c.Dt);
        }

        /// <summary>Setzt an einen Ort, ohne Weg und ohne Überblendung im Bild. Der Ort muss frei sein.</summary>
        public static void Teleport(Actor actor, Vec2 pos)
        {
            actor.Pos = pos;
            actor.PrevPos = pos;
        }

        /// <summary>Merkt sich den Ort vor dem Schritt, für die Überblendung im Bild.</summary>
        public static void RememberPos(Actor actor)
        {
            actor.PrevPos = actor.Pos;
        }

        /// <summary>Radius, mit dem die Figur an Wände und Props stößt.</summary>
        public static float CollisionRadius(TuningSet tuning, Actor actor)
        {
            return actor.Radius * (actor is Player ? tuning.Player.CollisionRadiusFactor : tuning.Enemies.CollisionRadiusFactor);
        }

        // Im Versteck rührt sich niemand, auch nicht durch Stöße oder einen Boss, der sich dagegen lehnt.
        private static bool IsHidden(Actor actor)
        {
            return actor is Player player && player.IsHidden;
        }

        private static bool IsStopped(float wanted, float moved)
        {
            return wanted != 0f && moved / wanted < StoppedShare;
        }

        private static bool TryStep(FloorState floor, Actor actor, Vec2 step, float radius, bool mayRoundCorner)
        {
            if (step.X == 0f && step.Y == 0f)
            {
                return false;
            }

            // Wer frei steht, bleibt frei; wer schon steckt, darf nur nicht tiefer. Ein fester Aufschlag käme mit jedem Schritt
            // dazu und ließe Figuren langsam in Wände kriechen.
            float allowed = MathF.Max(Collision.TolerancePx, DepthAt(floor, actor.Pos, radius, actor.IsFlying) + StuckTolerance);
            float depth = DepthAt(floor, actor.Pos + step, radius, actor.IsFlying, out Vec2 push);
            if (depth <= allowed)
            {
                actor.Pos += step;
                return true;
            }

            bool isFlush = StepFlush(floor, actor, step, radius, allowed);
            return mayRoundCorner && RoundCorner(floor, actor, step, push, radius) || isFlush;
        }

        /// <summary>Geht so weit an das Hindernis heran, wie es geht; wahr, wenn das noch ein sichtbares Stück war.</summary>
        private static bool StepFlush(FloorState floor, Actor actor, Vec2 step, float radius, float allowed)
        {
            float free = 0f;
            float blocked = 1f;
            for (int i = 0; i < FlushHalvings; i++)
            {
                float middle = (free + blocked) * 0.5f;
                if (DepthAt(floor, actor.Pos + step * middle, radius, actor.IsFlying) <= allowed)
                {
                    free = middle;
                }
                else
                {
                    blocked = middle;
                }
            }

            actor.Pos += step * free;
            return free > 0f;
        }

        /// <summary>
        /// Weicht quer zur Laufrichtung aus, wenn nur der Rand des Kreises an einer Ecke hängt. An einer glatten Wand zeigt
        /// der Ausweg genau zurück, dann geschieht nichts.
        /// </summary>
        private static bool RoundCorner(FloorState floor, Actor actor, Vec2 step, Vec2 push, float radius)
        {
            Vec2 aside = step.X != 0f ? new Vec2(0f, push.Y) : new Vec2(push.X, 0f);
            if (aside.Length <= Collision.TolerancePx)
            {
                return false;
            }

            Vec2 next = actor.Pos + aside.ClampLength(step.Length);
            if (DepthAt(floor, next, radius, actor.IsFlying) > Collision.TolerancePx)
            {
                return false;
            }

            actor.Pos = next;
            return true;
        }

        // Wände und Dinge kennt Collision, fahrende Autos VehicleBody; Fliegende stört beides nicht.
        private static float DepthAt(FloorState floor, Vec2 center, float radius, bool isFlying)
        {
            return DepthAt(floor, center, radius, isFlying, out _);
        }

        private static float DepthAt(FloorState floor, Vec2 center, float radius, bool isFlying, out Vec2 push)
        {
            float depth = Collision.Depth(floor, center, radius, isFlying, out push);
            Vec2 way = Vec2.Zero;
            float byVehicle = isFlying ? 0f : VehicleBody.Depth(floor, center, radius, out way);
            push = byVehicle > depth ? way : push;
            return MathF.Max(depth, byVehicle);
        }

        /// <summary>
        /// Das Wegenetz kennt keine Autos. Läuft eine Figur des Spiels gegen eines, geht sie darum am Blech entlang zum näheren
        /// Ende. Brüder steuern selbst.
        /// </summary>
        private static void WalkAroundVehicle(FloorContext c, Actor actor, Vec2 distance, float radius)
        {
            if (!(actor is Npc) || actor.IsFlying || c.Floor.Traffic.VehicleList.Count == 0)
            {
                return;
            }

            Vec2 way = VehicleBody.WayAround(c.Floor, actor.Pos + distance.Normalized, radius);
            TryStep(c.Floor, actor, way * MathF.Min(distance.Length, SubstepMaxPx), radius, mayRoundCorner: false);
        }

        private static float PushFactor(CombatTuning combat, Actor actor)
        {
            if (IsHidden(actor))
            {
                return 0f;
            }

            if (actor is Player)
            {
                return combat.PlayerKnockbackFactor;
            }

            if (((Npc)actor).IsBoss)
            {
                return 0f;
            }

            switch (actor.Body)
            {
                case BodyKind.Armor:
                    return combat.KnockbackArmorFactor;
                case BodyKind.Robot:
                    return combat.KnockbackRobotFactor;
                default:
                    return combat.KnockbackPersonFactor;
            }
        }
    }
}
