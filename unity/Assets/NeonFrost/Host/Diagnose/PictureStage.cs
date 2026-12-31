using NeonFrost.Core.Math;
using NeonFrost.Presentation.Frame;
using UnityEngine;
using UnityEngine.UI;

namespace NeonFrost.Host.Diagnose
{
    /// <summary>
    /// Lenkt das ganze Bild in den Speicher um. Die Weltkameras zeichnen in ein erstes Bild; dieses liegt dann als unterste
    /// Fläche unter der Oberfläche, und eine eigene Kamera zeichnet beides zusammen. Eine Kamera, die auf ein fertiges Bild
    /// obenauf zeichnet, gibt es in URP nicht: Sie füllt es vorher gelb.
    /// </summary>
    internal sealed class PictureStage
    {
        private const int WorldOrder = 0;
        private const float SurfaceDistance = 10f;

        // Weit weg von beiden Ansichten, damit deren Kameras die Oberfläche nicht sehen.
        private static readonly Vector3 SurfacePlace = new Vector3(-5000f, 0f, 0f);

        private readonly FrameRenderer _renderer;
        private readonly UiCanvas _below;
        private readonly RawImage _world;
        private readonly Camera _surface;
        private RenderTexture _worldPicture;

        public PictureStage(Transform parent, FrameRenderer renderer)
        {
            _renderer = renderer;
            _surface = CameraRig.Create(parent, "Oberfläche", 0f);
            _surface.transform.localPosition = SurfacePlace;
            _below = new UiCanvas(parent, "Weltbild", WorldOrder);
            _world = UiCanvas.NewRect(_below.Area, "Welt").gameObject.AddComponent<RawImage>();
            UiCanvas.Place(_world.rectTransform, new RectF(0f, 0f, ViewPlan.LogicalWidth, ViewPlan.LogicalHeight));
            foreach (UiCanvas canvas in new[] { _below, renderer.Overlays, renderer.Surface })
            {
                canvas.DrawWith(_surface, SurfaceDistance);
            }
        }

        /// <summary>Das fertige Bild, gültig nach Draw.</summary>
        public RenderTexture Picture { get; private set; }

        /// <summary>Beginnt mit neuen Bildern dieser Größe.</summary>
        public void Begin(int height)
        {
            int width = height * 16 / 9;

            // Destroy wirkt erst am Ende des Bildes; bis dahin zeichnen alle Kameras schon in die neuen.
            Object.Destroy(Picture);
            Object.Destroy(_worldPicture);
            Picture = NewPicture(width, height);
            _worldPicture = NewPicture(width, height);
            _world.texture = _worldPicture;
            _surface.targetTexture = Picture;
            foreach (Camera camera in _renderer.Cameras)
            {
                camera.targetTexture = _worldPicture;
            }
        }

        /// <summary>Zeichnet sofort; ohne Fenster lässt Unity das Zeichnen von selbst aus.</summary>
        public void Draw()
        {
            _below.Fit(new ScreenFrame(Picture.width, Picture.height));
            Canvas.ForceUpdateCanvases();
            foreach (Camera camera in _renderer.Cameras)
            {
                if (camera.enabled)
                {
                    camera.Render();
                }
            }

            _surface.Render();
        }

        private static RenderTexture NewPicture(int width, int height)
        {
            var picture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            picture.Create();
            return picture;
        }
    }
}
