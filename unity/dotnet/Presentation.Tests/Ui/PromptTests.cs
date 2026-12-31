using System.Collections.Generic;
using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Presentation.App;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Hud;
using NeonFrost.Presentation.Input;
using NUnit.Framework;

namespace NeonFrost.Presentation.Tests.Ui
{
    /// <summary>Prüft die Aktionszeile: Bei jedem Fund und jeder Ware steht, was es ist, was es kostet und warum es nicht geht.</summary>
    public sealed class PromptTests
    {
        private const int Price = 120;

        private static ContentDb Content => TestContent.Real;

        private GameSession _session;
        private Pickup _pickup;

        [SetUp]
        public void SetUp()
        {
            _session = GameSession.StartRun(Content, new RunSetup(3, "tank", "runner"));
            _session.Floor.PickupList.Clear();
        }

        [Test]
        public void EveryThingOnTheGroundHasItsName()
        {
            foreach ((string item, string mod, string name) in Things())
            {
                Put(item, mod, 0);
                string line = Paint();
                Assert.That(line, Does.Contain(name));
                Assert.That(line.Split('\n')[0], Does.Not.Contain("Credits"));
            }
        }

        [Test]
        public void EveryWareShowsNameAndPriceEvenWhenItIsTooExpensive()
        {
            foreach (int credits in new[] { 0, 1000 })
            {
                _session.Run.Credits = credits;
                foreach ((string item, string mod, string name) in Things())
                {
                    Put(item, mod, Price);
                    string line = Paint();
                    Assert.That(line, Does.Contain(name));
                    Assert.That(line, Does.Contain(Price + " Credits"));
                    Assert.That(Preview.Interaction(_session, _session.Floor.Players[0]).Refusal.Length > 0 || credits > 0, Is.True);
                }
            }
        }

        private static IEnumerable<(string, string, string)> Things()
        {
            return Content.Weapons.All.Where(weapon => weapon.ShopPriceCredits > 0).Select(weapon => (weapon.Id, "", weapon.Name))
                .Concat(Content.Items.All.Select(item => (item.Id, "", item.Name)))
                .Concat(Content.Mods.All.Select(mod => (PickupKeys.Mod, mod.Id, mod.Name)));
        }

        private void Put(string item, string mod, int price)
        {
            Vec2 pos = _session.Floor.Players[0].Pos;
            _session.Floor.PickupList.Clear();
            _pickup = new Pickup(_session.Floor.NextId(), item) { Pos = pos, PrevPos = pos, Amount = 1, Mod = mod, PriceCredits = price };
            _session.Floor.PickupList.Add(_pickup);
        }

        // Nur die Aktionszeile, ohne das übrige HUD; sie muss in ihr Feld passen.
        private string Paint()
        {
            var texts = new UiTexts(Content);
            var keys = new KeyNames(texts, new AppSettings(Content));
            var seats = new DeviceSeats();
            seats.AssignKeyboard(0);
            var plan = new FramePlan();
            plan.View(0).Center = _pickup.Pos;
            var input = new HudInput { Session = _session, Plan = plan, Seats = seats, Events = System.Array.Empty<SimEvent>() };
            new PromptPainter(texts, keys, new PickupNames(Content, texts))
                .Paint(plan.Ui, _session.Floor.Players[0], input, new HudBlockers());
            TextTests.Check(plan.Ui, _pickup.Item + " " + _pickup.Mod);
            return string.Join("\n", plan.Ui.Where(item => item.Kind == UiKind.Text).Select(item => item.Content));
        }
    }
}
