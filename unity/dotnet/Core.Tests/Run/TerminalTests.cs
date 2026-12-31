using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Run;
using NeonFrost.Core.Systems;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Run
{
    /// <summary>Prüft die Auswahl am Terminal: welche Funktion wann zur Wahl steht und was jede tut.</summary>
    public sealed class TerminalTests
    {
        private static readonly PlayerCommand Switch = Inputs.Press(Buttons.NextHack);

        [Test]
        public void WithoutAnotherUseThereIsNoChoice()
        {
            TestWorld world = AtTerminal(out Prop terminal);
            Assert.That(TerminalService.HasChoice(world.Context, terminal), Is.False);
            Tap(world, Switch);
            Assert.That(KeyOf(world, terminal), Is.EqualTo("stations.terminal"));
        }

        [Test]
        public void DoorsOpenOnlyWhenChosen()
        {
            var world = new TestWorld(
                "##########",
                "#.A1...L.#",
                "#B.....###",
                "##########");
            Prop terminal = RunWorlds.AddProp(world, "terminal", world.Spot('1'));
            world.Step(2);
            Assert.That(TerminalService.HasChoice(world.Context, terminal), Is.True);
            Tap(world, Switch);
            Assert.That(KeyOf(world, terminal), Is.EqualTo("stations.terminal_doors"));
            int credits = world.Context.Run.Credits;
            Assert.That(world.StepUntil(() => terminal.State.IsUsed, 5f, RunWorlds.HoldUse), Is.True);
            Assert.That(world.Floor.Doors[0].State.IsLocked, Is.False);
            Assert.That(world.Context.Run.Credits, Is.GreaterThan(credits), "Credits gibt es bei jeder Funktion.");
        }

        [Test]
        public void SwitchingStartsTheHoldAnew()
        {
            TestWorld world = AtTerminal(out Prop terminal);
            Hunt(world, 1);
            world.Step(30, RunWorlds.HoldUse);
            Assert.That(world.Big.Interaction.HeldSeconds, Is.GreaterThan(0.3f));
            world.Step(1, Inputs.Press(Buttons.Interact | Buttons.NextHack));
            Assert.That(world.Big.Interaction.HeldSeconds, Is.Zero);
            Assert.That(world.StepUntil(() => terminal.State.IsUsed, 5f, RunWorlds.HoldUse), Is.False, "Erst loslassen.");
            world.Step(2);
            Assert.That(world.StepUntil(() => terminal.State.IsUsed, 5f, RunWorlds.HoldUse), Is.True);
        }

        [Test]
        public void TurretsFightForTheBrothers()
        {
            TestWorld world = AtTerminal(out Prop terminal);
            Prop turret = RunWorlds.AddProp(world, "turret", world.Spot('2'));
            turret.State.OffLeft = 100f;
            Tap(world, Switch);
            Assert.That(KeyOf(world, terminal), Is.EqualTo("stations.terminal_turrets"));
            Assert.That(world.StepUntil(() => terminal.State.IsUsed, 5f, RunWorlds.HoldUse), Is.True);
            Assert.That(turret.State.AllyLeft, Is.EqualTo(world.Context.Tuning.Terminal.TurretSeconds).Within(0.1f));
        }

        [TestCase(1, 0)]
        [TestCase(3, 2)]
        public void DeletingTheFileCostsExactlyOneStar(int stars, int expected)
        {
            TestWorld world = AtTerminal(out Prop terminal);
            Hunt(world, stars);
            Choose(world, TerminalProgram.Records);
            Assert.That(world.StepUntil(() => terminal.State.IsUsed, 5f, RunWorlds.HoldUse), Is.True);
            Assert.That(world.Context.Run.Wanted.Stars, Is.EqualTo(expected));
        }

        [Test]
        public void TheFalseSignalSendsThePoliceFarAway()
        {
            TestWorld world = AtTerminal(out Prop terminal);
            Hunt(world, 1);
            PoliceKnowledge.Remember(world.Context, world.Big.Pos, 10f);
            Choose(world, TerminalProgram.Decoy);
            Assert.That(world.StepUntil(() => terminal.State.IsUsed, 5f, RunWorlds.HoldUse), Is.True);
            Vec2 searched = PoliceKnowledge.SearchPos(world.Context);
            Assert.That(searched.X, Is.GreaterThan(world.Floor.Map.Bounds.Center.X));
            Assert.That(world.Events.Any(e => e.Kind == SimEventKind.Notice && e.Key == "run.terminal_decoy"), Is.True);
        }

        [Test]
        public void SmallChoosesForHimselfAndANewFloorForgets()
        {
            TestWorld world = AtTerminal(out Prop terminal);
            Hunt(world, 1);
            Core.Services.MotionService.Teleport(world.Small, world.Big.Pos);
            world.Step(2);
            world.Step(1, default, Switch);
            Assert.That(world.Small.Interaction.Program, Is.Not.EqualTo(TerminalProgram.Sensors));
            Assert.That(world.Big.Interaction.Program, Is.EqualTo(TerminalProgram.Sensors));
            Assert.That(new TestWorld("####", "#AB#", "####").Small.Interaction.Program, Is.EqualTo(TerminalProgram.Sensors));
        }

        private static TestWorld AtTerminal(out Prop terminal)
        {
            TestWorld world = RunWorlds.Room();
            terminal = RunWorlds.AddProp(world, "terminal", world.Spot('1'));
            world.Step(2);
            return world;
        }

        private static void Hunt(TestWorld world, int stars)
        {
            world.Context.Run.Wanted.Stars = stars;
            world.Context.Run.Wanted.Heat = world.Context.Tuning.Wanted.StarHeat[stars - 1];
            world.Context.Run.Wanted.ChaseLeft = 100f;
        }

        private static void Choose(TestWorld world, TerminalProgram program)
        {
            for (int i = 0; i < 5 && world.Big.Interaction.Program != program; i++)
            {
                Tap(world, Switch);
            }

            Assert.That(world.Big.Interaction.Program, Is.EqualTo(program));
        }

        private static void Tap(TestWorld world, PlayerCommand command)
        {
            world.Step(1, command);
            world.Step(1);
        }

        private static string KeyOf(TestWorld world, Prop terminal)
        {
            return StationDevices.TryOffer(world.Context, world.Big, terminal, out ServiceOffer offer) ? offer.TextKey : "";
        }
    }
}
