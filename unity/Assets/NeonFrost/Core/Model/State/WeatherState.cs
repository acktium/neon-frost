using NeonFrost.Core.Math;

namespace NeonFrost.Core.Model
{
    /// <summary>
    /// Hält das Wetter der Ebene. Alle Stärken reichen von 0 bis 1 und sind schon weich überblendet;
    /// Regeln und Bild lesen dieselben Werte.
    /// </summary>
    public sealed class WeatherState
    {
        /// <summary>Kennung des geltenden Zustands aus tuning/weather.</summary>
        public string Current { get; internal set; } = "";

        /// <summary>Kennung des vorigen Zustands, aus dem gerade übergeblendet wird; leer ohne Übergang.</summary>
        public string Previous { get; internal set; } = "";

        /// <summary>Restliche Sekunden bis zum nächsten Wechsel.</summary>
        public float Left { get; internal set; }

        /// <summary>Fortschritt der Überblendung 0 bis 1.</summary>
        public float Blend { get; internal set; } = 1f;

        public float Snow { get; internal set; }
        public float Rain { get; internal set; }
        public float Storm { get; internal set; }
        public float Fog { get; internal set; }
        public float Clouds { get; internal set; }
        public float Sun { get; internal set; }

        /// <summary>Wind von -1 (nach links) bis 1 (nach rechts).</summary>
        public float Wind { get; internal set; }

        /// <summary>Blüten oder Blätter in der Luft; nur Bild, keine Regel liest es.</summary>
        public float Leaves { get; internal set; }

        /// <summary>Faktor auf das Umgebungslicht.</summary>
        public float LightFactor { get; internal set; } = 1f;

        /// <summary>1, wenn alle Brüder unter dem Dach stehen: Dann ist das Wetter ausgeklungen; dazwischen der Übergang.</summary>
        public float Shelter { get; internal set; }

        /// <summary>Stärke der laufenden Böe 0 bis 1.</summary>
        public float Gust { get; internal set; }

        /// <summary>Läuft gerade eine Böe? Sonst zählt GustLeft die Pause.</summary>
        public bool IsGusting { get; internal set; }

        /// <summary>Restliche Sekunden der Böe oder der Pause bis zur nächsten.</summary>
        public float GustLeft { get; internal set; }

        /// <summary>Wo der nächste Blitz einschlägt; gilt nur bei LightningLeft über 0.</summary>
        public Vec2 LightningPos { get; internal set; }

        /// <summary>Restliche Sekunden der Blitz-Ansage; 0 ohne.</summary>
        public float LightningLeft { get; internal set; }

        /// <summary>Restliche Sekunden bis zur nächsten Blitz-Ansage.</summary>
        public float LightningGapLeft { get; internal set; }

        /// <summary>Hat WeatherSystem schon angefangen? Vorher gelten die Ausgangswerte.</summary>
        public bool IsStarted { get; internal set; }

        /// <summary>So viele ruhige Wetter liegen seit dem letzten heftigen.</summary>
        public int CalmChanges { get; internal set; }

        /// <summary>Restliche Sekunden bis zum nächsten Wetterleuchten im Gewitter.</summary>
        public float SkyFlashLeft { get; internal set; }

        /// <summary>Restliche Sekunden bis zum Donner nach einem Wetterleuchten; 0 ohne.</summary>
        public float ThunderLeft { get; internal set; }
    }
}
