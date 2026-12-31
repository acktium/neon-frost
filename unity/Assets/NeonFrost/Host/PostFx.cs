using NeonFrost.Presentation.Frame;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace NeonFrost.Host
{
    /// <summary>
    /// Stellt Überstrahlen, Farbe und Randabdunklung ein, je Kamera ein eigenes Volume. Die Werte kommen aus den Formeln der
    /// Vorlage (docs/vorlage/bereich_grafik.md) und sind an Bildern aus dem Bildtest beurteilt.
    /// </summary>
    internal sealed class PostFx
    {
        // Eigene Unity-Ebenen ab der ersten freien, damit jede Kamera nur ihr Volume sieht.
        private const int FirstLayer = 8;

        private const float BloomThreshold = 0.8f;
        private const float BloomIntensity = 0.55f;
        private const float BloomScatter = 0.6f;
        private const float BaseSaturation = 1.05f;
        private const float VignetteWhole = 0.26f;

        // Im geteilten Bild läge sonst ein dunkler Streifen mitten auf dem Schirm.
        private const float VignetteHalf = 0.14f;
        private const float VignetteSmoothness = 0.5f;

        private const int CurveKeys = 24;

        private static readonly Color ColdTint = new Color(0.94f, 1f, 1.08f);

        private readonly Bloom[] _bloom = new Bloom[FramePlan.MaxViews];
        private readonly ColorAdjustments[] _colors = new ColorAdjustments[FramePlan.MaxViews];
        private readonly Vignette[] _vignettes = new Vignette[FramePlan.MaxViews];

        public PostFx(Transform parent)
        {
            for (int i = 0; i < FramePlan.MaxViews; i++)
            {
                var holder = new GameObject("Bildwirkung") { layer = LayerOf(i) };
                holder.transform.SetParent(parent, false);
                Volume volume = holder.AddComponent<Volume>();
                volume.isGlobal = true;
                volume.sharedProfile = ScriptableObject.CreateInstance<VolumeProfile>();
                _bloom[i] = volume.sharedProfile.Add<Bloom>();
                _bloom[i].threshold.Override(BloomThreshold);
                _bloom[i].scatter.Override(BloomScatter);
                _colors[i] = volume.sharedProfile.Add<ColorAdjustments>();
                volume.sharedProfile.Add<ColorCurves>().master.Override(ToneCurve());
                _vignettes[i] = volume.sharedProfile.Add<Vignette>();
                _vignettes[i].smoothness.Override(VignetteSmoothness);
            }
        }

        public static int LayerOf(int view) => FirstLayer + view;

        public void Show(FramePlan plan)
        {
            float vignette = Mathf.Lerp(VignetteWhole, VignetteHalf, plan.ViewCount == 1 ? 0f : plan.SplitBlend);
            float saturation = Mathf.Clamp((plan.Post.Saturation * BaseSaturation - 1f) * 100f, -100f, 100f);
            for (int i = 0; i < plan.ViewCount; i++)
            {
                _bloom[i].intensity.Override(BloomIntensity * plan.Post.Bloom);
                _colors[i].saturation.Override(saturation);
                _colors[i].colorFilter.Override(Color.Lerp(Color.white, ColdTint, PictureGrade.Coolness(plan.View(i).Weather.Sun)));
                _vignettes[i].intensity.Override(vignette);
            }
        }

        // Stützpunkte im Dunkeln dichter: Dort sieht das Auge kleine Stufen zuerst.
        private static TextureCurve ToneCurve()
        {
            var keys = new Keyframe[CurveKeys + 1];
            for (int i = 0; i <= CurveKeys; i++)
            {
                float x = (float)(i * i) / (CurveKeys * CurveKeys);
                const float Step = 0.002f;
                float from = Mathf.Max(0f, x - Step);
                float slope = (PictureGrade.LinearTone(x + Step) - PictureGrade.LinearTone(from)) / (x + Step - from);
                keys[i] = new Keyframe(x, PictureGrade.LinearTone(x), slope, slope);
            }

            return new TextureCurve(keys, 0f, false, new Vector2(0f, 1f));
        }
    }
}
