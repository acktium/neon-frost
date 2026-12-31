using NeonFrost.Core.Math;
using NeonFrost.Presentation.Frame;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace NeonFrost.Host
{
    /// <summary>Führt die beiden Kameras nach dem Bildplan; die zweite läuft nur im geteilten Bild.</summary>
    internal sealed class CameraRig
    {
        private const float CameraDistance = -10f;
        private const float BackdropDepth = -10f;

        private readonly Camera _backdrop;

        public CameraRig(Transform parent)
        {
            // Füllt die schwarzen Ränder neben dem 16:9-Bild; die Spielkameras löschen nur ihr eigenes Rechteck.
            _backdrop = Create(parent, "Rand", BackdropDepth);
            _backdrop.cullingMask = 0;
            for (int i = 0; i < Cameras.Length; i++)
            {
                Cameras[i] = Create(parent, "Kamera " + (i + 1), i);
                UniversalAdditionalCameraData data = Cameras[i].GetUniversalAdditionalCameraData();
                data.renderPostProcessing = true;
                data.dithering = true;
                data.volumeLayerMask = 1 << PostFx.LayerOf(i);
            }
        }

        public Camera[] Cameras { get; } = new Camera[FramePlan.MaxViews];

        public void Show(FramePlan plan, in ScreenFrame frame)
        {
            _backdrop.enabled = !frame.FillsScreen;
            for (int i = 0; i < Cameras.Length; i++)
            {
                Cameras[i].enabled = i < plan.ViewCount;
                if (i < plan.ViewCount)
                {
                    Aim(Cameras[i], plan.View(i), i, frame);
                }
            }
        }

        public static Camera Create(Transform parent, string name, float depth)
        {
            var holder = new GameObject(name);
            holder.transform.SetParent(parent, false);
            Camera camera = holder.AddComponent<Camera>();
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.depth = depth;
            return camera;
        }

        private static void Aim(Camera camera, ViewPlan view, int index, in ScreenFrame frame)
        {
            RectF port = frame.ToViewport(view.Screen);
            camera.rect = new Rect(port.X, port.Y, port.Width, port.Height);
            camera.orthographicSize = WorldUnits.Length(view.VisibleWorld.Height) * 0.5f;

            // Auf ganze Bildschirmpixel gerundet: Sonst flimmern die Pixelkanten bei langsamer Fahrt.
            float pixels = view.Zoom * frame.Scale;
            Vec2 center = view.Center + view.ShakeOffset;
            var snapped = new Vec2(Mathf.Round(center.X * pixels) / pixels, Mathf.Round(center.Y * pixels) / pixels);
            camera.transform.localPosition = WorldUnits.Point(snapped, index) + new Vector3(0f, 0f, CameraDistance);
        }
    }
}
