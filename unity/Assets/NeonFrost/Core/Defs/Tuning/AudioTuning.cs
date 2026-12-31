// Mischwerte des Tons brauchen ein eigenes Thema in tuning/ (audio.json).
using System.Collections.Generic;
using NeonFrost.Core.Content;

namespace NeonFrost.Core.Defs.Tuning
{
    /// <summary>Beschreibt einen Klang aus der Ferne: welcher, wie oft und wie laut.</summary>
    public sealed class FarSoundDef
    {
        internal FarSoundDef(FieldReader r)
        {
            Sound = r.Key("sound", ContentKinds.Sounds, "Klang aus der Ferne");
            Weight = r.Int("weight", 1, 20, "Gewicht bei der Auswahl");
            Gain = r.Float("gain", 0f, 1f, "Pegel, nicht mit der Lautstärke des Klangs malgenommen");
        }

        public string Sound { get; }
        public int Weight { get; }
        public float Gain { get; }
    }

    /// <summary>Hält die Fernklänge eines Viertels, vor und nach der Rückkehr des Stroms.</summary>
    public sealed class FarSoundSet
    {
        internal FarSoundSet(FieldReader r)
        {
            District = r.Enum<District>("district", "Viertel");
            Dark = Read(r, "dark", "Klänge, solange der Aufzug keinen Strom hat");
            Hope = Read(r, "hope", "Klänge, sobald der Strom wieder da ist");
        }

        public District District { get; }
        public IReadOnlyList<FarSoundDef> Dark { get; }
        public IReadOnlyList<FarSoundDef> Hope { get; }

        private static IReadOnlyList<FarSoundDef> Read(FieldReader r, string name, string description)
        {
            var sounds = new List<FarSoundDef>();
            foreach (FieldReader entry in r.ObjectList(name, 2, 12, description))
            {
                sounds.Add(new FarSoundDef(entry));
            }

            return sounds;
        }
    }

    /// <summary>Hält die Mischwerte des Tons: Entfernung, Wände, Stimmen, Zurücktreten, Umgebung. Datei: tuning/audio.json.</summary>
    public sealed class AudioTuning
    {
        internal AudioTuning(FieldReader r)
        {
            MaxVoices = r.Int("maxVoices", 4, 64, "höchstens so viele einmalige Klänge zugleich");
            MinAudibleGain = r.Float("minAudibleGain", 0f, 0.1f, "leisere Klänge entfallen ganz");
            EffectFactor = r.Float("effectFactor", 0f, 1f, "Pegelfaktor auf alle einmaligen Klänge");
            AmbienceFactor = r.Float("ambienceFactor", 0f, 1f, "Pegelfaktor auf alle Umgebungsschleifen");
            GridPx = r.Float("gridPx", 8f, 500f, "Klänge derselben Art gelten in diesem Raster als derselbe Ort");
            ImpactGapSeconds = r.Float("impactGapSeconds", 0f, 1f, "Mindestabstand aller Einschläge zusammen");
            BigExplosionPx = r.Float("bigExplosionPx", 1f, 1000f, "ab diesem Radius klingt eine Explosion groß");
            ImpactFactor = r.Float("impactFactor", 0f, 1f, "Pegelfaktor für Einschläge in Stein und Holz");
            IndoorStepFactor = r.Float("indoorStepFactor", 0f, 1f, "Pegelfaktor für Schritte drinnen");
            NpcStepFactor = r.Float("npcStepFactor", 0f, 1f, "Pegelfaktor für Schritte anderer Figuren");
            Steps = new AudioStepTuning(r.Object("steps", "welcher Schritt auf welchem Boden klingt"));
            MetalKinds = r.TextList("metalKinds", 0, 60, "Kacheln und Props, die beim Einschlag metallisch klingen");
            NearFraction = r.Float("nearFraction", 0.01f, 1f, "Anteil der Hörweite, bei dem der halbe Pegel erreicht ist");
            NearPower = r.Float("nearPower", 0.5f, 4f, "Steilheit des Abfalls mit der Entfernung");
            EdgeFraction = r.Float("edgeFraction", 0f, 0.99f, "ab diesem Anteil der Hörweite blendet der Klang aus");
            EdgePower = r.Float("edgePower", 0.1f, 4f, "Steilheit dieses Ausblendens");
            MaxWalls = r.Int("maxWalls", 1, 20, "höchstens gezählte Wände");
            MaxWindows = r.Int("maxWindows", 1, 20, "höchstens gezählte Fenster");
            WindowKeep = r.Float("windowKeep", 0f, 1f, "Pegelanteil, der je Fenster bleibt");
            RoomKeep = r.Float("roomKeep", 0f, 1f, "Pegelanteil, der bleibt, wenn nur einer drinnen ist");
            WallMuffle = r.Float("wallMuffle", 0f, 1f, "Dumpfheit je Wand");
            WindowMuffle = r.Float("windowMuffle", 0f, 1f, "Dumpfheit je Fenster");
            RoomMuffle = r.Float("roomMuffle", 0f, 1f, "Dumpfheit, wenn nur einer drinnen ist");
            PanMax = r.Float("panMax", 0f, 1f, "stärkstes Panorama naher Klänge");
            PanHalfPx = r.Float("panHalfPx", 1f, 2000f, "seitlicher Abstand für das halbe Panorama");
            PanDepthPx = r.Float("panDepthPx", 1f, 5000f, "senkrechter Abstand, der das Panorama halbiert");
            PanMuffleLoss = r.Float("panMuffleLoss", 0f, 1f, "so viel Panorama nimmt volle Dumpfheit");
            FarPanMax = r.Float("farPanMax", 0f, 1f, "stärkstes Panorama von Pflichtklängen außerhalb der Hörweite");
            FarPanHalfPx = r.Float("farPanHalfPx", 1f, 2000f, "seitlicher Abstand für dessen halbes Panorama");
            DuckCombat = r.Float("duckCombat", 0f, 1f, "Pegelfaktor des Wetters im Kampf");
            DuckBoss = r.Float("duckBoss", 0f, 1f, "Pegelfaktor des Wetters im Bosskampf");
            DuckEmitterKeep = r.Float("duckEmitterKeep", 0f, 1f, "Anteil, den Feuer und Neon im Kampf sicher behalten");
            DuckBedKeep = r.Float("duckBedKeep", 0f, 1f, "Anteil, den das Bett des Viertels im Kampf sicher behält");
            InsideSeconds = r.Float("insideSeconds", 0.01f, 5f, "Zeitkonstante beim Wechsel zwischen drinnen und draußen");
            BedInsideLoss = r.Float("bedInsideLoss", 0f, 1f, "so viel leiser ist das Bett des Viertels drinnen");
            WindInsideLoss = r.Float("windInsideLoss", 0f, 1f, "so viel leiser ist Wind drinnen");
            RainInsideLoss = r.Float("rainInsideLoss", 0f, 1f, "so viel leiser ist Regen drinnen");
            StormInsideLoss = r.Float("stormInsideLoss", 0f, 1f, "so viel leiser ist Schneesturm drinnen");
            WindBase = r.Float("windBase", 0f, 1f, "Windanteil, der immer zu hören ist");
            WindPerWind = r.Float("windPerWind", 0f, 1f, "Windanteil je Windstärke");
            WindPerSnow = r.Float("windPerSnow", 0f, 1f, "Windanteil je Schneestärke");
            EmitterPower = r.Float("emitterPower", 0.5f, 4f, "Steilheit, mit der Feuer und Neon leiser werden");
            EmitterSumMax = r.Float("emitterSumMax", 0.5f, 3f, "viele Quellen zusammen höchstens so laut");
            EmitterPanPx = r.Float("emitterPanPx", 1f, 2000f, "seitlicher Abstand für volles Panorama von Feuer und Neon");
            FarFirstMinSeconds = r.Float("farFirstMinSeconds", 0f, 120f, "frühester erster Fernklang");
            FarFirstMaxSeconds = r.Float("farFirstMaxSeconds", 0f, 120f, "spätester erster Fernklang");
            FarMinSeconds = r.Float("farMinSeconds", 1f, 300f, "kürzester Abstand zweier Fernklänge");
            FarMaxSeconds = r.Float("farMaxSeconds", 1f, 300f, "längster Abstand zweier Fernklänge");
            var far = new List<FarSoundSet>();
            foreach (FieldReader entry in r.ObjectList("farSounds", 1, 10, "Fernklänge je Viertel"))
            {
                far.Add(new FarSoundSet(entry));
            }

            FarSounds = far;
            Events = new AudioEventTuning(r.Object("events", "Klänge einzelner Ereignisse"));
            Ambience = new AudioAmbienceTuning(r.Object("ambience", "Umgebung: Wetter, Ferne, Hoffnungsmoment"));
        }

        public int MaxVoices { get; }
        public float MinAudibleGain { get; }
        public float EffectFactor { get; }
        public float AmbienceFactor { get; }
        public float GridPx { get; }
        public float ImpactGapSeconds { get; }
        public float BigExplosionPx { get; }
        public float ImpactFactor { get; }
        public float IndoorStepFactor { get; }
        public float NpcStepFactor { get; }
        public AudioStepTuning Steps { get; }
        public IReadOnlyList<string> MetalKinds { get; }
        public float NearFraction { get; }
        public float NearPower { get; }
        public float EdgeFraction { get; }
        public float EdgePower { get; }
        public int MaxWalls { get; }
        public int MaxWindows { get; }
        public float WindowKeep { get; }
        public float RoomKeep { get; }
        public float WallMuffle { get; }
        public float WindowMuffle { get; }
        public float RoomMuffle { get; }
        public float PanMax { get; }
        public float PanHalfPx { get; }
        public float PanDepthPx { get; }
        public float PanMuffleLoss { get; }
        public float FarPanMax { get; }
        public float FarPanHalfPx { get; }
        public float DuckCombat { get; }
        public float DuckBoss { get; }
        public float DuckEmitterKeep { get; }
        public float DuckBedKeep { get; }
        public float InsideSeconds { get; }
        public float BedInsideLoss { get; }
        public float WindInsideLoss { get; }
        public float RainInsideLoss { get; }
        public float StormInsideLoss { get; }
        public float WindBase { get; }
        public float WindPerWind { get; }
        public float WindPerSnow { get; }
        public float EmitterPower { get; }
        public float EmitterSumMax { get; }
        public float EmitterPanPx { get; }
        public float FarFirstMinSeconds { get; }
        public float FarFirstMaxSeconds { get; }
        public float FarMinSeconds { get; }
        public float FarMaxSeconds { get; }
        public IReadOnlyList<FarSoundSet> FarSounds { get; }
        public AudioEventTuning Events { get; }
        public AudioAmbienceTuning Ambience { get; }
    }
}
