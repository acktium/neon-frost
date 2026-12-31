using NeonFrost.Core.Math;

namespace NeonFrost.Core.Model
{
    /// <summary>Nennt den Takt eines Bosses. Die Reihenfolge ist fest: annähern, ansagen, ausführen, erholen.</summary>
    public enum BossStep
    {
        /// <summary>Wartet, bis ein Bruder nah genug ist oder Schaden kommt.</summary>
        Asleep,
        Approach,
        Announce,
        Execute,

        /// <summary>Steht still und ist angreifbar.</summary>
        Recover
    }

    /// <summary>Hält den Ablauf eines Bosskampfs. Die Bossangriffe selbst sind unveränderlich und merken sich alles hier.</summary>
    public sealed class BossState
    {
        public BossStep Step { get; internal set; }

        /// <summary>Restliche Sekunden des Takts.</summary>
        public float StepLeft { get; internal set; }

        /// <summary>Sekunden seit Beginn des Takts.</summary>
        public float StepSeconds { get; internal set; }

        /// <summary>Platz der gültigen Phase in BossDef.Phases.</summary>
        public int Phase { get; internal set; }

        /// <summary>Platz des gewählten Angriffs in der Phase; -1 ohne, einer hinter dem letzten: die Antwort auf eine Rolle.</summary>
        public int Attack { get; internal set; } = -1;

        /// <summary>Typname des letzten Angriffs; derselbe kommt nur nacheinander, wenn der Inhalt es erlaubt (mayRepeat).</summary>
        public string LastAttack { get; internal set; } = "";

        /// <summary>Zahl der schon ausgelösten Beschwörungen in BossDef.Summons.</summary>
        public int SummonsDone { get; internal set; }

        /// <summary>Freier Zähler des laufenden Angriffs: verschossene Kugeln, gelegte Ringe.</summary>
        public int AttackCounter { get; internal set; }

        /// <summary>Freie Uhr des laufenden Angriffs in Sekunden.</summary>
        public float AttackTimer { get; internal set; }

        /// <summary>Eingerastete Richtung des laufenden Angriffs, Länge 1.</summary>
        public Vec2 AttackDirection { get; internal set; }

        /// <summary>Wahr, sobald ein Bruder in ihn hineingerollt ist; er antwortet, sobald er nichts anderes tut.</summary>
        public bool IsAnswerDue { get; internal set; }

        /// <summary>Je Bruder die Sekunden, bis Berührung wieder schadet; Platz ist BrotherId.</summary>
        internal float[] TouchPauseLeft { get; } = new float[2];

        /// <summary>Wahr, sobald der Kampf begonnen hat; steuert Musik, Kamera und Leiste.</summary>
        public bool IsAwake => Step != BossStep.Asleep;
    }
}
