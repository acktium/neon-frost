using NeonFrost.Core.Api;
using NeonFrost.Core.Math;

namespace NeonFrost.Core.Model
{
    /// <summary>
    /// Hält die Eingabe eines Bruders in diesem Schritt und die Puffer: Wer etwas zu früh drückt, bekommt es, sobald es geht.
    /// Jeder Puffer ist eine Restzeit in Sekunden; wer die Handlung ausführt, setzt ihn auf 0.
    /// </summary>
    public sealed class PlayerInputState
    {
        /// <summary>Eingabe dieses Schritts, unverändert.</summary>
        public PlayerCommand Command { get; internal set; }

        /// <summary>Punkt in Weltpixeln, auf den gezielt wird: Mauspunkt, anvisierter Gegner oder ein Punkt voraus.</summary>
        public Vec2 AimPoint { get; internal set; }

        /// <summary>Kennung des Gegners, auf den die Zielhilfe gerade zieht; 0 ohne Zielhilfe.</summary>
        public int AimTargetId { get; internal set; }

        // Ohne ihn summierte sich das Schwanken im Stand auf, statt hin und her zu gehen.
        /// <summary>Ausschlag durch Glühwein, der gerade in der Blickrichtung steckt, im Bogenmaß.</summary>
        public float AimSway { get; internal set; }

        public float FireBuffer { get; internal set; }
        public float MeleeBuffer { get; internal set; }
        public float RollBuffer { get; internal set; }
        public float AbilityBuffer { get; internal set; }
        public float ItemBuffer { get; internal set; }
        public float SwitchBuffer { get; internal set; }
        public float InteractBuffer { get; internal set; }

        /// <summary>Gepufferte Schritte der Itemauswahl; positiv heißt weiter, negativ zurück.</summary>
        public int ItemSteps { get; internal set; }

        public bool IsHeld(Buttons button)
        {
            return (Command.Held & button) != 0;
        }

        public bool IsPressed(Buttons button)
        {
            return (Command.Pressed & button) != 0;
        }
    }
}
