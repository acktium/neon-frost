using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Brains
{
    /// <summary>
    /// Begrenzt, wie viele Gegner zugleich gegen die Brüder kämpfen (W-10, tuning/calm). Wer keinen Platz hat, hält sichtbar
    /// Abstand und rückt nach, sobald einer fällt. Wer getroffen wird oder einen Bruder dicht vor sich hat, tritt sofort vor;
    /// dafür tritt der Fernste zurück, der gerade nicht angreift. Bosse und Cyberpsychos zählen mit, warten aber nie.
    /// </summary>
    internal static class FrontLine
    {
        /// <summary>Einmal je Schritt, bevor die Figuren denken.</summary>
        public static void Step(FloorContext c)
        {
            int fighting = 0;
            foreach (Npc npc in c.Floor.NpcList)
            {
                npc.Brain.IsHoldingBack &= IsAgainstBrothers(c.Floor, npc) && MayWait(npc);
                fighting += IsFighting(c.Floor, npc) ? 1 : 0;
            }

            foreach (Npc npc in c.Floor.NpcList)
            {
                if (npc.Brain.IsHoldingBack && DistanceToTarget(c.Floor, npc) < c.Tuning.Behavior.StepForwardPx
                    && LineOfSight.IsClear(c.Floor, npc.Pos, c.Floor.FindActor(npc.Brain.TargetId).Pos))
                {
                    StepForward(c, npc, c.Tuning.Behavior.StepForwardPx);
                }
            }

            // Ein Cyberpsycho oder Boss kommt dazu, ohne zu warten: Dafür tritt jemand anderes zurück.
            for (; fighting > c.Tuning.Calm.MaxFighters && FindFarthest(c.Floor, 0f) is Npc farthest; fighting--)
            {
                farthest.Brain.IsHoldingBack = true;
            }

            for (; fighting < c.Tuning.Calm.MaxFighters; fighting++)
            {
                Npc next = FindNext(c.Floor);
                if (next == null)
                {
                    return;
                }

                next.Brain.IsHoldingBack = false;
            }
        }

        /// <summary>Nach dem Entdecken: Er stellt sich hinten an; ist Platz, holt ihn schon der nächste Step nach vorn.</summary>
        public static void Enter(Npc npc, Actor target)
        {
            npc.Brain.IsHoldingBack = target is Player && !npc.IsAlly && MayWait(npc);
        }

        /// <summary>Er wehrt sich jetzt. Ist die Reihe voll, macht ihm der Fernste Platz, der gerade nichts angesagt hat.</summary>
        /// <param name="onlyBeyondPx">Nur ein Kamerad, der weiter weg ist, macht Platz; ist keiner so fern, bleibt er hinten.</param>
        public static void StepForward(FloorContext c, Npc npc, float onlyBeyondPx = 0f)
        {
            if (!npc.Brain.IsHoldingBack)
            {
                return;
            }

            int fighting = 0;
            foreach (Npc other in c.Floor.NpcList)
            {
                fighting += IsFighting(c.Floor, other) ? 1 : 0;
            }

            Npc farthest = fighting < c.Tuning.Calm.MaxFighters ? null : FindFarthest(c.Floor, onlyBeyondPx);
            if (farthest != null)
            {
                farthest.Brain.IsHoldingBack = true;
            }
            else if (fighting >= c.Tuning.Calm.MaxFighters && onlyBeyondPx > 0f)
            {
                return;
            }

            npc.Brain.IsHoldingBack = false;
        }

        /// <summary>Wartet sein Vortreten ab: Blick zum Ziel, Waffe bereit, außer Reichweite der Drängelei.</summary>
        public static void Wait(FloorContext c, Npc npc, Actor target)
        {
            BehaviorTuning behavior = c.Tuning.Behavior;
            EnemyTuning enemies = c.Tuning.Enemies;
            Vec2 toTarget = CombatMoves.Face(npc, target.Pos);
            float distance = Vec2.Distance(npc.Pos, target.Pos);
            if (distance > behavior.HoldBackFarPx)
            {
                CombatMoves.WalkTo(c, npc, npc.Brain.LastKnownPos, behavior.StrikeApproachSpeedFactor);
                return;
            }

            CombatMoves.KeepSide(c, npc, enemies.StrafeMinSeconds, enemies.StrafeMaxSeconds);
            float radial = distance < behavior.HoldBackNearPx ? -enemies.RetreatSpeedFactor : 0f;
            float lateral = npc.Brain.StrafeSign * enemies.AnchorStrafeFactor;
            npc.Brain.WantedVelocity = (toTarget * radial + toTarget.Perpendicular * lateral) * npc.SpeedPxPerSecond;
        }

        /// <summary>Der Fernste, der gerade kein Angriffsrecht hat und zurücktreten darf.</summary>
        private static Npc FindFarthest(FloorState floor, float beyondPx)
        {
            Npc farthest = null;
            float most = beyondPx;
            foreach (Npc npc in floor.NpcList)
            {
                if (IsFighting(floor, npc) && MayWait(npc) && !AttackDirector.HasRight(floor, npc.Id)
                    && DistanceToTarget(floor, npc) > most)
                {
                    farthest = npc;
                    most = DistanceToTarget(floor, npc);
                }
            }

            return farthest;
        }

        private static Npc FindNext(FloorState floor)
        {
            Npc nearest = null;
            foreach (Npc npc in floor.NpcList)
            {
                if (npc.Brain.IsHoldingBack
                    && (nearest == null || DistanceToTarget(floor, npc) < DistanceToTarget(floor, nearest)))
                {
                    nearest = npc;
                }
            }

            return nearest;
        }

        private static bool IsFighting(FloorState floor, Npc npc)
        {
            return IsAgainstBrothers(floor, npc) && !npc.Brain.IsHoldingBack;
        }

        private static bool IsAgainstBrothers(FloorState floor, Npc npc)
        {
            return npc.IsStanding && !npc.IsAlly && (npc.IsBoss ? npc.BossFight.IsAwake
                : npc.Brain.Mood == NpcMood.Combat && floor.FindActor(npc.Brain.TargetId) is Player);
        }

        private static bool MayWait(Npc npc)
        {
            return !npc.IsBoss && npc.Origin.Role != SpawnRole.Psycho;
        }

        private static float DistanceToTarget(FloorState floor, Npc npc)
        {
            return Vec2.Distance(npc.Pos, floor.FindActor(npc.Brain.TargetId).Pos);
        }
    }
}
