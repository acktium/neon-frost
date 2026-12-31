using NeonFrost.Core.Math;

namespace NeonFrost.Core.Model
{
    /// <summary>Hält Rolle, Schleichen und Schritte eines Bruders.</summary>
    public sealed class PlayerMotionState
    {
        /// <summary>Feste Richtung der laufenden Rolle oder des Sprungs, Länge 1.</summary>
        public Vec2 RollDirection { get; internal set; }

        /// <summary>Sekunden, bis die nächste Rolle erlaubt ist; zählt ab Rollenbeginn.</summary>
        public float RollCooldown { get; internal set; }

        /// <summary>Volle Länge der laufenden Rollen-Abklingzeit in Sekunden, für die Anzeige.</summary>
        public float RollCooldownTotal { get; internal set; }

        /// <summary>Sekunden, in denen ein Nahkampf noch als Sprunghieb zählt; zählt ab Rollenbeginn.</summary>
        public float LeapWindow { get; internal set; }

        public bool IsSneaking { get; internal set; }

        /// <summary>Gelaufene Pixel seit dem letzten hörbaren Schritt.</summary>
        public float StepDistance { get; internal set; }

        /// <summary>Kennung des Gegners, der gerade niedergeschlagen wird; 0 sonst.</summary>
        public int TakedownTargetId { get; internal set; }

        /// <summary>
        /// Kennung des Gegners im Griff. Anders als TakedownTargetId bleibt sie bis zum Aufräumen stehen, wenn der Griff durch
        /// Rolle, Treffer oder Betäubung abbricht.
        /// </summary>
        public int GripVictimId { get; internal set; }

        /// <summary>Sekunden, bis wieder eine Flasche zum Ablenken bereit ist.</summary>
        public float DistractCooldown { get; internal set; }

        /// <summary>Tempofaktor durch Aufladen oder Anlaufen der Waffe in diesem Schritt; 1 ohne.</summary>
        public float WeaponSpeedFactor { get; internal set; } = 1f;

        /// <summary>Restliche Sekunden, in denen ein Schuss oder Schlag den Bruder hinter seiner Deckung verrät.</summary>
        public float CoverRevealLeft { get; internal set; }

        /// <summary>Wie dunkel gelöschte Lampen es um ihn machen: 0 wie immer, 1 ganz dunkel (LampService).</summary>
        public float Darkness { get; internal set; }
    }
}
