using System.Collections.Generic;
using NeonFrost.Core.Content;

namespace NeonFrost.Core.Defs.Tuning
{
    /// <summary>Hält Pegelfaktoren und Mindestabstände einzelner Ereignisklänge. Block events in tuning/audio.json.</summary>
    public sealed class AudioEventTuning
    {
        internal AudioEventTuning(FieldReader r)
        {
            RollFactor = r.Float("rollFactor", 0f, 2f, "Faktor auf ability_dash bei jeder Rolle");
            ChillFactor = r.Float("chillFactor", 0f, 2f, "Faktor auf freeze, wenn Eis jemanden neu verlangsamt");
            TakedownFactor = r.Float("takedownFactor", 0f, 2f, "Faktor auf melee_hit beim stillen Niederschlag");
            SecretRoomFactor = r.Float("secretRoomFactor", 0f, 2f, "Faktor auf jingle beim Fund des Geheimraums");
            WantedSirenFactor = r.Float("wantedSirenFactor", 0f, 2f, "Faktor auf siren_far bei einem neuen Fahndungsstern");
            PropBreakSound = r.Key("propBreakSound", ContentKinds.Sounds, "Klang für Props ohne eigenen breakSound");
            PropBreakFactor = r.Float("propBreakFactor", 0f, 2f, "Faktor auf dessen Lautstärke");
            HitGapSeconds = r.Float("hitGapSeconds", 0f, 1f, "Mindestabstand der Treffertöne eines Bruders");
            HitRapidFactor = r.Float("hitRapidFactor", 0f, 2f, "Faktor auf den Trefferton bei Dauerfeuer");
            HitRapidGapSeconds = r.Float("hitRapidGapSeconds", 0f, 1f, "Mindestabstand der Treffertöne bei Dauerfeuer");
            HitNpcFactor = r.Float("hitNpcFactor", 0f, 2f, "Faktor auf den Trefferton, wenn andere Figuren einander treffen");
            HitNpcGapSeconds = r.Float("hitNpcGapSeconds", 0f, 1f, "Mindestabstand dieser Treffertöne");
            HoldTickSeconds = r.Float("holdTickSeconds", 0.1f, 5f, "Abstand der Ticks, solange ein Bruder an einem Ding arbeitet");
            GustDistancePx = r.Float("gustDistancePx", 0f, 2000f, "so weit neben einem Bruder setzt eine Böe ein");
            CombatLingerSeconds = r.Float("combatLingerSeconds", 0f, 30f, "so lange klingt die Kampfstimmung nach");
        }

        public float RollFactor { get; }
        public float ChillFactor { get; }
        public float TakedownFactor { get; }
        public float SecretRoomFactor { get; }
        public float WantedSirenFactor { get; }
        public string PropBreakSound { get; }
        public float PropBreakFactor { get; }
        public float HitGapSeconds { get; }
        public float HitRapidFactor { get; }
        public float HitRapidGapSeconds { get; }
        public float HitNpcFactor { get; }
        public float HitNpcGapSeconds { get; }
        public float HoldTickSeconds { get; }
        public float GustDistancePx { get; }
        public float CombatLingerSeconds { get; }
    }

    /// <summary>Beschreibt den Schritt auf bestimmten Kacheln.</summary>
    public sealed class StepGroundDef
    {
        internal StepGroundDef(FieldReader r)
        {
            Tiles = r.TextList("tiles", 1, 20, "Kacheln aus tuning/tiles.json");
            Sound = r.KeyOr("sound", ContentKinds.Sounds, "", "Schritt auf diesen Kacheln; ohne Angabe wie auf gewöhnlichem Boden");
            WinterSound = r.KeyOr("winterSound", ContentKinds.Sounds, "", "Schritt im Winter; ohne Angabe gilt sound");
        }

        public IReadOnlyList<string> Tiles { get; }
        public string Sound { get; }
        public string WinterSound { get; }
    }

    /// <summary>
    /// Hält die Wahl des Schrittklangs. Kacheln im Freien, die unter einem Dach liegen, klingen wie drinnen. Block steps in
    /// tuning/audio.json.
    /// </summary>
    public sealed class AudioStepTuning
    {
        internal AudioStepTuning(FieldReader r)
        {
            IndoorSound = r.Key("indoorSound", ContentKinds.Sounds, "Schritt drinnen auf gewöhnlichem Boden");
            OutdoorSound = r.Key("outdoorSound", ContentKinds.Sounds, "Schritt im Freien auf trockenem Boden");
            WetSound = r.Key("wetSound", ContentKinds.Sounds, "Schritt im Freien bei Regen");
            WetFromRain = r.Float("wetFromRain", 0f, 1f, "ab dieser Regenstärke klingt der Boden nass");
            SneakFactor = r.Float("sneakFactor", 0f, 1f, "Pegelfaktor beim Schleichen");
            var grounds = new List<StepGroundDef>();
            foreach (FieldReader entry in r.ObjectList("grounds", 0, 20, "Böden mit eigenem Schritt; sie gehen dem Regen vor"))
            {
                grounds.Add(new StepGroundDef(entry));
            }

            Grounds = grounds;
        }

        public string IndoorSound { get; }
        public string OutdoorSound { get; }
        public string WetSound { get; }
        public float WetFromRain { get; }
        public float SneakFactor { get; }
        public IReadOnlyList<StepGroundDef> Grounds { get; }
    }

    /// <summary>Beschreibt einen Klang, der nach der Rückkehr des Stroms einmal verzögert erklingt.</summary>
    public sealed class HopeSoundDef
    {
        internal HopeSoundDef(FieldReader r)
        {
            Sound = r.Key("sound", ContentKinds.Sounds, "Klang des Hoffnungsmoments");
            DelaySeconds = r.Float("delaySeconds", 0f, 30f, "Verzögerung ab der Rückkehr des Stroms");
            Gain = r.Float("gain", 0f, 1f, "Pegel, nicht mit der Lautstärke des Klangs malgenommen");
            Pan = r.Float("pan", 0f, 1f, "so weit links oder rechts höchstens");
        }

        public string Sound { get; }
        public float DelaySeconds { get; }
        public float Gain { get; }
        public float Pan { get; }
    }

    /// <summary>Hält Wetter, Ferne und Hoffnungsmoment der Umgebung. Block ambience in tuning/audio.json.</summary>
    public sealed class AudioAmbienceTuning
    {
        internal AudioAmbienceTuning(FieldReader r)
        {
            StormRainShare = r.Float("stormRainShare", 0f, 1f, "so viel zählt Sturm als Niederschlag");
            BedRainLoss = r.Float("bedRainLoss", 0f, 1f, "so viel leiser macht Niederschlag das Bett des Viertels");
            BedStormLoss = r.Float("bedStormLoss", 0f, 1f, "so viel leiser macht Sturm das Bett");
            BedWindLoss = r.Float("bedWindLoss", 0f, 1f, "so viel leiser macht Wind das Bett");
            BedSnowLoss = r.Float("bedSnowLoss", 0f, 1f, "so viel leiser macht Schnee das Bett");
            BedFogLoss = r.Float("bedFogLoss", 0f, 1f, "so viel leiser macht Nebel das Bett");
            BedWeatherMin = r.Float("bedWeatherMin", 0f, 1f, "leiser macht Wetter das Bett nie");
            BedHopeFactor = r.Float("bedHopeFactor", 0f, 1f, "Pegelfaktor des Betts, sobald der Strom wieder da ist");
            IndoorRainGain = r.Float("indoorRainGain", 0f, 1f, "so viel lauter macht Niederschlag den Innenraumton");
            IndoorFightFactor = r.Float("indoorFightFactor", 0f, 1f, "Pegelfaktor des Innenraumtons im Kampf");
            EmitterRainLoss = r.Float("emitterRainLoss", 0f, 1f, "so viel leiser macht Niederschlag Feuer, Neon und Maschinen");
            FireZoneReach = r.Float("fireZoneReach", 0f, 1f, "Anteil des Radius, ab dem eine Feuerfläche ganz nah klingt");
            GlidePerSecond = r.Float("glidePerSecond", 0.1f, 60f, "so schnell wandern Panorama und Dumpfheit der Schleifen je Sekunde");
            CampfireLevel = r.Float("campfireLevel", 0f, 1f, "Pegel des Feuers in der Rast");
            FarGainMin = r.Float("farGainMin", 0f, 1f, "leisester Zufallsfaktor eines Fernklangs; der lauteste ist 1");
            FarInsideLoss = r.Float("farInsideLoss", 0f, 1f, "so viel leiser sind Fernklänge drinnen");
            FarPan = r.Float("farPan", 0f, 1f, "so weit links oder rechts kommen Fernklänge höchstens");
            FarPanInsideLoss = r.Float("farPanInsideLoss", 0f, 1f, "so viel davon nimmt ein Dach");
            FarInsideMuffle = r.Float("farInsideMuffle", 0f, 1f, "Dumpfheit der Fernklänge drinnen");
            FarAfterFightSeconds = r.Float("farAfterFightSeconds", 0f, 120f, "so lange bleibt die Ferne nach einem Kampf mindestens still");
            HopeCalmSeconds = r.Float("hopeCalmSeconds", 0f, 120f, "so lange kommt nach der Rückkehr des Stroms kein Fernklang");
            var hope = new List<HopeSoundDef>();
            foreach (FieldReader entry in r.ObjectList("hopeSounds", 0, 10, "Klänge nach der Rückkehr des Stroms, einmal je Ebene"))
            {
                hope.Add(new HopeSoundDef(entry));
            }

            HopeSounds = hope;
        }

        public float StormRainShare { get; }
        public float BedRainLoss { get; }
        public float BedStormLoss { get; }
        public float BedWindLoss { get; }
        public float BedSnowLoss { get; }
        public float BedFogLoss { get; }
        public float BedWeatherMin { get; }
        public float BedHopeFactor { get; }
        public float IndoorRainGain { get; }
        public float IndoorFightFactor { get; }
        public float EmitterRainLoss { get; }
        public float FireZoneReach { get; }
        public float GlidePerSecond { get; }
        public float CampfireLevel { get; }
        public float FarGainMin { get; }
        public float FarInsideLoss { get; }
        public float FarPan { get; }
        public float FarPanInsideLoss { get; }
        public float FarInsideMuffle { get; }
        public float FarAfterFightSeconds { get; }
        public float HopeCalmSeconds { get; }
        public IReadOnlyList<HopeSoundDef> HopeSounds { get; }
    }
}
