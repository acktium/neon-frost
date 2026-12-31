using System.Collections.Generic;
using NeonFrost.Presentation.Frame;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace NeonFrost.Host
{
    /// <summary>
    /// Zeigt die Lichter einer Ansicht als Light2D mit eigenem Lichtbild; der Verlauf ist genau der der Vorlage, (1 - d²)².
    /// Das Punktlicht von URP fällt schneller ab und ließ zwischen den Lampen schwarze Straßen.
    /// </summary>
    internal sealed class LightPool
    {
        private readonly List<Light2D> _lights = new List<Light2D>();
        private readonly Transform _parent;
        private readonly int _view;
        private readonly Sprite _shape = HostTextures.Light();

        public LightPool(Transform parent, int view)
        {
            _parent = parent;
            _view = view;
        }

        public void Show(List<LightDraw> draws)
        {
            for (int i = 0; i < draws.Count; i++)
            {
                if (i == _lights.Count)
                {
                    _lights.Add(Create());
                }

                Apply(_lights[i], draws[i]);
            }

            for (int i = draws.Count; i < _lights.Count; i++)
            {
                _lights[i].enabled = false;
            }
        }

        private Light2D Create()
        {
            var holder = new GameObject("Licht");
            holder.transform.SetParent(_parent, false);
            Light2D light = holder.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Sprite;
            light.lightCookieSprite = _shape;
            return light;
        }

        private void Apply(Light2D light, in LightDraw draw)
        {
            light.enabled = draw.Intensity > 0f && draw.Radius > 0f;
            light.transform.localPosition = WorldUnits.Point(draw.Position, _view);
            light.transform.localScale = Vector3.one * WorldUnits.Length(draw.Radius * 2f);
            light.color = WorldUnits.Tint(draw.Color);
            light.intensity = draw.Intensity;
        }
    }

    /// <summary>
    /// Stellt das eine globale Licht vor jeder Kamera auf das Umgebungslicht ihrer Ansicht. URP erlaubt je Ebene nur ein
    /// globales Licht und liest es, während es die Kamera zeichnet.
    /// </summary>
    internal sealed class AmbientLight
    {
        private readonly Light2D _light;
        private readonly Camera[] _cameras;
        private readonly Color[] _colors = { Color.white, Color.white };

        public AmbientLight(Transform parent, Camera[] cameras)
        {
            _cameras = cameras;
            var holder = new GameObject("Umgebungslicht");
            holder.SetActive(false);
            holder.transform.SetParent(parent, false);
            _light = holder.AddComponent<Light2D>();
            _light.lightType = Light2D.LightType.Global;
            _light.intensity = 1f;
            holder.SetActive(true);
            RenderPipelineManager.beginCameraRendering += OnBeginCamera;
        }

        public void Set(int view, Rgba color) => _colors[view] = WorldUnits.Tint(color);

        public void Stop() => RenderPipelineManager.beginCameraRendering -= OnBeginCamera;

        private void OnBeginCamera(ScriptableRenderContext context, Camera camera)
        {
            int view = System.Array.IndexOf(_cameras, camera);
            _light.color = view >= 0 ? _colors[view] : _light.color;
        }
    }
}
