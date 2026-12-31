using System.Collections.Generic;
using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs.Levels;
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
    /// <summary>Prüft, dass jeder Dienst vor dem Bezahlen sagt, was er bringt, was er kostet und wie viel noch fehlt.</summary>
    public sealed class ServicePromptTests
    {
        [Test]
        public void ServicesNameEffectAndPriceAndHowMuchIsMissing()
        {
            var seen = new HashSet<StationKind>();
            for (int floor = 1; floor <= 9; floor++)
            {
                GameSession session = GameSession.StartRun(TestContent.Real, new RunSetup(3, "tank", "runner", startFloor: floor));
                Player big = session.Floor.PlayerOf(BrotherId.Big);
                session.Floor.PickupList.Clear();
                big.Health = 10f;
                foreach (Station station in session.Floor.Stations.All)
                {
                    if (!(session.Floor.FindActor(station.NpcId) is Npc npc) || !TryEffect(station.Level.Kind, out string effect))
                    {
                        continue;
                    }

                    big.Pos = npc.Pos + new Vec2(0f, 40f);
                    session.Run.Credits = 0;
                    string poor = PromptOf(session, big);
                    if (!poor.Contains(effect))
                    {
                        continue; // Eine Theke oder ein anderes Ziel liegt näher.
                    }

                    Assert.That(poor, Does.Contain("Es fehlen "));
                    session.Run.Credits = 100000;
                    Assert.That(PromptOf(session, big), Does.Contain(effect).And.Contain(" Credits)").And.Not.Contain("fehlen"));
                    seen.Add(station.Level.Kind);
                }
            }

            Assert.That(seen, Does.Contain(StationKind.Doc));
            Assert.That(seen.Count, Is.GreaterThan(1), string.Join(", ", seen));
        }

        private static bool TryEffect(StationKind kind, out string effect)
        {
            effect = kind == StationKind.Doc ? "wieder volles Leben" : kind == StationKind.Bar ? "+25 Leben, 30 s lang 40 % mehr Schaden"
                : kind == StationKind.Armorer ? "+60 Schild, höchstens 120"
                : kind == StationKind.Mercenary ? "kämpft auf dieser Ebene mit" : "";
            return effect.Length > 0;
        }

        private static string PromptOf(GameSession session, Player player)
        {
            var texts = new UiTexts(TestContent.Real);
            var keys = new KeyNames(texts, new AppSettings(TestContent.Real));
            var plan = new FramePlan();
            plan.View(0).Center = player.Pos;
            var seats = new DeviceSeats();
            seats.AssignKeyboard(0);
            var input = new HudInput { Session = session, Plan = plan, Seats = seats, Events = System.Array.Empty<SimEvent>() };
            var ui = new List<UiItem>();
            new PromptPainter(texts, keys, new PickupNames(TestContent.Real, texts)).Paint(ui, player, input, new HudBlockers());
            TextTests.Check(ui, "Dienst");
            return string.Concat(ui.Where(item => item.Kind == UiKind.Text).Select(item => item.Content));
        }
    }
}
