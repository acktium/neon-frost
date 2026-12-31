using System;
using System.Collections.Generic;
using NeonFrost.Core.Math;
using NeonFrost.Presentation.Camera;
using NeonFrost.Presentation.Frame;
using NUnit.Framework;

namespace NeonFrost.Presentation.Tests
{
    /// <summary>Prüft Bildplan und Bildkatalog: Umrechnung, Leeren und Füllen ohne Speichermüll.</summary>
    public sealed class FramePlanTests
    {
        [Test]
        public void WorldAndLogicalAreInverse()
        {
            var view = new ViewPlan { Screen = new RectF(0.5f, 0f, 0.5f, 1f), Center = new Vec2(777f, 333f), Zoom = 1.35f };
            Assert.That(view.WorldToLogical(view.Center), Is.EqualTo(new Vec2(960f, 360f)));
            var point = new Vec2(1100f, 90f);
            Assert.That(Vec2.Distance(view.WorldToLogical(view.LogicalToWorld(point)), point), Is.LessThan(0.001f));
            Assert.That(view.VisibleWorld.Width, Is.EqualTo(640f / 1.35f).Within(0.001f));
        }

        [Test]
        public void ClearRestoresDefaults()
        {
            var plan = new FramePlan { ViewCount = 2, SplitBlend = 1f };
            plan.View(1).Sprites.Add(default);
            plan.Ui.Add(default);
            plan.Clear();
            Assert.That(plan.ViewCount, Is.EqualTo(1));
            Assert.That(plan.SplitBlend, Is.EqualTo(0f));
            Assert.That(plan.Ui, Is.Empty);
            plan.ViewCount = 2;
            Assert.That(plan.View(1).Sprites, Is.Empty);
        }

        // Allein, denn unter Last übersetzt .NET Methoden mitten in der Messung neu und verfälscht sie.
        [Test, NonParallelizable]
        public void RefillingAllocatesNothing()
        {
            var plan = new FramePlan();
            var camera = new CameraDirector(new CameraRules(), new SplitDirector(new SplitRules()));
            var options = new SplitOptions { Mode = SplitMode.Always };
            var input = new CameraInput { ChosenZoom = 1.35f, MapBounds = new RectF(0f, 0f, 3000f, 3000f) };
            FillOnce(plan, camera, input, options);
            FillOnce(plan, camera, input, options);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 100; i++)
            {
                FillOnce(plan, camera, input, options);
            }

            Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.EqualTo(0L));
        }

        [Test]
        public void CatalogGivesStableIndexAndRejectsUnknown()
        {
            var catalog = new SpriteCatalog();
            SpriteRef first = catalog.Add("chars/thug/down_0");
            SpriteRef second = catalog.Add("props/car_0");
            Assert.That(catalog.Add("chars/thug/down_0"), Is.EqualTo(first));
            Assert.That(second.Index, Is.EqualTo(1));
            Assert.That(catalog.Find("props/car_0").Key, Is.EqualTo("props/car_0"));
            Assert.That(default(SpriteRef).Exists, Is.False);
            Assert.That(() => catalog.Find("props/fehlt"), Throws.TypeOf<KeyNotFoundException>());
        }

        private static void FillOnce(FramePlan plan, CameraDirector camera, in CameraInput input, SplitOptions options)
        {
            plan.Clear();
            camera.Update(input, options, 1f / 60f);
            camera.Fill(plan);
            for (int i = 0; i < 1500; i++)
            {
                plan.View(1).Sprites.Add(new SpriteDraw(default, new Vec2(i, i), Vec2.One, SpriteLayer.Standing));
            }
        }
    }
}
