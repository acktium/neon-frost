using NeonFrost.Core.Math;

namespace NeonFrost.Core.Model
{
    /// <summary>Hält den Aufzug, mit dem die Brüder die Ebene verlassen.</summary>
    public sealed class ElevatorState
    {
        /// <summary>Mitte in Weltpixeln.</summary>
        public Vec2 Pos { get; internal set; }

        /// <summary>Kennung des Aufzug-Props.</summary>
        public int PropId { get; internal set; }

        /// <summary>Hat Strom, weil kein Auftrag mehr offen ist.</summary>
        public bool IsOpen { get; internal set; }

        /// <summary>Sekunden, die alle stehenden Brüder schon ununterbrochen darin sind.</summary>
        public float HeldSeconds { get; internal set; }

        /// <summary>Restliche Sekunden, bis der Hinweis auf den liegenden Bruder wieder kommen darf.</summary>
        public float HintLeft { get; internal set; }
    }
}
