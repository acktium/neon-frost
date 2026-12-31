using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.World
{
    /// <summary>
    /// Malt Wolkenschatten. Sie hängen an der Welt und ziehen mit dem Wind; ein fester Wurf je Rasterfeld gibt jedem seinen
    /// Ort und seine Tiefe. Nebel rechnet der Wettershader aus, weil er die Welt verdeckt statt sie aufzuhellen.
    /// </summary>
    internal sealed class SkyPainter
    {
        // Der weiche Schattenfleck ist in der Mitte nur halb gedeckt.
        private const float ShadowPeak = 0.5f;

        private readonly SceneSky _tuning;
        private readonly SpriteRef _shadow;
        private float _drift;

        public SkyPainter(SceneSky tuning, SpriteCatalog sprites)
        {
            _tuning = tuning;
            _shadow = sprites.Find("fx/shadow");
        }

        public void Update(float wind, float deltaSeconds)
        {
            _drift += wind * _tuning.DriftPxPerSecond * deltaSeconds;
        }

        public void Paint(PaintScene scene, ViewPlan view)
        {
            float clouds = view.Weather.Clouds;
            if (clouds <= 0.01f)
            {
                return;
            }

            var size = new Vec2(_tuning.CloudCellPx * _tuning.CloudWidthPerCell, _tuning.CloudCellPx * _tuning.CloudHeightPerCell);
            for (var cell = new DriftCells(scene.Seen, size, _tuning.CloudCellPx, _drift, _tuning.JitterShare); cell.IsInside; cell.Next())
            {
                float strength = clouds * _tuning.CloudDarkness / ShadowPeak * cell.Roll;
                scene.Canvas.Add(new SpriteDraw(_shadow, cell.Center, size, SpriteLayer.Weather) { Color = Rgba.White.Faded(strength) });
            }
        }
    }
}
