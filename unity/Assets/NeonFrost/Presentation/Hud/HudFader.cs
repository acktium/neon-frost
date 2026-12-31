using NeonFrost.Core.Math;

namespace NeonFrost.Presentation.Hud
{
    /// <summary>Blendet eine Anzeige ruhig ab, solange etwas Wichtiges darunter liegt, und danach wieder auf.</summary>
    public sealed class HudFader
    {
        private const float FadePerSecond = 4f;

        /// <summary>Deckkraft der Anzeige, von HudStyle.CoveredAlpha bis 1.</summary>
        public float Alpha { get; private set; } = 1f;

        public void Update(bool isCovered, float deltaSeconds)
        {
            Alpha = MathUtil.Approach(Alpha, isCovered ? HudStyle.CoveredAlpha : 1f, FadePerSecond * deltaSeconds);
        }

        /// <summary>Neue Ebene: sofort im richtigen Zustand, ohne Überblendung.</summary>
        public void Snap(bool isCovered)
        {
            Alpha = isCovered ? HudStyle.CoveredAlpha : 1f;
        }
    }
}
