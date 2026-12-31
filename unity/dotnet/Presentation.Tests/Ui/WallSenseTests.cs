using System.Collections.Generic;
using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Hud;
using NUnit.Framework;

namespace NeonFrost.Presentation.Tests.Ui
{
    /// <summary>Prüft das Versprechen des Netzläufers: Er sieht nahe Gegner durch Wände, und nur er.</summary>
    public sealed class WallSenseTests
    {
        private GameSession _session;
        private Player _hacker;
        private Npc _foe;

        [SetUp]
        public void SetUp()
        {
            _session = GameSession.StartRun(TestContent.Real, new RunSetup(3, "tank", "hacker"));
            _hacker = _session.Floor.PlayerOf(BrotherId.Small);
            _foe = _session.Floor.NpcList.First(npc => npc.Enemy != null && npc.Faction == Faction.Gang);
            _session.Floor.NpcList.RemoveAll(npc => npc != _foe);
            _foe.Brain.IsProvoked = true;
            Assert.That(PutBehindWall(), Is.True, "Um den Start der Karte steht keine Wand.");
        }

        [Test]
        public void OnlyHisViewShowsFoesBehindWalls()
        {
            Assert.That(CountLines(ViewPlan.BothBrothers), Is.EqualTo(4));
            Assert.That(CountLines((int)BrotherId.Small), Is.EqualTo(4));
            Assert.That(CountLines((int)BrotherId.Big), Is.Zero, "Der Panzer spürt nichts durch Wände.");
        }

        [Test]
        public void AFoeInSightNeedsNoFrame()
        {
            _foe.Pos = _hacker.Pos + new Vec2(0f, 4f);
            Assert.That(CountLines(ViewPlan.BothBrothers), Is.Zero);
        }

        private bool PutBehindWall()
        {
            for (int i = 0; i < 400; i++)
            {
                _foe.Pos = _hacker.Pos + Vec2.FromAngle(i * 0.7f) * (80f + i % 20 * 10f);
                if (Preview.SensesThroughWall(_session, _hacker, _foe))
                {
                    return true;
                }
            }

            return false;
        }

        private int CountLines(int brother)
        {
            var plan = new FramePlan();
            plan.View(0).Center = _hacker.Pos;
            plan.View(0).Brother = brother;
            var ui = new List<UiItem>();
            new WallSense().Paint(ui, plan.View(0), new HudInput { Session = _session, Plan = plan }, new HudBlockers());
            return ui.Count;
        }
    }
}
