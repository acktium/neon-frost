using System;

namespace NeonFrost.Presentation.Menu.Screens
{
    /// <summary>
    /// Macht aus einem Klassenwert die Länge eines Balkens: Der beste Wert aller Klassen füllt ihn ganz, der schlechteste ein
    /// Drittel. Vom Nullpunkt an gemessen sähen alle Klassen fast gleich aus.
    /// </summary>
    internal sealed class ClassScale
    {
        private const float Shortest = 0.35f;

        private float _lowest = float.MaxValue;
        private float _highest = float.MinValue;

        public void Include(float value)
        {
            _lowest = Math.Min(_lowest, value);
            _highest = Math.Max(_highest, value);
        }

        public float ShareOf(float value)
        {
            return _highest > _lowest ? Shortest + (1f - Shortest) * (value - _lowest) / (_highest - _lowest) : 1f;
        }
    }
}
