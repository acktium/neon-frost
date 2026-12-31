using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Model;
using NeonFrost.Core.Run;

namespace NeonFrost.Tools.Measure
{
    /// <summary>
    /// Misst je Kampfsekunde, wie viel zugleich los ist (W-10): Gegnerkugeln in der Luft, Gegner im Kampf, verschiedene
    /// Angreifer, Treffer an den Brüdern. Einzelgrenzen prüfen die Tests; hier fällt auf, wenn es schleichend hektischer wird.
    /// </summary>
    internal sealed class CalmMeter : IBotWatcher
    {
        private readonly HashSet<int> attackers = new HashSet<int>();
        private int second;
        private int steps;
        private float bulletSum;
        private int mostFighting;
        private int hurts;

        /// <summary>Gegnerkugeln in der Luft, Mittel der Sekunde.</summary>
        public Series Bullets { get; } = new Series();

        /// <summary>Gegner, die gerade gegen einen Bruder kämpfen, Höchstwert der Sekunde.</summary>
        public Series Fighting { get; } = new Series();

        /// <summary>Verschiedene Gegner, die in dieser Sekunde eine Ansage begannen, schossen oder schlugen.</summary>
        public Series Attackers { get; } = new Series();

        public Series Hurts { get; } = new Series();

        public void BeforeStep(GameSession session)
        {
        }

        public void AfterStep(GameSession session, IReadOnlyList<SimEvent> events)
        {
            FloorState floor = session.Floor;
            if (floor == null)
            {
                return;
            }

            if ((int)floor.Time != second)
            {
                CloseSecond();
                second = (int)floor.Time;
            }

            steps++;
            bulletSum += CountBullets(floor);
            mostFighting = System.Math.Max(mostFighting, CountFighting(floor));
            foreach (SimEvent happened in events)
            {
                NoteEvent(floor, happened);
            }
        }

        private void NoteEvent(FloorState floor, in SimEvent happened)
        {
            bool isAttack = happened.Kind == SimEventKind.WindupStarted || happened.Kind == SimEventKind.Shot
                || happened.Kind == SimEventKind.Swing;
            if (isAttack && IsFoe(floor, happened.SourceId))
            {
                attackers.Add(happened.SourceId);
            }

            bool isHurt = happened.Kind == SimEventKind.Hit && happened.Amount + happened.Amount2 > 0f
                && (happened.Flags & (HitFlags.Friendly | HitFlags.OverTime)) == 0;
            hurts += isHurt && floor.FindActor(happened.TargetId) is Player ? 1 : 0;
        }

        private static bool IsFoe(FloorState floor, int id)
        {
            Prop device = floor.FindProp(id);
            return device != null ? device.State.AllyLeft <= 0f : floor.FindNpc(id) is Npc npc && TargetsBrother(floor, npc);
        }

        private static int CountBullets(FloorState floor)
        {
            int count = 0;
            foreach (Projectile projectile in floor.Projectiles)
            {
                count += projectile.State.Side == SourceSide.Npc && !projectile.Removed ? 1 : 0;
            }

            return count;
        }

        private static int CountFighting(FloorState floor)
        {
            int count = 0;
            foreach (Npc npc in floor.Npcs)
            {
                count += npc.IsStanding && TargetsBrother(floor, npc) ? 1 : 0;
            }

            return count;
        }

        private static bool TargetsBrother(FloorState floor, Npc npc)
        {
            return !npc.IsAlly && (npc.IsBoss ? npc.BossFight.IsAwake
                : npc.Brain.Mood == NpcMood.Combat && floor.FindActor(npc.Brain.TargetId) is Player);
        }

        // Nur Sekunden, in denen gekämpft wird; Laufwege würden jeden Mittelwert schönen.
        private void CloseSecond()
        {
            if (steps > 0 && (mostFighting > 0 || bulletSum > 0f || attackers.Count > 0))
            {
                Bullets.Add(bulletSum / steps);
                Fighting.Add(mostFighting);
                Attackers.Add(attackers.Count);
                Hurts.Add(hurts);
            }

            steps = 0;
            bulletSum = 0f;
            mostFighting = 0;
            hurts = 0;
            attackers.Clear();
        }
    }
}
