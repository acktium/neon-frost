using System;
using UnityEngine;

namespace NeonFrost.Host
{
    /// <summary>
    /// Hält die Materialien der Welt: beleuchtet, leuchtend (additiv), unbeleuchtet und als weiße Silhouette. Alle vier teilen
    /// einen Shader; so zeichnet Unity sie in einem Zug, auch wenn sie sich Bild für Bild abwechseln.
    /// </summary>
    internal sealed class HostMaterials
    {
        private const string LitResource = "NeonFrostLit";
        private const string WeatherResource = "NeonFrostWeather";

        // Am Bild beurteilt: Mit 1,4 wurden rosa und gelbes Neon blass. Den Schein macht PostFx.
        private const float GlowBoost = 1f;

        public HostMaterials()
        {
            Shader shader = Load(LitResource);
            Lit = Make(shader, 1f, 0f, 1f, 1f);
            Glow = Make(shader, 0f, 0f, 0f, GlowBoost);
            Plain = Make(shader, 0f, 0f, 1f, 1f);
            White = Make(shader, 0f, 1f, 1f, 1f);
        }

        public Material Lit { get; }
        public Material Glow { get; }
        public Material Plain { get; }
        public Material White { get; }

        /// <summary>Eigenes Material je Ansicht: Jede hat ihren Ausschnitt und ihr Wetter.</summary>
        public static Material NewWeather() => new Material(Load(WeatherResource));

        // Aus Host/Resources; nur so nimmt der Bau die Shader sicher mit.
        private static Shader Load(string name)
        {
            return Resources.Load<Shader>(name) ?? throw new InvalidOperationException("Der Shader " + name + " fehlt.");
        }

        private static Material Make(Shader shader, float lit, float white, float cover, float boost)
        {
            var material = new Material(shader);
            material.SetFloat("_Lit", lit);
            material.SetFloat("_White", white);
            material.SetFloat("_Cover", cover);
            material.SetFloat("_Boost", boost);
            return material;
        }
    }
}
