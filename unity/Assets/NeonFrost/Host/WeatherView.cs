using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Presentation.Frame;
using UnityEngine;

namespace NeonFrost.Host
{
    /// <summary>
    /// Legt eine Fläche über die Ansicht, auf der die Grafikkarte Schnee, Regen, Nebel und Sturm ausrechnet (Resources/NeonFrostWeather).
    /// Die Flocken hängen an der Welt und nicht am Bildschirm; Wolken stehen schon als Bilder im Plan.
    /// </summary>
    internal sealed class WeatherView
    {
        /// <summary>Zeichenreihenfolge: über der ganzen Welt.</summary>
        private const int Order = 30000;

        // Die Maße im Shader sind Bildpixel der Vorlage; bei der üblichen Zoomstufe 135 % sind Flocken so groß wie dort.
        private const float PixelsPerWorldPixel = 1.35f;

        // Etwas größer als der Ausschnitt, weil die Kamera auf ganze Bildschirmpixel rundet.
        private const float Overhang = 1.02f;

        private static readonly int SeenId = Shader.PropertyToID("_Seen");
        private static readonly int FallId = Shader.PropertyToID("_Fall");
        private static readonly int DriftId = Shader.PropertyToID("_Drift");
        private static readonly int AmbientId = Shader.PropertyToID("_Ambient");
        private static readonly int BrothersId = Shader.PropertyToID("_Brothers");

        private readonly SpriteRenderer _sheet;
        private readonly Material _material = HostMaterials.NewWeather();
        private readonly int _view;

        public WeatherView(Transform parent, int view, SceneSky tuning)
        {
            _view = view;
            var holder = new GameObject("Wetter");
            holder.transform.SetParent(parent, false);
            _sheet = holder.AddComponent<SpriteRenderer>();
            _sheet.sprite = HostTextures.Plain();
            _sheet.sharedMaterial = _material;
            _sheet.sortingOrder = Order;
            _material.SetVector("_Fog", new Vector4(tuning.FogMin, tuning.FogSpread, tuning.FogMax, tuning.FogNearShare));
            _material.SetVector("_Veils", new Vector4(tuning.StormVeil, tuning.StormDrift, tuning.RainVeil, tuning.FogClearPx));
            _material.SetVector("_Wet", new Vector4(tuning.RainSplash, tuning.WetShine, tuning.DriftPxPerSecond, 0f));
        }

        public void Show(ViewPlan view)
        {
            WeatherLook weather = view.Weather;
            _sheet.enabled = weather.Snow > 0f || weather.Rain > 0f || weather.Storm > 0f || weather.Fog > 0f;
            if (!_sheet.enabled)
            {
                return;
            }

            Vec2 center = view.Center + view.ShakeOffset;
            float width = view.VisibleWorld.Width * Overhang;
            float height = view.VisibleWorld.Height * Overhang;
            _sheet.transform.localPosition = WorldUnits.Point(center, _view);
            _sheet.transform.localScale = new Vector3(WorldUnits.Length(width), WorldUnits.Length(height), 1f);
            _material.SetVector(SeenId, new Vector4(center.X, center.Y, width, height));
            _material.SetVector(FallId, new Vector4(weather.Snow, weather.Rain, weather.Storm, weather.FallPhase));
            _material.SetVector(DriftId, new Vector4(weather.DriftPhase, weather.Slant, PixelsPerWorldPixel, weather.Fog));
            _material.SetColor(AmbientId, WorldUnits.Tint(view.Ambient));
            _material.SetVector(BrothersId, new Vector4(weather.FirstBrother.X, weather.FirstBrother.Y,
                weather.SecondBrother.X, weather.SecondBrother.Y));
        }
    }
}
