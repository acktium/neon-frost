using System;
using System.Collections.Generic;
using NeonFrost.Presentation.Input;
using NUnit.Framework;

namespace NeonFrost.Presentation.Tests
{
    /// <summary>Prüft Umbelegen, Lesen und Schreiben der Tastenbelegung.</summary>
    public sealed class BindingsTests
    {
        private const DeviceKind Keyboard = DeviceKind.KeyboardMouse;

        [Test]
        public void NoKeyIsUsedTwiceByDefault([Values] DeviceKind device)
        {
            var bindings = new Bindings();
            var owners = new Dictionary<InputSource, GameAction>();
            foreach (GameAction action in Enum.GetValues(typeof(GameAction)))
            {
                foreach (InputSource source in new[] { bindings.Primary(device, action), bindings.Fixed(device, action) })
                {
                    if (source.Kind != SourceKind.None)
                    {
                        Assert.That(owners.TryAdd(source, action) || owners[source] == action, Is.True, source.ToString());
                    }
                }
            }
        }

        [Test]
        public void ReloadHasAKeyOnBothDevices()
        {
            var bindings = new Bindings();
            Assert.That(bindings.Primary(Keyboard, GameAction.Reload), Is.EqualTo(InputSource.Of(GameKey.T)));
            Assert.That(bindings.Primary(DeviceKind.Gamepad, GameAction.Reload), Is.EqualTo(InputSource.Of(PadButtons.DpadDown)));
            for (GameAction action = GameAction.Fire; action < GameAction.Pause; action++)
            {
                Assert.That(ActionButtons.Of(action), Is.Not.EqualTo(NeonFrost.Core.Api.Buttons.None), action.ToString());
            }
        }

        [Test]
        public void NextHackHasAKeyOnBothDevices()
        {
            var bindings = new Bindings();
            Assert.That(bindings.Primary(Keyboard, GameAction.NextHack), Is.EqualTo(InputSource.Of(GameKey.X)));
            Assert.That(bindings.Primary(DeviceKind.Gamepad, GameAction.NextHack), Is.EqualTo(InputSource.Of(PadButtons.DpadUp)));
        }

        [Test]
        public void OldSettingsKeepTheirKeysWhenOneCollidesWithNextHack()
        {
            var data = new[]
            {
                new KeyValuePair<string, string>("KeyboardMouse.Interact", InputSource.Of(GameKey.X).ToString()),
                new KeyValuePair<string, string>("KeyboardMouse.Dodge", InputSource.Of(GameKey.K).ToString()),
                new KeyValuePair<string, string>("Gamepad.Distract", InputSource.Of(PadButtons.DpadUp).ToString())
            };
            var bindings = new Bindings();
            var problems = new List<string>();
            bindings.Read(data, problems);
            Assert.That(problems, Is.Empty);
            Assert.That(bindings.Primary(Keyboard, GameAction.Interact), Is.EqualTo(InputSource.Of(GameKey.X)));
            Assert.That(bindings.Primary(Keyboard, GameAction.Dodge), Is.EqualTo(InputSource.Of(GameKey.K)));
            Assert.That(bindings.Primary(Keyboard, GameAction.NextHack).Kind, Is.EqualTo(SourceKind.None));
            Assert.That(bindings.Primary(DeviceKind.Gamepad, GameAction.NextHack).Kind, Is.EqualTo(SourceKind.None));

            var written = new List<KeyValuePair<string, string>>();
            bindings.Write(written);
            var again = new Bindings();
            again.Read(written, problems);
            Assert.That(problems, Is.Empty);
            Assert.That(again.Primary(Keyboard, GameAction.NextHack).Kind, Is.EqualTo(SourceKind.None));
            Assert.That(again.Rebind(Keyboard, GameAction.NextHack, InputSource.Of(GameKey.J)), Is.EqualTo(RebindOutcome.Done));
        }

        [Test]
        public void TakenKeySwaps()
        {
            var bindings = new Bindings();
            RebindOutcome outcome = bindings.Rebind(Keyboard, GameAction.Interact, InputSource.Of(GameKey.Q));
            Assert.That(outcome, Is.EqualTo(RebindOutcome.Swapped));
            Assert.That(bindings.Primary(Keyboard, GameAction.Interact), Is.EqualTo(InputSource.Of(GameKey.Q)));
            Assert.That(bindings.Primary(Keyboard, GameAction.SwitchGun), Is.EqualTo(InputSource.Of(GameKey.E)));
        }

        [TestCase(GameKey.Enter)]
        [TestCase(GameKey.Escape)]
        [TestCase(GameKey.LeftShift)]
        public void ReservedKeysAreRefused(GameKey key)
        {
            var bindings = new Bindings();
            Assert.That(bindings.Rebind(Keyboard, GameAction.Dodge, InputSource.Of(key)), Is.EqualTo(RebindOutcome.Reserved));
            Assert.That(bindings.Primary(Keyboard, GameAction.Dodge), Is.EqualTo(InputSource.Of(GameKey.Space)));
        }

        [Test]
        public void SwapNeverGivesEscapeAway()
        {
            var bindings = new Bindings();
            Assert.That(bindings.Rebind(Keyboard, GameAction.Pause, InputSource.Of(GameKey.Q)), Is.EqualTo(RebindOutcome.Reserved));
            Assert.That(bindings.Primary(Keyboard, GameAction.SwitchGun), Is.EqualTo(InputSource.Of(GameKey.Q)));
        }

        [Test]
        public void PadButtonDoesNotFitKeyboard()
        {
            var bindings = new Bindings();
            RebindOutcome outcome = bindings.Rebind(Keyboard, GameAction.Dodge, InputSource.Of(PadButtons.A));
            Assert.That(outcome, Is.EqualTo(RebindOutcome.NotPossible));
        }

        [Test]
        public void WriteAndReadKeepsChanges()
        {
            var bindings = new Bindings();
            bindings.Rebind(Keyboard, GameAction.PrevItem, InputSource.Of(GameKey.Y));
            bindings.Rebind(Keyboard, GameAction.Interact, InputSource.Of(GameKey.Q));
            bindings.Rebind(DeviceKind.Gamepad, GameAction.Dodge, InputSource.Of(PadButtons.LeftTrigger));
            var data = new List<KeyValuePair<string, string>>();
            bindings.Write(data);

            var problems = new List<string>();
            var copy = new Bindings();
            copy.Read(data, problems);
            Assert.That(problems, Is.Empty);
            foreach (GameAction action in Enum.GetValues(typeof(GameAction)))
            {
                Assert.That(copy.Primary(Keyboard, action), Is.EqualTo(bindings.Primary(Keyboard, action)));
                Assert.That(copy.Primary(DeviceKind.Gamepad, action), Is.EqualTo(bindings.Primary(DeviceKind.Gamepad, action)));
            }
        }

        [TestCase("KeyboardMouse.Dodge", "key:Quatsch")]
        [TestCase("KeyboardMouse.Dodge", "key:12")]
        [TestCase("KeyboardMouse.Dodge", "key:Enter")]
        [TestCase("KeyboardMouse.Dodge", "key:W")]
        [TestCase("KeyboardMouse.Tanzen", "key:T")]
        public void BadDataIsReportedAndFallsBackToDefault(string name, string value)
        {
            var bindings = new Bindings();
            var problems = new List<string>();
            bindings.Read(new[] { new KeyValuePair<string, string>(name, value) }, problems);
            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(bindings.Primary(Keyboard, GameAction.Dodge), Is.EqualTo(InputSource.Of(GameKey.Space)));
        }

        [Test]
        public void KeySetHoldsEveryKeySeparately()
        {
            foreach (GameKey key in Enum.GetValues(typeof(GameKey)))
            {
                var keys = new KeySet();
                keys.Set(key, true);
                foreach (GameKey other in Enum.GetValues(typeof(GameKey)))
                {
                    Assert.That(keys.Has(other), Is.EqualTo(other == key && key != GameKey.None), key + " / " + other);
                }
            }
        }
    }
}
