namespace NeonFrost.Core.Model
{
    /// <summary>Hält die Restzeiten aller Zustände einer Figur. Gesetzt werden sie nur über StatusService.</summary>
    public sealed class StatusState
    {
        private readonly float[] left = new float[StatusTable.All.Count];
        private readonly float[] strength = new float[StatusTable.All.Count];

        internal StatusState()
        {
            for (int i = 0; i < StatusTable.All.Count; i++)
            {
                StatusEntry entry = StatusTable.All[i];
                strength[(int)entry.Kind] = entry.RestStrength;
            }
        }

        /// <summary>Sekunden bis zum nächsten Brandschaden.</summary>
        public float BurnTickLeft { get; internal set; }

        /// <summary>Wer den Brand gelegt hat; 0 bei Umwelt.</summary>
        public int BurnSourceId { get; internal set; }

        /// <summary>Seite des Brandstifters; bleibt gültig, wenn es ihn nicht mehr gibt.</summary>
        public SourceSide BurnSourceSide { get; internal set; }

        /// <summary>Gesammelte Kälte in Sekunden; ab der Schwelle der Waffe friert die Figur ein.</summary>
        public float ChillStack { get; internal set; }

        /// <summary>Tempofaktor von Slowed; 1 ohne.</summary>
        public float SlowFactor => Strength(StatusKind.Slowed);

        /// <summary>Restliche Sekunden, in denen ein Boss gegen Betäubung immun ist.</summary>
        public float StunImmunityLeft { get; internal set; }

        /// <summary>Restliche Sekunden des Zuckens nach einem Treffer: Die Figur hält kurz inne, ohne die Ansage zu verlieren.</summary>
        public float FlinchLeft { get; internal set; }

        /// <summary>Restliche Sekunden, bis die Figur wieder zucken darf.</summary>
        public float FlinchGapLeft { get; internal set; }

        /// <summary>Restzeit eines Zustands in Sekunden; 0 heißt: hat sie nicht.</summary>
        public float Left(StatusKind kind)
        {
            return left[(int)kind];
        }

        public bool Has(StatusKind kind)
        {
            return left[(int)kind] > 0f;
        }

        /// <summary>Stärke eines Zustands, meist ein Faktor; ohne ihn der Ruhewert aus StatusTable.</summary>
        public float Strength(StatusKind kind)
        {
            return strength[(int)kind];
        }

        /// <summary>Kann gerade nichts tun: Ein Zustand mit HoldMode (betäubt, eingefroren, schlafend) hält sie fest.</summary>
        public bool IsDisabled
        {
            get
            {
                for (int i = 0; i < StatusTable.All.Count; i++)
                {
                    StatusEntry entry = StatusTable.All[i];
                    if (entry.HoldMode.HasValue && Has(entry.Kind))
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        internal void Set(StatusKind kind, float seconds)
        {
            left[(int)kind] = seconds;
        }

        internal void SetStrength(StatusKind kind, float value)
        {
            strength[(int)kind] = value;
        }
    }
}
