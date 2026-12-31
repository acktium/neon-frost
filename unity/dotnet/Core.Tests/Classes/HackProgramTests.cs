using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Classes
{
    /// <summary>Prüft die vier Hacks des Netzläufers: Durchschalten, Wirkung je Zielart, Folgen und Aufschläge.</summary>
    public sealed class HackProgramTests
    {
        private const string Hacker = "hacker";

        private static readonly string[] Hall = { "############", "#..........#", "#A........B#", "#..........#", "############" };

        [Test]
        public void KeyCyclesThroughAllFourAndEachBrotherHasHisOwn()
        {
            TestWorld world = GearWorld.Of(Hacker, Hall);
            foreach (HackProgram expected in new[] { HackProgram.Short, HackProgram.Overheat, HackProgram.Reset, HackProgram.Takeover })
            {
                world.Step(1, Next(world));
                Assert.That(world.Big.Ability.HackProgram, Is.EqualTo(expected));
                Assert.That(world.Events.Last(e => e.Kind == SimEventKind.HackChanged).Amount, Is.EqualTo((float)expected));
                world.Step();
            }

            world.Step(1, Next(world));
            Assert.That(world.Big.Ability.HackProgram, Is.EqualTo(HackProgram.Short));
            Assert.That(world.Small.Ability.HackProgram, Is.EqualTo(HackProgram.Takeover));
        }

        [Test]
        public void SwitchingWorksWhileCoolingButNotOnTheGround()
        {
            TestWorld world = GearWorld.Of(Hacker, Hall);
            world.Big.Ability.CooldownLeft = 5f;
            world.Step(1, Next(world));
            Assert.That(world.Big.Ability.HackProgram, Is.EqualTo(HackProgram.Short));
            world.Big.Health = 0f;
            world.Step();
            world.Step(1, Next(world));
            Assert.That(world.Big.Ability.HackProgram, Is.EqualTo(HackProgram.Short));
        }

        [Test]
        public void KeyStillSwitchesTheHackAtATerminalWithoutChoice()
        {
            TestWorld world = GearWorld.Of(Hacker, Hall);
            Prop terminal = GearWorld.AddProp(world, "terminal", world.Big.Pos + Vec2.Right * 40f);
            world.Step(2);
            Assert.That(TerminalService.TerminalOf(world.Context, world.Big), Is.SameAs(terminal));
            Assert.That(TerminalService.HasChoice(world.Context, terminal), Is.False);
            world.Step(1, Next(world));
            Assert.That(world.Big.Ability.HackProgram, Is.EqualTo(HackProgram.Short));
        }

        [Test]
        public void AtATerminalWithAChoiceTheKeyOnlySwitchesTheTerminal()
        {
            TestWorld world = GearWorld.Of(Hacker, Hall);
            Prop terminal = GearWorld.AddProp(world, "terminal", world.Big.Pos + Vec2.Right * 40f);
            GearWorld.AddProp(world, "turret", world.Big.Pos + Vec2.Right * 250f).State.OffLeft = 100f;
            world.Step(2);
            Assert.That(TerminalService.HasChoice(world.Context, terminal), Is.True);
            world.Step(1, Next(world));
            Assert.That(world.Big.Interaction.Program, Is.EqualTo(TerminalProgram.Turrets));
            Assert.That(world.Big.Ability.HackProgram, Is.EqualTo(HackProgram.Takeover), "Eine Taste, eine Wirkung.");
        }

        [Test]
        public void OtherClassesIgnoreTheKey()
        {
            TestWorld world = GearWorld.Of("tank", Hall);
            world.Step(1, Next(world));
            Assert.That(world.CountEvents(SimEventKind.HackChanged), Is.Zero);
        }

        [Test]
        public void ChoiceSurvivesTheElevator()
        {
            TestWorld world = GearWorld.Of(Hacker, Hall);
            world.Big.Ability.HackProgram = HackProgram.Reset;
            Assert.That(LoadoutService.Store(world.Big).HackProgram, Is.EqualTo(HackProgram.Reset));
            Player next = LoadoutService.Restore(world.Context, LoadoutService.Store(world.Big), world.Big.Pos);
            Assert.That(next.Ability.HackProgram, Is.EqualTo(HackProgram.Reset));
        }

        [Test]
        public void ChoiceSurvivesSavingAndOldSavesStartWithTakeover()
        {
            GameSession session = GameSession.StartRun(TestContent.Real, new RunSetup(3, Hacker, Hacker));
            session.Context.Floor.PlayerList[1].Ability.HackProgram = HackProgram.Overheat;
            session.Context.Floor.Outcome = FloorOutcome.Completed;
            session.Step(default);
            string text = session.CreateSave().Text;
            Assert.That(text, Does.Contain("\"hackProgram\": \"overheat\""));
            Assert.That(SaveGame.TryRead(TestContent.Real, text, out SaveGame save, out ProblemList problems), Is.True, problems.Format());
            Assert.That(GameSession.Resume(TestContent.Real, save).CreateSave().Text, Is.EqualTo(text));

            string old = System.Text.RegularExpressions.Regex.Replace(text, "\"hackProgram\": \"[a-z]+\",\\s*", "");
            Assert.That(old, Does.Not.Contain("hackProgram"));
            Assert.That(SaveGame.TryRead(TestContent.Real, old, out save, out problems), Is.True, problems.Format());
        }

        [TestCase(HackProgram.Takeover, "jamStunSeconds", false)]
        [TestCase(HackProgram.Short, "shortStunSeconds", true)]
        [TestCase(HackProgram.Overheat, "heatStunSeconds", true)]
        [TestCase(HackProgram.Reset, "resetStunSeconds", false)]
        public void PersonIsStunnedAsLongAsTheTextSays(HackProgram program, string stun, bool hurts)
        {
            TestWorld world = GearWorld.Of(Hacker, Hall);
            Npc npc = GearWorld.AddNpc(world, "thug", world.Big.Pos + Vec2.Right * 200f);
            world.MakeFight(npc, world.Big);
            Cast(world, program, npc.Pos);
            Assert.That(npc.Status.Left(StatusKind.Stunned), Is.EqualTo(Value("figures." + stun)).Within(0.06f));
            Assert.That(npc.Health < npc.MaxHealth, Is.EqualTo(hurts));
            Assert.That(npc.Status.Has(StatusKind.Burning), Is.EqualTo(program == HackProgram.Overheat));
            Assert.That(npc.IsAlly, Is.False);
            bool forgets = program == HackProgram.Takeover || program == HackProgram.Reset;
            Assert.That(npc.Brain.TargetId, Is.EqualTo(forgets ? 0 : world.Big.Id));
            if (forgets)
            {
                Assert.That(npc.Brain.Mood, Is.EqualTo(NpcMood.Search));
            }
        }

        [TestCase(HackProgram.Reset)]
        [TestCase(HackProgram.Takeover)]
        public void AHarmlessHackStillAngersThePeaceful(HackProgram program)
        {
            TestWorld world = GearWorld.Of(Hacker, Hall);
            Npc npc = GearWorld.AddNpc(world, "thug", world.Big.Pos + Vec2.Right * 200f);
            Assert.That(FactionRules.IsHostileToBrothers(world.Context, npc), Is.False, "Gegenprobe");
            Cast(world, program, npc.Pos);
            Assert.That(npc.Health, Is.EqualTo(npc.MaxHealth));
            Assert.That(FactionRules.IsHostileToBrothers(world.Context, npc), Is.True);
        }

        [Test]
        public void OnlyTakeoverTurnsARobot([Values] HackProgram program)
        {
            TestWorld world = GearWorld.Of(Hacker, Hall);
            Npc robot = GearWorld.AddNpc(world, "elfbot", world.Big.Pos + Vec2.Right * 200f);
            Cast(world, program, robot.Pos);
            Assert.That(robot.IsAlly, Is.EqualTo(program == HackProgram.Takeover));
        }

        [Test]
        public void ImmuneBossRefusesAPureStunButTakesTheShock()
        {
            TestWorld world = GearWorld.Of(Hacker, Hall);
            Npc boss = GearWorld.AddNpc(world, world.Context.Content.Bosses.Ids.First(), world.Big.Pos + Vec2.Right * 200f);
            boss.Status.StunImmunityLeft = 5f;
            Cast(world, HackProgram.Reset, boss.Pos);
            Assert.That(world.Events.Last(e => e.Kind == SimEventKind.Refused).Key, Is.EqualTo("refusals.boss_immune"));
            Assert.That(world.Big.Ability.Memory, Is.EqualTo(world.Big.Ability.MemoryMax));
            Assert.That(world.Big.Ability.CooldownLeft, Is.Zero);
            Cast(world, HackProgram.Short, boss.Pos);
            Assert.That(world.Big.Ability.CooldownLeft, Is.GreaterThan(0f));
            Assert.That(boss.IsAlly, Is.False);
        }

        [Test]
        public void TakenTurretRestsAfterwards()
        {
            TestWorld world = GearWorld.Of(Hacker, Hall);
            Prop turret = AddProp(world, "turret");
            Cast(world, HackProgram.Takeover, turret.Pos);
            turret.State.AllyLeft = 0.01f;
            world.Step(2);
            Assert.That(turret.State.AllyLeft, Is.Zero);
            Assert.That(turret.State.OffLeft, Is.EqualTo(Value("devices.turretRestSeconds")).Within(0.05f));
        }

        [TestCase("turret", HackProgram.Short, "devices.shortOffSeconds")]
        [TestCase("turret", HackProgram.Reset, "devices.resetOffSeconds")]
        [TestCase("camera", HackProgram.Short, "devices.shortOffSeconds")]
        [TestCase("camera", HackProgram.Reset, "devices.resetOffSeconds")]
        public void WatchersGoOffAndAreNoTargetUntilTheyReturn(string kind, HackProgram program, string field)
        {
            TestWorld world = GearWorld.Of(Hacker, Hall);
            Prop prop = AddProp(world, kind);
            Cast(world, program, prop.Pos);
            Assert.That(prop.State.OffLeft, Is.EqualTo(Value(field)).Within(0.05f));
            world.Step(1, Inputs.AimAt(prop.Pos));
            Assert.That(world.Big.Ability.HackKind, Is.EqualTo(HackTargetKind.None));
        }

        [TestCase("turret", "devices.turretHeatDamage")]
        [TestCase("camera", "devices.cameraHeatDamage")]
        [TestCase("generator", "devices.generatorHeatDamage")]
        public void OverheatDamagesDevices(string kind, string field)
        {
            TestWorld world = GearWorld.Of(Hacker, Hall);
            Prop prop = AddProp(world, kind);
            Cast(world, HackProgram.Overheat, prop.Pos);
            Assert.That(prop.Health, Is.EqualTo(System.MathF.Max(0f, prop.Def.Health - Value(field))));
            Assert.That(prop.IsDestroyed, Is.EqualTo(kind == "camera"), "Der Text sagt es so an.");
        }

        [Test]
        public void GeneratorPaysOnceAndOnlyTakeover()
        {
            TestWorld world = GearWorld.Of(Hacker, Hall);
            Prop generator = AddProp(world, "generator");
            Cast(world, HackProgram.Takeover, generator.Pos);
            float credits = Value("devices.generatorCredits") + Value("devices.generatorCreditsPerFloor") * world.Floor.Number;
            Assert.That(world.Floor.PickupList.Single().Amount, Is.EqualTo((int)credits));
            world.Step(1, Inputs.AimAt(generator.Pos));
            Assert.That(world.Big.Ability.HackKind, Is.EqualTo(HackTargetKind.None));
            world.Big.Ability.HackProgram = HackProgram.Short;
            world.Step(1, Inputs.AimAt(generator.Pos));
            Assert.That(world.Big.Ability.HackKind, Is.EqualTo(HackTargetKind.Generator));
        }

        [Test]
        public void MainframeKeepsItsDataUnlessDrained([Values] HackProgram program)
        {
            TestWorld world = GearWorld.Of(Hacker, Hall);
            Prop mainframe = AddProp(world, "mainframe");
            Prop camera = GearWorld.AddProp(world, "camera", world.Big.Pos + new Vec2(200f, 60f));
            Cast(world, program, mainframe.Pos);
            bool drains = program == HackProgram.Takeover || program == HackProgram.Reset;
            Assert.That(mainframe.State.IsUsed, Is.EqualTo(drains));
            Assert.That(camera.State.OffLeft > 0f, Is.EqualTo(!drains));
            Assert.That(world.Floor.Alarm.IsActive, Is.EqualTo(program != HackProgram.Short));
        }

        [Test]
        public void MainframeWithoutWatchersIsNoTargetForDisturbing()
        {
            TestWorld world = GearWorld.Of(Hacker, Hall);
            Prop mainframe = AddProp(world, "mainframe");
            world.Big.Ability.HackProgram = HackProgram.Short;
            world.Step(1, Inputs.AimAt(mainframe.Pos));
            Assert.That(world.Big.Ability.HackKind, Is.EqualTo(HackTargetKind.None));
        }

        [Test]
        public void TerminalGivesCreditsAndBlindsTheNeighbourhood()
        {
            TestWorld world = GearWorld.Of(Hacker, Hall);
            Prop terminal = AddProp(world, "terminal");
            Prop camera = GearWorld.AddProp(world, "camera", world.Big.Pos + new Vec2(200f, 60f));
            Cast(world, HackProgram.Reset, terminal.Pos);
            Assert.That(world.Floor.PickupList.Single().Amount,
                Is.InRange((int)Value("devices.terminalCreditsMin"), (int)Value("devices.terminalCreditsMax")));
            Assert.That(camera.State.OffLeft, Is.EqualTo(Value("devices.terminalOffSeconds")).Within(0.05f));
        }

        [TestCase("safe")]
        [TestCase("atm")]
        [TestCase("vending")]
        public void RiskIsAnnouncedExactlyWhenItComes(string kind)
        {
            foreach (HackProgram program in new[] { HackProgram.Takeover, HackProgram.Short, HackProgram.Overheat, HackProgram.Reset })
            {
                TestWorld world = GearWorld.Of(Hacker, Hall);
                Prop prop = AddProp(world, kind);
                world.Big.Ability.HackProgram = program;
                world.Step(1, Inputs.AimAt(prop.Pos));
                bool isRisky = world.Big.Ability.IsHackRisky;
                Assert.That(isRisky, Is.EqualTo(program == HackProgram.Overheat || program == HackProgram.Short && kind != "vending"));
                world.Step(1, GearWorld.Ability(prop.Pos));
                Assert.That(world.Floor.Alarm.IsActive, Is.EqualTo(isRisky && kind != "vending"), kind + " " + program);
                Assert.That(prop.State.IsUsed, Is.True);
            }
        }

        [Test]
        public void StrongProgramsCostMoreOnFigures()
        {
            TestWorld world = GearWorld.Of(Hacker, Hall);
            Npc npc = GearWorld.AddNpc(world, "thug", world.Big.Pos + Vec2.Right * 200f);
            float person = Value("memoryCosts.person");
            Assert.That(CostOf(world, HackProgram.Short, npc.Pos), Is.EqualTo(person));
            Assert.That(CostOf(world, HackProgram.Overheat, npc.Pos), Is.EqualTo(person));
            Assert.That(CostOf(world, HackProgram.Reset, npc.Pos), Is.EqualTo(person + Value("memoryCosts.surcharge")));
            Assert.That(CostOf(world, HackProgram.Takeover, npc.Pos), Is.EqualTo(person + Value("memoryCosts.surcharge")));
        }

        private static float CostOf(TestWorld world, HackProgram program, Vec2 aim)
        {
            world.Big.Ability.HackProgram = program;
            world.Step(1, Inputs.AimAt(aim));
            return world.Big.Ability.HackCost;
        }

        private static void Cast(TestWorld world, HackProgram program, Vec2 aim)
        {
            world.Big.Ability.HackProgram = program;
            world.Step(1, GearWorld.Ability(aim));
        }

        private static Prop AddProp(TestWorld world, string kind)
        {
            return GearWorld.AddProp(world, kind, world.Big.Pos + Vec2.Right * 200f);
        }

        private static PlayerCommand Next(TestWorld world)
        {
            return Inputs.AimAt(world.Big.Pos + Vec2.Right * 100f, pressed: Buttons.NextHack);
        }

        private static float Value(string field)
        {
            return GearWorld.AbilityValue(Hacker, field);
        }
    }
}
