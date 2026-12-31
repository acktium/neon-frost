using System;
using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Brains;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Services
{
    /// <summary>
    /// Vergibt alle Angriffsrechte und führt alle Ansagen. Hier und nur hier wird entschieden, wie viele Gegner die Brüder
    /// zugleich angehen dürfen (W-10); die Grenzen stehen in tuning/calm. Ablauf: TryRequest, dann Announce, dann
    /// Ausführung durch den Besitzer, dann Finish und Release. Bosse, Cyberpsychos und Geschütze gehen denselben Weg.
    /// </summary>
    internal static class AttackDirector
    {
        /// <summary>
        /// Bittet um ein Recht; wahr auch, wenn der Angreifer es schon hat. Ein Fernrecht verlängert sich dann, ein Nahrecht
        /// nicht: Ein Bedränger, der nicht zum Zug kommt, macht nach seiner Zeit Platz.
        /// </summary>
        /// <param name="seconds">So lange gilt es höchstens. Fern: Ansage + Salve + rightPauseSeconds. Nah: brawlerTimeoutSeconds.</param>
        public static bool TryRequest(FloorContext c, int sourceId, int targetId, AttackRightKind kind, float seconds)
        {
            List<AttackRight> rights = c.Floor.Director.RightList;
            for (int i = 0; i < rights.Count; i++)
            {
                if (rights[i].SourceId == sourceId && rights[i].TargetId == targetId && rights[i].Kind == kind)
                {
                    if (kind == AttackRightKind.Ranged)
                    {
                        rights[i].SecondsLeft = MathF.Max(rights[i].SecondsLeft, seconds);
                    }

                    return true;
                }
            }

            if (HasRight(c.Floor, sourceId) || BossGuard.IsAttacking(c.Floor, sourceId) || AttackLimits.IsFull(c, targetId, kind))
            {
                return false;
            }

            rights.Add(new AttackRight(sourceId, targetId, kind, seconds));
            return true;
        }

        /// <summary>
        /// Beginnt eine Ansage. Falsch, wenn dasselbe Ziel schon einen Nahkampf-Schwung angesagt bekommt. Ohne Recht oder
        /// kürzer als erlaubt anzusagen ist ein Programmierfehler.
        /// </summary>
        public static bool Announce(FloorContext c, AttackPlan plan, Vec2 origin, Vec2 direction)
        {
            if (!HasRight(c.Floor, plan.SourceId))
            {
                throw new InvalidOperationException("Figur " + plan.SourceId + " sagt einen Angriff ohne Angriffsrecht an.");
            }

            float shortest = ShortestWindup(c, plan.SourceId, plan.Kind);
            if (plan.WindupTotal < shortest)
            {
                throw new InvalidOperationException("Die Ansage dauert " + plan.WindupTotal + " s, erlaubt sind mindestens "
                    + shortest + " s.");
            }

            if (plan.Kind == AttackRightKind.Melee && HasMeleeAnnouncement(c.Floor, plan.TargetId)
                || BossGuard.IsAttacking(c.Floor, plan.SourceId))
            {
                return false;
            }

            plan.Origin = origin;
            plan.Direction = direction;
            SetPlan(c.Floor, plan.SourceId, plan);
            c.Emit(new SimEvent(SimEventKind.WindupStarted, plan.SourceId, plan.TargetId, origin, direction, plan.WindupTotal));
            return true;
        }

        /// <summary>
        /// Meldet eine Ansage, die nicht aus einer Form an der Figur besteht, sondern aus schon gelegten, sichtbaren Marken
        /// (Mörser, Geschenkteppich). Es gelten dieselben Regeln wie für Announce.
        /// </summary>
        /// <param name="seconds">Zeit, bis die erste Marke hochgeht.</param>
        public static void AnnounceMarks(FloorContext c, int sourceId, int targetId, Vec2 origin, float seconds)
        {
            if (!HasRight(c.Floor, sourceId) || seconds < ShortestWindup(c, sourceId, AttackRightKind.Ranged))
            {
                throw new InvalidOperationException("Figur " + sourceId + " legt Marken ohne Angriffsrecht oder zu kurz angesagt.");
            }

            c.Emit(new SimEvent(SimEventKind.WindupStarted, sourceId, targetId, origin, amount: seconds));
        }

        /// <summary>Ein Boss beginnt seinen Angriff: Alle anderen brechen ab, damit immer nur eine Gefahr zu lesen ist.</summary>
        public static void SilenceOthers(FloorContext c, int bossId)
        {
            List<AttackRight> rights = c.Floor.Director.RightList;
            for (int i = rights.Count - 1; i >= 0; i--)
            {
                if (i < rights.Count && rights[i].SourceId != bossId)
                {
                    CancelAll(c, rights[i].SourceId);
                }
            }
        }

        /// <summary>Führt Ort und Richtung einer laufenden Ansage nach; ist sie eingerastet, ändert sich nichts mehr.</summary>
        public static void Aim(AttackPlan plan, Vec2 origin, Vec2 direction)
        {
            if (!plan.IsLocked)
            {
                plan.Origin = origin;
                plan.Direction = direction;
            }
        }

        /// <summary>Der Angriff ist geschehen: Die Ansage verschwindet, das Recht läuft weiter.</summary>
        public static void Finish(FloorContext c, int sourceId)
        {
            SetPlan(c.Floor, sourceId, null);
        }

        /// <summary>Gibt das Recht eines Angreifers zurück, ohne eine Ansage abzubrechen.</summary>
        public static void Release(FloorContext c, int sourceId)
        {
            List<AttackRight> rights = c.Floor.Director.RightList;
            for (int i = rights.Count - 1; i >= 0; i--)
            {
                if (rights[i].SourceId == sourceId)
                {
                    rights.RemoveAt(i);
                }
            }
        }

        /// <summary>Bricht Ansage und Salve ab und gibt alles frei: bei Tod, Betäubung, Zielverlust, Seitenwechsel.</summary>
        public static void CancelAll(FloorContext c, int sourceId)
        {
            Release(c, sourceId);
            AttackPlan plan = PlanOf(c.Floor, sourceId);
            if (plan == null)
            {
                return;
            }

            SetPlan(c.Floor, sourceId, null);
            Npc npc = c.Floor.FindNpc(sourceId);
            if (npc != null)
            {
                npc.Brain.ShotsLeft = 0;
            }

            c.Emit(new SimEvent(SimEventKind.WindupCancelled, sourceId, plan.TargetId, plan.Origin));
        }

        /// <summary>Bricht alles ab, was diesem Ziel gilt: Der Bruder liegt am Boden.</summary>
        public static void CancelAgainst(FloorContext c, int targetId)
        {
            List<AttackRight> rights = c.Floor.Director.RightList;
            for (int i = rights.Count - 1; i >= 0; i--)
            {
                if (i < rights.Count && rights[i].TargetId == targetId)
                {
                    CancelAll(c, rights[i].SourceId);
                }
            }
        }

        /// <summary>Zu Beginn von BrainSystem: zählt Ansagen und Rechte herunter; Abgelaufenes wird frei.</summary>
        public static void Step(FloorContext c)
        {
            List<AttackRight> rights = c.Floor.Director.RightList;
            for (int i = rights.Count - 1; i >= 0; i--)
            {
                AttackPlan plan = PlanOf(c.Floor, rights[i].SourceId);
                Npc npc = c.Floor.FindNpc(rights[i].SourceId);
                if (IsGone(c.Floor, npc, rights[i].SourceId))
                {
                    rights.RemoveAt(i);
                    continue;
                }

                if (npc != null && npc.Status.FlinchLeft > 0f)
                {
                    // Wer taumelt, hält Ansage und Salve an, statt sie abzubrechen: Der Schlag kommt später, aber er kommt.
                    continue;
                }

                if (plan != null)
                {
                    plan.WindupLeft -= c.Dt;
                }

                rights[i].SecondsLeft -= c.Dt;
                if (rights[i].SecondsLeft <= 0f && plan == null)
                {
                    rights.RemoveAt(i);
                }
            }
        }

        public static bool HasRight(FloorState floor, int sourceId)
        {
            List<AttackRight> rights = floor.Director.RightList;
            for (int i = 0; i < rights.Count; i++)
            {
                if (rights[i].SourceId == sourceId)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Vergebene Rechte einer Art gegen ein Ziel; targetId 0 zählt alle Ziele.</summary>
        public static int Count(FloorState floor, AttackRightKind kind, int targetId = 0)
        {
            int count = 0;
            List<AttackRight> rights = floor.Director.RightList;
            for (int i = 0; i < rights.Count; i++)
            {
                if (rights[i].Kind == kind && (targetId == 0 || rights[i].TargetId == targetId))
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>Laufende Ansage einer Figur oder eines Geschützes; null ohne.</summary>
        public static AttackPlan PlanOf(FloorState floor, int sourceId)
        {
            return floor.FindNpc(sourceId)?.Brain.Plan ?? floor.FindProp(sourceId)?.State.Plan;
        }

        private static bool IsGone(FloorState floor, Npc npc, int sourceId)
        {
            if (npc != null)
            {
                return !npc.IsStanding;
            }

            Prop prop = floor.FindProp(sourceId);
            return prop == null || prop.IsDestroyed;
        }

        /// <summary>Kürzeste erlaubte Ansage dieses Angreifers in Sekunden; wer kürzer ansagen will, nimmt diesen Wert.</summary>
        public static float ShortestWindup(FloorContext c, int sourceId, AttackRightKind kind)
        {
            CalmTuning calm = c.Tuning.Calm;
            Npc npc = c.Floor.FindNpc(sourceId);
            if (npc != null && npc.Brain.IsSpecialAttack)
            {
                return calm.MinSpecialWindupSeconds;
            }

            if (kind == AttackRightKind.Melee)
            {
                return calm.MinMeleeWindupSeconds;
            }

            if (npc == null)
            {
                return calm.MinTurretWindupSeconds;
            }

            return npc.IsElite ? calm.EliteRangedWindupSeconds : npc.IsBoss ? calm.MinBossAnnounceSeconds : calm.MinRangedWindupSeconds;
        }

        private static bool HasMeleeAnnouncement(FloorState floor, int targetId)
        {
            List<AttackRight> rights = floor.Director.RightList;
            for (int i = 0; i < rights.Count; i++)
            {
                if (rights[i].Kind == AttackRightKind.Melee && rights[i].TargetId == targetId
                    && PlanOf(floor, rights[i].SourceId) != null)
                {
                    return true;
                }
            }

            return false;
        }

        private static void SetPlan(FloorState floor, int sourceId, AttackPlan plan)
        {
            Npc npc = floor.FindNpc(sourceId);
            if (npc != null)
            {
                npc.Brain.Plan = plan;
                return;
            }

            Prop prop = floor.FindProp(sourceId);
            if (prop != null)
            {
                prop.State.Plan = plan;
            }
        }
    }
}
