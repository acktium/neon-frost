using System.Collections.Generic;
using NeonFrost.Core.Content;

namespace NeonFrost.Core.Defs.Tuning
{
    /// <summary>Hält den Schadensfaktor jeder Schadensart gegen jede Körperart; in der Datei [Fleisch, Panzerung, Roboter].</summary>
    public sealed class DamageMatrix
    {
        private const int BodyCount = 3;
        private const float MaxFactor = 5f;

        private readonly IReadOnlyList<float>[] rows;

        internal DamageMatrix(FieldReader r)
        {
            var types = (DamageType[])System.Enum.GetValues(typeof(DamageType));
            rows = new IReadOnlyList<float>[types.Length];
            foreach (DamageType type in types)
            {
                rows[(int)type] = r.FloatList(FieldRange.LowerFirst(type.ToString()), 0f, MaxFactor, BodyCount, BodyCount,
                    "Faktor gegen Fleisch, Panzerung, Roboter");
            }
        }

        public float Factor(DamageType type, BodyKind body)
        {
            return rows[(int)type][(int)body];
        }
    }
}
