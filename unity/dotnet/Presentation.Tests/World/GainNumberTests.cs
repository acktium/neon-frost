using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Model;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Presentation.Tests.World
{
    /// <summary>Prüft die schwebenden Zahlen über den Brüdern: Heilung, Schild und Credits.</summary>
    public sealed class GainNumberTests
    {
        private TestWorld _world;
        private Stage _stage;

        [SetUp]
        public void SetUp()
        {
            _world = new TestWorld("##############", "#............#", "#..A..n...B..#", "#............#", "##############");
            _stage = new Stage(_world, TestContent.Real);
        }

        [Test]
        public void HealingAndShieldStandApartAndAddUp()
        {
            _stage.Draw(Healed(_world.Big, 30f, 60f));
            _stage.Draw(Healed(_world.Big, 25f, 0f));
            Assert.That(Shown("+55 LP"), Is.True);
            Assert.That(Shown("+60 Schild"), Is.True);
            float[] rows = _stage.Plan.Ui.Where(item => item.Content != null && item.Content.StartsWith("+"))
                .Select(item => System.MathF.Round(item.Rect.Y / 10f)).Distinct().ToArray();
            Assert.That(rows.Length, Is.GreaterThan(1), "Zwei Zeilen, nicht übereinander.");
        }

        [Test]
        public void SlowHealingAndSpendingStaySilent()
        {
            _stage.Draw(Healed(_world.Big, 1f, 0f));
            _stage.Draw(new SimEvent(SimEventKind.CreditsChanged, _world.Big.Id, amount: -40f, amount2: 10f));
            _stage.Draw(new SimEvent(SimEventKind.CreditsChanged, 0, amount: 90f, amount2: 100f));
            Assert.That(_stage.Plan.Ui.Any(item => item.Content != null && item.Content.StartsWith("+")), Is.False);
        }

        [Test]
        public void FoundCreditsFloatAndFadeAway()
        {
            _stage.Draw(new SimEvent(SimEventKind.CreditsChanged, _world.Small.Id, amount: 14f, amount2: 14f));
            Assert.That(Shown("+14 Cr"), Is.True);
            for (int i = 0; i < 200; i++)
            {
                _world.Floor.Tick++;
                _stage.Draw();
            }

            Assert.That(Shown("+14 Cr"), Is.False);
        }

        private bool Shown(string text)
        {
            return _stage.Plan.Ui.Any(item => item.Content == text);
        }

        private static SimEvent Healed(Player player, float health, float shield)
        {
            return new SimEvent(SimEventKind.Healed, 0, player.Id, player.Pos, amount: health, amount2: shield);
        }
    }
}
