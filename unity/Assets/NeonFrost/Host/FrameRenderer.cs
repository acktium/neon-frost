using System;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Presentation.Frame;
using UnityEngine;

namespace NeonFrost.Host
{
    /// <summary>Bringt einen fertigen Bildplan auf den Schirm: Kameras, Welt je Ansicht, Bildwirkung, Oberfläche.</summary>
    internal sealed class FrameRenderer
    {
        private readonly ViewStage[] _stages = new ViewStage[FramePlan.MaxViews];
        private readonly CameraRig _cameras;
        private readonly AmbientLight _ambient;
        private readonly PostFx _post;
        private readonly ScreenOverlays _overlays;
        private readonly UiRenderer _ui;

        public FrameRenderer(Transform parent, SpriteStore store, HostMaterials materials, SceneSky sky)
        {
            _cameras = new CameraRig(parent);
            _ambient = new AmbientLight(parent, _cameras.Cameras);
            _post = new PostFx(parent);
            for (int i = 0; i < _stages.Length; i++)
            {
                _stages[i] = new ViewStage(parent, i, store, materials, sky);
            }

            _overlays = new ScreenOverlays(parent);
            _ui = new UiRenderer(parent, store);
        }

        /// <summary>Die Kameras der Welt und die beiden Flächen darüber; nur der Bildtest lenkt sie um.</summary>
        public Camera[] Cameras => _cameras.Cameras;
        public UiCanvas Overlays => _overlays.Canvas;
        public UiCanvas Surface => _ui.Canvas;

        public void Apply(FramePlan plan, in ScreenFrame frame)
        {
            _cameras.Show(plan, frame);
            _post.Show(plan);
            for (int i = 0; i < _stages.Length; i++)
            {
                bool isShown = i < plan.ViewCount;
                _stages[i].Root.SetActive(isShown);
                if (isShown)
                {
                    _ambient.Set(i, plan.View(i).Ambient);
                    _stages[i].Show(plan.View(i));
                }
            }

            _overlays.Show(plan, frame);
            _ui.Show(plan.Ui, frame);
        }

        public void Stop() => _ambient.Stop();

        /// <summary>Hält alles, was eine Ansicht der Welt zeichnet.</summary>
        private sealed class ViewStage
        {
            public readonly GameObject Root;

            private readonly SpritePool _floor;
            private readonly SpritePool _sprites;
            private readonly LightPool _lights;
            private readonly WeatherView _weather;

            public ViewStage(Transform parent, int view, SpriteStore store, HostMaterials materials, SceneSky sky)
            {
                Root = new GameObject("Ansicht " + (view + 1));
                Root.transform.SetParent(parent, false);
                Transform place = Root.transform;
                Func<SpriteSlot> create = () => new SpriteSlot(place, store, materials);
                _floor = new SpritePool(view, true, create);
                _sprites = new SpritePool(view, false, create);
                _lights = new LightPool(place, view);
                _weather = new WeatherView(place, view, sky);
            }

            public void Show(ViewPlan plan)
            {
                _floor.Show(plan.Sprites);
                _sprites.Show(plan.Sprites);
                _lights.Show(plan.Lights);
                _weather.Show(plan);
            }
        }
    }
}
