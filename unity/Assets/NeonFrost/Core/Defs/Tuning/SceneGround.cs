using NeonFrost.Core.Content;

namespace NeonFrost.Core.Defs.Tuning
{
    /// <summary>Hält die Werte für alles, was auf den Boden gemalt ist: Neonbahnen, Hauptweg, Vorplätze, Tanzfläche, Spuren.</summary>
    public sealed class SceneGround
    {
        internal SceneGround(FieldReader r)
        {
            SnowTone = r.Float("snowTone", 0.2f, 1f, "Helligkeit liegender Schneefelder; 1 blendet unter Laternen");
            LaneAlpha = r.Float("laneAlpha", 0f, 1f, "Deckkraft der Neonbahnen um die Häuser");
            LaneGlow = r.Float("laneGlow", 0f, 1f, "so stark leuchten sie auch im Dunkeln");
            WayAlpha = r.Float("wayAlpha", 0f, 1f, "Deckkraft des Hauptwegs vom Start über das Wahrzeichen zum Aufzug");
            WayDashAlpha = r.Float("wayDashAlpha", 0f, 1f, "Deckkraft der hellen Striche auf dem Hauptweg");
            PorchAlpha = r.Float("porchAlpha", 0f, 1f, "Deckkraft der Vorplätze vor Außentüren");
            PorchGlow = r.Float("porchGlow", 0f, 1f, "so stark leuchten sie auch im Dunkeln");
            LandmarkPx = r.Float("landmarkPx", 0f, 1000f, "Durchmesser des Bodenbilds am Wahrzeichen");
            LandmarkAlpha = r.Float("landmarkAlpha", 0f, 1f, "Deckkraft dieses Bodenbilds");
            IslandCellPx = r.Float("islandCellPx", 200f, 4000f, "Abstand der großen Lichtinseln auf den Straßen");
            IslandStrength = r.Float("islandStrength", 0f, 1f, "Helligkeit einer Lichtinsel auf trockenem Boden");
            IslandWetGain = r.Float("islandWetGain", 0f, 1f, "Zuschlag auf nassem Boden");
            DanceStrength = r.Float("danceStrength", 0f, 1f, "Helligkeit der Felder einer Tanzfläche");
            DanceBeatsPerSecond = r.Float("danceBeatsPerSecond", 0f, 5f, "so oft wechseln die Felder ihre Farbe");
            DanceRingStrength = r.Float("danceRingStrength", 0f, 1f, "Helligkeit der Lichtringe darauf");
            TrackSeconds = r.Float("trackSeconds", 1f, 300f, "so lange bleiben Fußspuren im Schnee zu sehen");
            TrackAlpha = r.Float("trackAlpha", 0f, 1f, "Deckkraft einer Spur in tiefem Schnee");
            TrackAlphaStreet = r.Float("trackAlphaStreet", 0f, 1f, "Deckkraft auf Straße und Gehweg im Freien");
            ForecourtDistrict = r.Int("forecourtDistrict", 1, 5,
                "Viertel, dessen Kacheln unter freiem Himmel liegen, wenn eine Karte sonst überdacht ist; gezählt ab 1");
        }

        public float SnowTone { get; }
        public float LaneAlpha { get; }
        public float LaneGlow { get; }
        public float WayAlpha { get; }
        public float WayDashAlpha { get; }
        public float PorchAlpha { get; }
        public float PorchGlow { get; }
        public float LandmarkPx { get; }
        public float LandmarkAlpha { get; }
        public float IslandCellPx { get; }
        public float IslandStrength { get; }
        public float IslandWetGain { get; }
        public float DanceStrength { get; }
        public float DanceBeatsPerSecond { get; }
        public float DanceRingStrength { get; }
        public float TrackSeconds { get; }
        public float TrackAlpha { get; }
        public float TrackAlphaStreet { get; }
        public int ForecourtDistrict { get; }
    }

    /// <summary>Hält die Stärke der Lichter in der Welt.</summary>
    public sealed class SceneLamps
    {
        internal SceneLamps(FieldReader r)
        {
            AmbientFactor = r.Float("ambientFactor", 0f, 3f, "Faktor auf das Umgebungslicht aller Ebenen");
            LampFactor = r.Float("lampFactor", 0f, 5f, "Faktor auf die Helligkeit fester Lampen");
            ReachFactor = r.Float("reachFactor", 0.1f, 3f, "Faktor auf ihre Reichweite");
            BrotherLightPx = r.Float("brotherLightPx", 0f, 1000f, "Reichweite des Lichts um jeden Bruder");
            BrotherLight = r.Float("brotherLight", 0f, 5f, "seine Helligkeit");
        }

        public float AmbientFactor { get; }
        public float LampFactor { get; }
        public float ReachFactor { get; }
        public float BrotherLightPx { get; }
        public float BrotherLight { get; }
    }

    /// <summary>Hält die Werte für Leuchtschilder an Hauswänden.</summary>
    public sealed class SceneSigns
    {
        internal SceneSigns(FieldReader r)
        {
            MaxCount = r.Int("maxCount", 0, 50, "höchstens so viele Schilder je Ebene");
            MinWallTiles = r.Int("minWallTiles", 1, 50, "so viele Kacheln glatte Wand nebeneinander braucht ein Schild");
            Glow = r.Float("glow", 0f, 1f, "Leuchtkraft der Schrift");
            PoolStrength = r.Float("poolStrength", 0f, 1f, "Helligkeit des Lichtflecks vor dem Schild");
        }

        public int MaxCount { get; }
        public int MinWallTiles { get; }
        public float Glow { get; }
        public float PoolStrength { get; }
    }
}
