using System.Collections.Generic;
using NeonFrost.Core.Content;

namespace NeonFrost.Core.Defs.Tuning
{
    /// <summary>Hält, wie jede Jahreszeit aussieht: Ton des Lichts, Lichterketten, Boden am Lagerfeuer.</summary>
    public sealed class SceneSeason
    {
        private const int TintParts = 3;

        internal SceneSeason(FieldReader r)
        {
            Tint = r.FloatList("tint", 0f, 2f, TintParts, TintParts, "Faktor auf das Umgebungslicht als Rot, Grün, Blau");
            Warmth = r.Float("warmth", 0f, 1f, "so viel vom kühlen Ton des fertigen Bilds fällt weg");
            StringFactor = r.Float("stringFactor", 0f, 1f, "Faktor auf die Häufigkeit der Lichterketten");
            CampGround = r.Color("campGround", "Ton des verschneiten Bodens am Lagerfeuer");
            CampFlakes = r.Color("campFlakes", "Farbe dessen, was am Lagerfeuer durch die Luft fällt");
        }

        public IReadOnlyList<float> Tint { get; }
        public float Warmth { get; }
        public float StringFactor { get; }
        public ColorRgb CampGround { get; }
        public ColorRgb CampFlakes { get; }
    }

    /// <summary>Hält das Aussehen aller Jahreszeiten und das Treiben von Blüten und Blättern.</summary>
    public sealed class SceneSeasons
    {
        // In der Reihenfolge von Season.
        private readonly SceneSeason[] _all;

        internal SceneSeasons(FieldReader r)
        {
            LeafCellPx = r.Float("leafCellPx", 60f, 1000f,
                "Abstand der Blüten und Blätter in der Luft; kleiner heißt mehr Bilder je Ansicht");
            LeafPxPerSecond = r.Float("leafPxPerSecond", 0f, 300f, "so schnell treiben sie bei vollem Wind");
            LeafSwayPx = r.Float("leafSwayPx", 0f, 100f, "so weit schaukeln sie dabei auf und ab");
            _all = new[]
            {
                new SceneSeason(r.Object("winter", "Winter")), new SceneSeason(r.Object("spring", "Frühling")),
                new SceneSeason(r.Object("summer", "Sommer")), new SceneSeason(r.Object("autumn", "Herbst"))
            };
        }

        public float LeafCellPx { get; }
        public float LeafPxPerSecond { get; }
        public float LeafSwayPx { get; }

        public SceneSeason Of(Season season)
        {
            return _all[(int)season];
        }
    }
}
