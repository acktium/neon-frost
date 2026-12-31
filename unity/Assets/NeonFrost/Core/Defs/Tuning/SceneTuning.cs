using NeonFrost.Core.Content;

namespace NeonFrost.Core.Defs.Tuning
{
    /// <summary>Hält, wie Licht, Wetter und Straßenleben aussehen; keine Spielregel liest sie. Datei: tuning/scene.json.</summary>
    public sealed class SceneTuning
    {
        internal SceneTuning(FieldReader r)
        {
            Power = new ScenePower(r.Object("power", "Licht vor und nach der Rückkehr des Stroms"));
            Flicker = new SceneFlicker(r.Object("flicker", "Flackern fester Lichter"));
            WetFloor = new SceneWetFloor(r.Object("wetFloor", "Lichtfleck und Spiegelung unter Lampen"));
            Sky = new SceneSky(r.Object("sky", "Nebel, Wolkenschatten und Böen im Bild"));
            Windows = new SceneWindows(r.Object("windows", "leuchtende Fenster"));
            Doors = new SceneDoors(r.Object("doors", "Türlichter"));
            Strings = new SceneStrings(r.Object("strings", "Lichterketten"));
            Smoke = new SceneSmoke(r.Object("smoke", "Glut und Dampf"));
            Ground = new SceneGround(r.Object("ground", "Neonbahnen, Hauptweg, Türvorplätze, Tanzfläche und Spuren am Boden"));
            Lamps = new SceneLamps(r.Object("lamps", "Stärke der Lichter in der Welt"));
            Roofs = new SceneRoofs(r.Object("roofs", "geschlossene Dächer"));
            TowerView = new SceneTowerView(r.Object("towerView", "Aussicht vom Balkon des Turms"));
            Seasons = new SceneSeasons(r.Object("seasons", "Aussehen der Jahreszeiten"));
            Signs = new SceneSigns(r.Object("signs", "Leuchtschilder an Hauswänden"));
        }

        public ScenePower Power { get; }
        public SceneFlicker Flicker { get; }
        public SceneWetFloor WetFloor { get; }
        public SceneTowerView TowerView { get; }
        public SceneSky Sky { get; }
        public SceneWindows Windows { get; }
        public SceneDoors Doors { get; }
        public SceneStrings Strings { get; }
        public SceneSmoke Smoke { get; }
        public SceneGround Ground { get; }
        public SceneLamps Lamps { get; }
        public SceneRoofs Roofs { get; }
        public SceneSigns Signs { get; }
        public SceneSeasons Seasons { get; }
    }

    /// <summary>Hält die Werte für Licht vor und nach der Rückkehr des Stroms.</summary>
    public sealed class ScenePower
    {
        internal ScenePower(FieldReader r)
        {
            DarkFactor = r.Float("darkFactor", 0f, 2f, "Faktor auf das Umgebungslicht, solange der Strom fehlt");
            LitFactor = r.Float("litFactor", 0f, 2f, "Faktor, sobald der Aufzug Strom hat");
            BlendSeconds = r.Float("blendSeconds", 0.05f, 20f, "Dauer des Übergangs");
            LampFactor = r.Float("lampFactor", 0f, 2f, "Faktor auf Straßenlampen ohne Strom");
            TreeFactor = r.Float("treeFactor", 0f, 2f, "Faktor auf den Weihnachtsbaum ohne Strom, solange ihn niemand benutzt hat");
            LampFlicker = r.Float("lampFlicker", 0f, 1f, "so weit springt jede fünfte Lampe ohne Strom kurz an");
        }

        public float DarkFactor { get; }
        public float LitFactor { get; }
        public float BlendSeconds { get; }
        public float LampFactor { get; }
        public float TreeFactor { get; }
        public float LampFlicker { get; }
    }

    /// <summary>Hält die Werte für Flackern fester Lichter.</summary>
    public sealed class SceneFlicker
    {
        internal SceneFlicker(FieldReader r)
        {
            FireBarrel = r.Float("fireBarrel", 0f, 1f, "Ausschlag der Feuertonne");
            NeonSign = r.Float("neonSign", 0f, 1f, "Rest eines Neonschilds, wenn es kurz aussetzt");
            FlashLightFactor = r.Float("flashLightFactor", 0f, 5f, "Faktor auf kurze Lichtblitze");
            FlashLightMax = r.Float("flashLightMax", 0f, 5f, "heller wird kein kurzer Lichtblitz");
        }

        public float FireBarrel { get; }
        public float NeonSign { get; }
        public float FlashLightFactor { get; }
        public float FlashLightMax { get; }
    }

    /// <summary>Hält die Werte für Lichtfleck und Spiegelung unter Lampen.</summary>
    public sealed class SceneWetFloor
    {
        internal SceneWetFloor(FieldReader r)
        {
            PoolStrength = r.Float("poolStrength", 0f, 1f, "Deckkraft des Lichtflecks");
            PoolFogGain = r.Float("poolFogGain", 0f, 2f, "Zuschlag im Nebel");
            PoolSunLoss = r.Float("poolSunLoss", 0f, 1f, "Abzug bei Sonne");
            StreakStrength = r.Float("streakStrength", 0f, 1f, "Deckkraft der Spiegelung");
            StreakDry = r.Float("streakDry", 0f, 2f, "Anteil auf trockenem Boden");
            StreakWetGain = r.Float("streakWetGain", 0f, 2f, "Zuschlag auf nassem Boden");
            StreakSunLoss = r.Float("streakSunLoss", 0f, 1f, "Abzug bei Sonne");
            FogWetness = r.Float("fogWetness", 0f, 1f, "so nass macht Nebel den Boden im Vergleich zu Regen");
            RainDarkening = r.Float("rainDarkening", 0f, 1f, "so viel dunkler wird die Welt im Regen");
            RainGrayness = r.Float("rainGrayness", 0f, 1f, "so viel Farbe verliert ihr Licht im Regen");
        }

        public float PoolStrength { get; }
        public float PoolFogGain { get; }
        public float PoolSunLoss { get; }
        public float StreakStrength { get; }
        public float StreakDry { get; }
        public float StreakWetGain { get; }
        public float StreakSunLoss { get; }
        public float FogWetness { get; }
        public float RainDarkening { get; }
        public float RainGrayness { get; }
    }

    /// <summary>Hält die Werte für die Stadt, die man vom Balkon des Turms sieht.</summary>
    public sealed class SceneTowerView
    {
        internal SceneTowerView(FieldReader r)
        {
            Tone = r.Float("tone", 0f, 1f, "Helligkeit der Stadt; dunkler tritt sie hinter das Spielfeld zurück");
            BackFollow = r.Float("backFollow", 0f, 1f, "so weit wandern ferne Häuser mit der Kamera, 1 heißt ganz");
            FrontFollow = r.Float("frontFollow", 0f, 1f, "so weit wandern nahe Häuser mit der Kamera");
            GlowPerStage = r.Float("glowPerStage", 0f, 1f, "Stärke des Feuerscheins, je Etage so viel mehr");
            GlowSeconds = r.Float("glowSeconds", 0.5f, 60f, "so lange dauert ein Auf und Ab des Feuerscheins");
        }

        public float Tone { get; }
        public float BackFollow { get; }
        public float FrontFollow { get; }
        public float GlowPerStage { get; }
        public float GlowSeconds { get; }
    }

    /// <summary>Hält die Werte für Nebel, Wolkenschatten und Böen im Bild.</summary>
    public sealed class SceneSky
    {
        internal SceneSky(FieldReader r)
        {
            GustDarkening = r.Float("gustDarkening", 0f, 1f, "so viel dunkler macht eine Böe");
            GustFog = r.Float("gustFog", 0f, 1f, "so dicht wird der Nebel in einer vollen Böe");
            BlizzardFromStorm = r.Float("blizzardFromStorm", 0f, 1f, "ab dieser Sturmstärke wird Schneefall als Schneesturm gezeichnet");
            FogMin = r.Float("fogMin", 0f, 1f, "Dichte der dünnsten Schwade");
            FogSpread = r.Float("fogSpread", 0f, 1f, "so viel dichter ist die dichteste");
            FogMax = r.Float("fogMax", 0f, 1f, "dichter wird keine Schwade");
            FogNearShare = r.Float("fogNearShare", 0f, 1f, "so viel vom Nebel bleibt direkt an den Brüdern");
            FogClearPx = r.Float("fogClearPx", 0f, 2000f, "ab diesem Abstand zu den Brüdern ist der Nebel ganz dicht");
            StormVeil = r.Float("stormVeil", 0f, 1f, "so viel Sicht nehmen die Schleier eines vollen Sturms");
            StormDrift = r.Float("stormDrift", 0f, 1f, "Stärke der Schneeverwehungen, die über den Boden jagen");
            RainVeil = r.Float("rainVeil", 0f, 1f, "so viel Dunst legt starker Regen über alles");
            RainSplash = r.Float("rainSplash", 0f, 2f, "Helligkeit der Ringe, wo Tropfen aufschlagen");
            WetShine = r.Float("wetShine", 0f, 1f, "so stark spiegelt nasser Boden das Licht der Lampen");
            CloudCellPx = r.Float("cloudCellPx", 50f, 2000f, "Abstand der Wolkenschatten");
            CloudDarkness = r.Float("cloudDarkness", 0f, 1f, "so dunkel ist der tiefste Wolkenschatten");
            DriftPxPerSecond = r.Float("driftPxPerSecond", 0f, 500f, "so schnell ziehen sie bei vollem Wind");
            CloudWidthPerCell = r.Float("cloudWidthPerCell", 0.1f, 5f, "Breite eines Wolkenschattens je Abstand");
            CloudHeightPerCell = r.Float("cloudHeightPerCell", 0.1f, 5f, "Höhe eines Wolkenschattens je Abstand");
            JitterShare = r.Float("jitterShare", 0f, 0.5f,
                "so weit rückt jeder Fleck höchstens aus seinem Raster, als Anteil des Abstands");
        }

        public float GustDarkening { get; }
        public float GustFog { get; }
        public float BlizzardFromStorm { get; }
        public float FogMin { get; }
        public float FogSpread { get; }
        public float FogMax { get; }
        public float FogNearShare { get; }
        public float FogClearPx { get; }
        public float StormVeil { get; }
        public float StormDrift { get; }
        public float RainVeil { get; }
        public float RainSplash { get; }
        public float WetShine { get; }
        public float CloudCellPx { get; }
        public float CloudDarkness { get; }
        public float DriftPxPerSecond { get; }
        public float CloudWidthPerCell { get; }
        public float CloudHeightPerCell { get; }
        public float JitterShare { get; }
    }

    /// <summary>Hält die Werte für leuchtende Fenster.</summary>
    public sealed class SceneWindows
    {
        internal SceneWindows(FieldReader r)
        {
            LitPercentDark = r.Float("litPercentDark", 0f, 100f, "so viele von hundert Fensterpaaren leuchten ohne Strom");
            LitPercentPowered = r.Float("litPercentPowered", 0f, 100f, "und so viele mit Strom");
            PaneDark = r.Float("paneDark", 0f, 1f, "Leuchten der Scheibe ohne Strom");
            PanePowered = r.Float("panePowered", 0f, 1f, "und mit Strom");
            PatchDark = r.Float("patchDark", 0f, 1f, "Lichtfleck davor ohne Strom");
            PatchPowered = r.Float("patchPowered", 0f, 1f, "und mit Strom");
        }

        public float LitPercentDark { get; }
        public float LitPercentPowered { get; }
        public float PaneDark { get; }
        public float PanePowered { get; }
        public float PatchDark { get; }
        public float PatchPowered { get; }
    }
}
