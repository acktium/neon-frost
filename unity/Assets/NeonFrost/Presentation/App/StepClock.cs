using NeonFrost.Core.Api;
using NeonFrost.Core.Math;

namespace NeonFrost.Presentation.App
{
    /// <summary>Verteilt echte Zeit auf feste Kernschritte. Hängt der Rechner, läuft das Spiel langsamer statt zu springen.</summary>
    public sealed class StepClock
    {
        /// <summary>Höchstens so viele Schritte je Bild; der Rest der Zeit verfällt.</summary>
        public const int MaxStepsPerFrame = 4;

        private double _waiting;

        /// <summary>Wie weit das Bild zwischen vorletztem (0) und letztem Schritt (1) steht.</summary>
        public float Alpha => MathUtil.Clamp01((float)(_waiting * Sim.TickRate));

        /// <summary>Nimmt die Zeit eines Bildes und sagt, wie viele Schritte jetzt fällig sind.</summary>
        public int Advance(float realDeltaSeconds)
        {
            const double step = 1.0 / Sim.TickRate;

            // Ein Hauch Nachsicht, damit 60 Bilder je Sekunde nicht mal keinen, mal zwei Schritte bekommen.
            const double tolerance = 1e-6;
            _waiting += System.Math.Max(0f, realDeltaSeconds);
            int steps = (int)((_waiting + tolerance) / step);
            if (steps > MaxStepsPerFrame)
            {
                _waiting = 0.0;
                return MaxStepsPerFrame;
            }

            _waiting = System.Math.Max(0.0, _waiting - steps * step);
            return steps;
        }

        public void Reset()
        {
            _waiting = 0.0;
        }
    }
}
