using System;
using System.Collections.Generic;

namespace NeonFrost.Core.Math
{
    /// <summary>Würfelt reproduzierbar (PCG32): gleicher Seed und gleicher Strom ergeben immer dieselbe Folge.</summary>
    public sealed class Rng
    {
        private const ulong Multiplier = 6364136223846793005UL;
        private const float FloatStep = 1f / (1 << 24);

        private readonly ulong seed;
        private readonly ulong stream;
        private readonly ulong increment;
        private ulong state;

        public Rng(ulong seed, ulong stream = 0UL)
        {
            this.seed = seed;
            this.stream = stream;
            increment = (stream << 1) | 1UL;
            unchecked
            {
                state = (increment + seed) * Multiplier + increment;
            }
        }

        public uint NextUInt()
        {
            unchecked
            {
                ulong old = state;
                state = old * Multiplier + increment;
                uint shifted = (uint)(((old >> 18) ^ old) >> 27);
                int rotation = (int)(old >> 59);
                return (shifted >> rotation) | (shifted << (-rotation & 31));
            }
        }

        /// <summary>Gleichverteilt von 0 (einschließlich) bis 1 (ausschließlich).</summary>
        public float NextFloat()
        {
            return (NextUInt() >> 8) * FloatStep;
        }

        /// <summary>Gleichverteilt zwischen min und max.</summary>
        public float Range(float min, float max)
        {
            return min + (max - min) * NextFloat();
        }

        /// <summary>Ganze Zahl von min (einschließlich) bis maxExclusive (ausschließlich), ohne Schieflage.</summary>
        public int RangeInt(int min, int maxExclusive)
        {
            if (maxExclusive <= min)
            {
                throw new ArgumentException("RangeInt braucht maxExclusive größer als min, bekam " + min + " und " + maxExclusive + ".");
            }

            unchecked
            {
                uint span = (uint)(maxExclusive - min);
                uint threshold = (0u - span) % span;
                uint roll = NextUInt();
                while (roll < threshold)
                {
                    roll = NextUInt();
                }

                return min + (int)(roll % span);
            }
        }

        /// <summary>Wahr mit der Wahrscheinlichkeit probability (0 = nie, 1 = immer); würfelt in jedem Fall genau einmal.</summary>
        public bool Chance(float probability)
        {
            return NextFloat() < probability;
        }

        public T Pick<T>(IReadOnlyList<T> items)
        {
            if (items.Count == 0)
            {
                throw new ArgumentException("Pick braucht mindestens einen Eintrag.");
            }

            return items[RangeInt(0, items.Count)];
        }

        public void Shuffle<T>(IList<T> items)
        {
            for (int i = items.Count - 1; i > 0; i--)
            {
                int other = RangeInt(0, i + 1);
                T kept = items[i];
                items[i] = items[other];
                items[other] = kept;
            }
        }

        /// <summary>
        /// Eigener Strom aus demselben Ursprung. Das Ergebnis hängt nur von Seed, Strom und Nummer ab, nicht davon,
        /// wie oft hier schon gewürfelt wurde; ein Wurf mehr im einen Strom verschiebt den anderen nie.
        /// </summary>
        public Rng Fork(ulong childStream)
        {
            unchecked
            {
                return new Rng(Mix(seed + Mix(stream + 1UL)), Mix(childStream));
            }
        }

        // SplitMix64: verteilt auch benachbarte Zahlen (0, 1, 2 ...) über den ganzen Bereich.
        private static ulong Mix(ulong value)
        {
            unchecked
            {
                value += 0x9E3779B97F4A7C15UL;
                value = (value ^ (value >> 30)) * 0xBF58476D1CE4E5B9UL;
                value = (value ^ (value >> 27)) * 0x94D049BB133111EBUL;
                return value ^ (value >> 31);
            }
        }
    }
}
