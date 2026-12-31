using System.Collections.Generic;
using NeonFrost.Core.Content;

namespace NeonFrost.Core.Defs.Tuning
{
    /// <summary>Beschreibt einen Wetterzustand: Aussehen, Dauer und was darauf folgen kann.</summary>
    public sealed class WeatherStateDef : Def
    {
        internal WeatherStateDef(string id, FieldReader r) : base(id)
        {
            Name = r.Text("name", "Name in der Meldung");
            Hint = r.TextOr("hint", "", "Hinweis auf die Wirkung");
            Snow = r.Float("snow", 0f, 1f, "Stärke des Schneefalls");
            Rain = r.Float("rain", 0f, 1f, "Stärke des Regens");
            Storm = r.Float("storm", 0f, 1f, "Stärke des Sturms");
            Fog = r.Float("fog", 0f, 1f, "Dichte des Nebels");
            Clouds = r.Float("clouds", 0f, 1f, "Dichte der Wolken");
            Sun = r.Float("sun", 0f, 1f, "Stärke der Sonne");
            Wind = r.Float("wind", 0f, 1f, "Stärke des Windes");
            LightFactor = r.Float("lightFactor", 0.1f, 3f, "Faktor auf das Umgebungslicht");
            MinSeconds = r.Float("minSeconds", 1f, 1000f, "kürzeste Dauer");
            MaxSeconds = r.Float("maxSeconds", 1f, 1000f, "längste Dauer");
            Leaves = r.FloatOr("leaves", 0f, 1f, 0f, "Blüten oder Blätter in der Luft; nur Bild");
            SightGain = r.FloatOr("sightGain", -0.5f, 1f, 0f, "so viel weiter sehen Gegner im Freien, als Anteil; negativ heißt kürzer");
            Next = r.TextList("next", 1, 10, "mögliche Folgen; doppelte Nennung heißt doppelt so wahrscheinlich");
        }

        public string Name { get; }
        public string Hint { get; }
        public float Snow { get; }
        public float Rain { get; }
        public float Storm { get; }
        public float Fog { get; }
        public float Clouds { get; }
        public float Sun { get; }
        public float Wind { get; }
        public float Leaves { get; }
        public float LightFactor { get; }
        public float SightGain { get; }
        public float MinSeconds { get; }
        public float MaxSeconds { get; }
        public IReadOnlyList<string> Next { get; }
    }

    /// <summary>Hält Wetterzustände, Böen und Blitze. Datei: tuning/weather.json.</summary>
    public sealed class WeatherTuning
    {
        // In der Reihenfolge von Season.
        private readonly string[] _starts;

        internal WeatherTuning(FieldReader r)
        {
            StartState = r.Text("startState", "Wetter beim Betreten einer Ebene im Winter");
            FieldReader starts = r.Object("seasonStarts", "Wetter beim Betreten einer Ebene in den übrigen Jahreszeiten");
            _starts = new[]
            {
                StartState, starts.Text("spring", "im Frühling"), starts.Text("summer", "im Sommer"), starts.Text("autumn", "im Herbst")
            };
            BlendSeconds = r.Float("blendSeconds", 0.1f, 60f, "Dauer der Überblendung zwischen zwei Wetterzuständen");
            SnowSlowdown = r.Float("snowSlowdown", 0f, 1f, "so viel Tempo nimmt voller Schneesturm, als Anteil");
            StormSightLoss = r.Float("stormSightLoss", 0f, 1f, "so viel Sicht nimmt voller Sturm den Gegnern, als Anteil");
            RainSightLoss = r.Float("rainSightLoss", 0f, 1f, "so viel Sicht nimmt voller Regen den Gegnern, als Anteil");
            FogSightLoss = r.Float("fogSightLoss", 0f, 1f, "so viel Sicht nimmt voller Nebel den Gegnern, als Anteil");
            RainNoiseLoss = r.Float("rainNoiseLoss", 0f, 0.5f, "so viel Hörweite nimmt voller Regen, als Anteil");
            StormNoiseLoss = r.Float("stormNoiseLoss", 0f, 0.5f, "so viel Hörweite nimmt voller Sturm, als Anteil");
            GustNoiseFactor = r.Float("gustNoiseFactor", 0f, 1f, "Faktor auf Hörweiten während einer Böe");
            SunShopFactor = r.Float("sunShopFactor", 0.1f, 2f, "Ladenfaktor bei Sonne");
            GustStrength = r.Float("gustStrength", 0f, 1f, "Stärke aller Böen: 1 nimmt die Sicht wie in der Vorlage, 0 schaltet sie aus");
            GustSeconds = r.Float("gustSeconds", 0.5f, 60f, "Dauer einer Böe im Schneesturm");
            GustFadeSeconds = r.Float("gustFadeSeconds", 0f, 10f, "Auf- und Abschwellen einer Böe");
            GustPauseMinSeconds = r.Float("gustPauseMinSeconds", 0f, 120f, "kürzeste Pause zwischen zwei Böen");
            GustPauseMaxSeconds = r.Float("gustPauseMaxSeconds", 0f, 120f, "längste Pause zwischen zwei Böen");
            GustSightFactor = r.Float("gustSightFactor", 0f, 1f, "Sichtweitenfaktor aller Gegner während einer Böe");
            LightningRadiusPx = r.Float("lightningRadiusPx", 10f, 500f, "Radius eines Blitzeinschlags");
            LightningWarningSeconds = r.Float("lightningWarningSeconds", 0.5f, 10f, "Warnring vor dem Einschlag");
            LightningDamage = r.Float("lightningDamage", 0f, 200f, "Schaden, fester Teil");
            LightningDamagePerFloor = r.Float("lightningDamagePerFloor", 0f, 50f, "Schaden je Ebene");
            LightningGapMinSeconds = r.Float("lightningGapMinSeconds", 1f, 300f, "kürzester Abstand zweier Blitze");
            LightningGapMaxSeconds = r.Float("lightningGapMaxSeconds", 1f, 300f, "längster Abstand zweier Blitze");
            LightningPlayerStunSeconds = r.Float("lightningPlayerStunSeconds", 0f, 5f, "Betäubung eines Bruders");
            LightningMinDistancePx = r.Float("lightningMinDistancePx", 0f, 1000f, "kleinster Abstand eines Blitzes zu einem Bruder");
            LightningMaxDistancePx = r.Float("lightningMaxDistancePx", 0f, 1000f, "größter Abstand eines Blitzes zu einem Bruder");
            IntenseStormFrom = r.Float("intenseStormFrom", 0.1f, 1f, "ab dieser Sturmstärke gilt ein Wetter als heftig");
            CalmChangesBetween = r.Int("calmChangesBetween", 0, 10, "so viele ruhige Wetter liegen zwischen zwei heftigen");
            LightningStunSeconds = r.Float("lightningStunSeconds", 0f, 10f, "Betäubung anderer Figuren");
            LightningFightMinDistancePx = r.Float("lightningFightMinDistancePx", 0f, 1000f,
                "kleinster Abstand eines Blitzes zu einem Bruder, solange gekämpft wird");
            LightningFightMaxDistancePx = r.Float("lightningFightMaxDistancePx", 0f, 1000f,
                "größter Abstand eines Blitzes zu einem Bruder, solange gekämpft wird");
            LightningLeadSeconds = r.Float("lightningLeadSeconds", 0f, 3f, "so weit läuft der Blitz einem Bruder in Laufrichtung voraus");
            RoofBlendSeconds = r.Float("roofBlendSeconds", 0.1f, 10f, "so schnell klingt das Wetter aus, wenn alle unter dem Dach sind");
            SkyFlashFromStorm = r.Float("skyFlashFromStorm", 0f, 1f, "ab dieser Sturmstärke leuchtet im Gewitter der ganze Himmel auf");
            SkyFlashGapMinSeconds = r.Float("skyFlashGapMinSeconds", 1f, 300f, "kürzester Abstand dieses Wetterleuchtens");
            SkyFlashGapMaxSeconds = r.Float("skyFlashGapMaxSeconds", 1f, 300f, "längster Abstand dieses Wetterleuchtens");
            ThunderDelayMinSeconds = r.Float("thunderDelayMinSeconds", 0.01f, 10f, "der Donner folgt frühestens nach so vielen Sekunden");
            ThunderDelayMaxSeconds = r.Float("thunderDelayMaxSeconds", 0.01f, 10f, "und spätestens nach so vielen");
            var states = new List<WeatherStateDef>();
            var ids = new List<string>();
            foreach (KeyValuePair<string, FieldReader> entry in r.ObjectMap("states", 1, 30, "Wetterzustände"))
            {
                states.Add(new WeatherStateDef(entry.Key, entry.Value));
                ids.Add(entry.Key);
            }

            States = new DefTable<WeatherStateDef>("weather.states", states);
            if (CheckNames(r, ids))
            {
                CheckSnow(r);
            }
        }

        public string StartState { get; }
        public float BlendSeconds { get; }
        public float SnowSlowdown { get; }
        public float StormSightLoss { get; }
        public float RainSightLoss { get; }
        public float FogSightLoss { get; }
        public float RainNoiseLoss { get; }
        public float StormNoiseLoss { get; }
        public float GustNoiseFactor { get; }
        public float SunShopFactor { get; }

        /// <summary>Der eine Regler für Böen: Er skaliert WeatherState.Gust und damit Bild, Sicht und Lärm zugleich.</summary>
        public float GustStrength { get; }

        public float GustSeconds { get; }
        public float GustFadeSeconds { get; }
        public float GustPauseMinSeconds { get; }
        public float GustPauseMaxSeconds { get; }
        public float GustSightFactor { get; }
        public float LightningRadiusPx { get; }
        public float LightningWarningSeconds { get; }
        public float LightningDamage { get; }
        public float LightningDamagePerFloor { get; }
        public float LightningGapMinSeconds { get; }
        public float LightningGapMaxSeconds { get; }
        public float LightningPlayerStunSeconds { get; }
        public float LightningMinDistancePx { get; }
        public float LightningMaxDistancePx { get; }
        public float IntenseStormFrom { get; }
        public int CalmChangesBetween { get; }
        public float LightningStunSeconds { get; }
        public float LightningFightMinDistancePx { get; }
        public float LightningFightMaxDistancePx { get; }
        public float LightningLeadSeconds { get; }
        public float RoofBlendSeconds { get; }
        public float SkyFlashFromStorm { get; }
        public float SkyFlashGapMinSeconds { get; }
        public float SkyFlashGapMaxSeconds { get; }
        public float ThunderDelayMinSeconds { get; }
        public float ThunderDelayMaxSeconds { get; }
        public DefTable<WeatherStateDef> States { get; }

        /// <summary>Wetter, mit dem eine Ebene in dieser Jahreszeit beginnt; von dort führen nur ihre eigenen Zustände weiter.</summary>
        public string StartOf(Season season)
        {
            return _starts[(int)season];
        }

        /// <summary>Alle Zustände, die in dieser Jahreszeit vorkommen können, der erste zuerst.</summary>
        public IReadOnlyList<string> StatesOf(Season season)
        {
            var found = new List<string> { StartOf(season) };
            for (int i = 0; i < found.Count; i++)
            {
                foreach (string next in States[found[i]].Next)
                {
                    if (!found.Contains(next))
                    {
                        found.Add(next);
                    }
                }
            }

            return found;
        }

        // Außerhalb des Winters fällt kein Schnee, auch nicht über drei Ecken.
        private void CheckSnow(FieldReader r)
        {
            for (int i = 1; i < _starts.Length; i++)
            {
                foreach (string id in StatesOf((Season)i))
                {
                    if (States[id].Snow > 0f)
                    {
                        r.ReportRule("seasonStarts", "Schnee außerhalb des Winters", "\"" + id + "\" nach \"" + _starts[i] + "\"",
                            "Zustände mit snow 0", "Es schneite mitten im " + (i == 1 ? "Frühling" : i == 2 ? "Sommer" : "Herbst") + ".",
                            "Nimm den Zustand aus next oder setze sein snow auf 0.");
                    }
                }
            }
        }

        private bool CheckNames(FieldReader r, List<string> known)
        {
            bool isFine = true;
            var used = new List<string>(_starts);
            foreach (WeatherStateDef state in States.All)
            {
                used.AddRange(state.Next);
            }

            foreach (string name in used)
            {
                isFine &= known.Contains(name);
                if (!string.IsNullOrEmpty(name) && !known.Contains(name))
                {
                    r.ReportRule("states", "Wetterzustand gibt es nicht", "\"" + name + "\"", string.Join(", ", known),
                        ProblemFactory.DefaultConsequence, "Berichtige den Namen oder lege den Zustand an.");
                }
            }

            return isFine;
        }
    }
}
