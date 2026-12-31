using System;
using System.Collections.Generic;
using System.Linq;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Hud;
using NUnit.Framework;

namespace NeonFrost.Presentation.Tests.World
{
    /// <summary>Prüft, dass man sieht und liest, wer in einem Versteck steckt und ob es bekannt ist.</summary>
    public sealed class HideoutViewTests
    {
        private TestWorld _world;
        private Stage _stage;
        private Prop _locker;

        [SetUp]
        public void SetUp()
        {
            _world = new TestWorld("############", "#..h.......#", "#..A.......#", "#..........#", "############");
            _locker = _world.Floor.Props.First(prop => prop.Def.Id == "locker");
            _stage = new Stage(_world) { Look = _world.Big.Pos };
            _stage.Draw();
        }

        [Test]
        public void TheBodyVanishesAndEyesInHisColourShowWhoItIs()
        {
            Assert.That(Bodies(), Is.EqualTo(1));
            Hide();
            Assert.That(Bodies(), Is.Zero);
            List<SpriteDraw> eyes = Eyes();
            Assert.That(eyes.Count, Is.EqualTo(2));
            Assert.That(eyes[0].Color, Is.EqualTo(BrotherColors(BrotherId.Big)));
            Assert.That(eyes.All(eye => MathF.Abs(eye.Position.X - _locker.Pos.X) < 10f && eye.Position.Y < _locker.Pos.Y), Is.True);
        }

        [Test]
        public void RedEyesMeanSomeoneKnows()
        {
            Hide();
            _world.Big.Hideout.KnownLeft = 5f;
            _stage.Draw();
            Assert.That(Eyes()[0].Color, Is.Not.EqualTo(BrotherColors(BrotherId.Big)));
            Assert.That(Line(), Does.Contain("BEKANNT"));
            _world.Big.Hideout.OpenSeconds = 0.8f;
            Assert.That(Line(), Does.Contain("WIRD GEÖFFNET"));
        }

        [Test]
        public void TheStatusLineSaysHiddenAndInTheDark()
        {
            Assert.That(Line(), Is.Empty);
            _world.Big.Motion.Darkness = 1f;
            Assert.That(Line(), Is.EqualTo("IM DUNKELN"));
            Hide();
            Assert.That(Line(), Is.EqualTo("VERSTECKT"));
        }

        private void Hide()
        {
            HideoutService.Enter(_world.Context, _world.Big, _locker);
            _stage.Draw();
        }

        private int Bodies()
        {
            return _stage.Shown("chars/" + _world.Big.Class.Characters.Big + "/").Count();
        }

        private List<SpriteDraw> Eyes()
        {
            return _stage.Shown("fx/spark_3").Where(draw => draw.Layer == SpriteLayer.Overhead).ToList();
        }

        private string Line()
        {
            var ui = new List<UiItem>();
            new StatusLine(new UiTexts(TestContent.Db)).Paint(ui, new RectF(0f, 0f, 400f, 20f), _world.Big);
            return string.Join("|", ui.Select(item => item.Content));
        }

        private static Rgba BrotherColors(BrotherId brother)
        {
            return Presentation.World.BrotherColors.Of(brother);
        }
    }
}
