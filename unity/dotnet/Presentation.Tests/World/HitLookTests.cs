using System.Collections.Generic;
using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Model;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Presentation.Frame;
using NUnit.Framework;

namespace NeonFrost.Presentation.Tests.World
{
    /// <summary>Prüft, wie ein Treffer an der Figur aussieht: kurz und nie grell weiß, und dass Feuer sie nicht zucken lässt.</summary>
    public sealed class HitLookTests
    {
        private const float WhiteCap = 0.59f;
        private TestWorld _world;
        private Stage _stage;

        [SetUp]
        public void SetUp()
        {
            _world = new TestWorld("##############", "#............#", "#..A..u...B..#", "#............#", "##############");
            _stage = new Stage(_world);
        }

        [Test]
        public void AHitFlashesNeverFullyWhite()
        {
            _world.Hit(_world.Npc, 20f, SourceSide.Brother, sourceId: _world.Big.Id);
            _stage.Draw();
            Assert.That(FlashOf(_world.Npc), Is.GreaterThan(0.3f).And.LessThanOrEqualTo(WhiteCap));
            _world.Hit(_world.Big, 5f);
            _stage.Draw();
            Assert.That(FlashOf(_world.Big), Is.GreaterThan(0.3f).And.LessThanOrEqualTo(WhiteCap));
        }

        [Test]
        public void ASmallHitFlashesShorterThanABigOne()
        {
            Assert.That(FlashAfter(5f), Is.Zero);
            Assert.That(FlashAfter(20f), Is.GreaterThan(0f));
        }

        [Test]
        public void BurningNeitherFlashesNorSquashes()
        {
            _stage.Draw();
            float height = BodyOf(_world.Npc).Size.Y;
            _world.Hit(_world.Npc, 4f, flags: HitFlags.OverTime);
            _stage.Draw();
            Assert.That(FlashOf(_world.Npc), Is.Zero);
            Assert.That(BodyOf(_world.Npc).Size.Y, Is.EqualTo(height).Within(height * 0.02f));
        }

        // Etwa 0,1 s nach dem Treffer: ein kleiner ist dann schon vorbei.
        private float FlashAfter(float damage)
        {
            _world.Step(60);
            _world.Hit(_world.Npc, damage);
            _world.Step(6);
            _stage.Draw();
            return FlashOf(_world.Npc);
        }

        private float FlashOf(Actor actor)
        {
            return Near(actor).Max(draw => draw.HitFlash);
        }

        private SpriteDraw BodyOf(Actor actor)
        {
            return Near(actor).OrderByDescending(draw => draw.Size.Y).First();
        }

        private IEnumerable<SpriteDraw> Near(Actor actor)
        {
            return _stage.View.Sprites.Where(draw => draw.Layer == SpriteLayer.Standing
                && Core.Math.Vec2.Distance(draw.Position, actor.Pos) < 30f);
        }
    }
}
