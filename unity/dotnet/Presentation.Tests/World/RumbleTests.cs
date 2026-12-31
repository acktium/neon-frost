using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Model;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Presentation.Input;
using NUnit.Framework;

namespace NeonFrost.Presentation.Tests.World
{
    /// <summary>Prüft, dass ein Gamepad nur bei zwei Anlässen vibriert: schwerer eigener Schuss und eigener Treffer (W-41).</summary>
    public sealed class RumbleTests
    {
        private TestWorld _world;
        private Stage _stage;

        [SetUp]
        public void SetUp()
        {
            _world = new TestWorld(new TestMap("##########", "#.A..n.B.#", "##########"));
            _stage = new Stage(_world, TestContent.Real);
            _stage.Seats.AssignPad(0, 4);
        }

        [Test]
        public void OnlyHeavyWeaponsShakeTheHand()
        {
            foreach (WeaponDef weapon in TestContent.Real.Weapons.All)
            {
                SetUp();
                _stage.Draw(new SimEvent(SimEventKind.Shot, _world.Big.Id, pos: _world.Big.Pos, key: weapon.Id));
                Assert.That(IsShaking(), Is.EqualTo(weapon.FeelsHeavy), weapon.Id);
            }
        }

        [Test]
        public void OwnHitsShakeButNothingElseDoes()
        {
            foreach (SimEventKind kind in System.Enum.GetValues(typeof(SimEventKind)))
            {
                SetUp();
                _stage.Draw(new SimEvent(kind, _world.Npc.Id, _world.Big.Id, _world.Big.Pos, amount: 10f, amount2: 1f, key: "smg"));
                Assert.That(IsShaking(), Is.EqualTo(kind == SimEventKind.Hit), kind.ToString());
            }
        }

        [Test]
        public void BurningDoesNotShake()
        {
            _stage.Draw(new SimEvent(SimEventKind.Hit, 0, _world.Big.Id, _world.Big.Pos, amount: 5f, flags: HitFlags.OverTime));
            Assert.That(IsShaking(), Is.False);
        }

        private bool IsShaking()
        {
            return _stage.Rumble.Of(0).Low > 0f;
        }
    }
}
