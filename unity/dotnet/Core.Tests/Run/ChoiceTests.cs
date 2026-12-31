using System.Collections.Generic;
using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Run
{
    /// <summary>Prüft, was die Brüder wählen dürfen: Implantat mit Rücknahme, Antippen, Trefferstopp, und was Verlassen kostet.</summary>
    public sealed class ChoiceTests
    {
        private static ContentDb Content => TestContent.Real;

        [Test]
        public void ImplantCanBeTakenBackUntilLeaving()
        {
            GameSession session = AtRest("hp", "speed");
            Assert.That(session.Execute(RunCommand.ChooseMod(BrotherId.Big, "hp")).IsDone, Is.True);
            Assert.That(session.Run.LoadoutOf(BrotherId.Big).Mods, Is.Empty, "erst beim Aufbruch");
            Assert.That(session.Execute(RunCommand.UndoMod(BrotherId.Big)).IsDone, Is.True);
            Assert.That(session.Execute(RunCommand.UndoMod(BrotherId.Big)).IsDone, Is.False);
            Assert.That(session.Execute(RunCommand.ChooseMod(BrotherId.Big, "speed")).IsDone, Is.True);
            session.Execute(RunCommand.FinishRest());
            Assert.That(session.Run.LoadoutOf(BrotherId.Big).Mods, Is.EqualTo(new[] { "speed" }));
            Assert.That(session.Run.Statistics.Implants, Is.EqualTo(1));
        }

        [Test]
        public void EffectsOnTheCardMatchTheNextFloor()
        {
            foreach (ClassDef playable in Content.Classes.All)
            {
                foreach (ModDef mod in Content.Mods.All)
                {
                    GameSession session = AtRest(playable.Id, new[] { mod.Id });
                    IReadOnlyList<ModEffect> effects = ModEffects.Of(session, BrotherId.Big, mod.Id);
                    session.Execute(RunCommand.ChooseMod(BrotherId.Big, mod.Id));
                    session.Execute(RunCommand.FinishRest());
                    Player player = session.Floor.PlayerOf(BrotherId.Big);
                    string place = playable.Id + " mit " + mod.Id;
                    foreach (ModEffect effect in effects)
                    {
                        Assert.That(effect.After, Is.EqualTo(RealValue(session, player, effect)).Within(0.01f), place + ": " + effect.Kind);
                    }

                    Assert.That(player.MaxHealth,
                        Is.EqualTo(LoadoutStats.MaxHealthOf(Content, session.Run.LoadoutOf(BrotherId.Big))), place);
                }
            }

            GameSession tank = AtRest("tank", new[] { "hp" });
            ModEffect health = ModEffects.Of(tank, BrotherId.Big, "hp").Single();
            float start = Content.Classes["tank"].Health;
            Assert.That(health.Before, Is.EqualTo(start));
            Assert.That(health.After, Is.GreaterThan(start));
        }

        [Test]
        public void TapKeepsHelpingAndASecondTapStops()
        {
            TestWorld world = DownedBeside(new RunOptions(tapsToInteract: true));
            world.Step(30, RunWorlds.HoldUse);
            world.Step(20);
            float helped = world.Big.Interaction.HeldSeconds;
            Assert.That(helped, Is.GreaterThan(0.7f), "Loslassen bricht nicht ab.");
            world.Step(3, RunWorlds.HoldUse);
            Assert.That(world.Big.Interaction.HeldSeconds, Is.Zero, "Der zweite Druck bricht ab.");
            world.Step(30);
            Assert.That(world.Small.IsDowned, Is.True);
            RunWorlds.Use(world);
            Assert.That(world.StepUntil(() => !world.Small.IsDowned, 4f), Is.True);
            Assert.That(world.Big.Mode, Is.EqualTo(PlayerMode.Free));
        }

        [Test]
        public void HelpMakesRevivingFasterAndGivesMoreHealth()
        {
            foreach (BrotherId helper in new[] { BrotherId.Big, BrotherId.Small })
            {
                TestWorld world = DownedBeside(new RunOptions(reviveSecondsFactor: 0.5f, reviveHealthFactor: 1.5f), helper);
                Player down = helper == BrotherId.Big ? world.Small : world.Big;
                var tuning = world.Context.Tuning.Revive;
                PlayerCommand big = helper == BrotherId.Big ? RunWorlds.HoldUse : default;
                PlayerCommand small = helper == BrotherId.Small ? RunWorlds.HoldUse : default;
                Assert.That(world.StepUntil(() => !down.IsDowned, tuning.ReviveSeconds * 0.5f + 0.1f, big, small),
                    Is.True, helper.ToString());
                Assert.That(down.HealthFraction, Is.EqualTo(tuning.ReviveHealthFraction * 1.5f).Within(0.01f));
            }
        }

        [Test]
        public void HoldStaysTheDefault()
        {
            TestWorld world = DownedBeside(new RunOptions());
            RunWorlds.Use(world);
            world.Step(60);
            Assert.That(world.Big.Interaction.HeldSeconds, Is.Zero);
            Assert.That(world.Small.IsDowned, Is.True);
        }

        [TestCase(1f, true)]
        [TestCase(0f, false)]
        public void HitStopFollowsTheOption(float factor, bool isExpected)
        {
            TestWorld world = new TestWorld(new TestMap("########", "#A..B..#", "########"),
                options: new RunOptions(hitStopFactor: factor));
            NeonFrost.Core.Systems.HitStopSystem.Request(world.Context, 0.05f);
            Assert.That(world.Floor.HitStop.Left > 0f, Is.EqualTo(isExpected));
        }

        [TestCase(3, 2, false, LeaveCost.Nothing)]
        [TestCase(3, 2, true, LeaveCost.Chip)]
        [TestCase(3, 0, true, LeaveCost.Setback)]
        [TestCase(1, 0, true, LeaveCost.RunEnds)]
        public void AnnouncedCostOfLeavingIsWhatTheSaveSays(int floor, int chips, bool isDown, LeaveCost expected)
        {
            GameSession session = GameSession.StartRun(Content, new RunSetup(5, "tank", "runner", startFloor: floor));
            session.Run.Chips = chips;
            foreach (Player player in session.Floor.Players)
            {
                player.InvulnerableLeft = 0f;
                if (isDown)
                {
                    DamageService.Apply(session.Context, player, new HitRequest { Damage = 1e6f, Side = SourceSide.World });
                }
            }

            session.Step(default);
            session.Step(default);
            Assert.That(Preview.LeaveCostOf(session), Is.EqualTo(expected));
            SaveGame save = session.CreateSave();
            Assert.That(save == null, Is.EqualTo(expected == LeaveCost.RunEnds));
            Assert.That(save == null || save.Floor < floor, Is.EqualTo(expected >= LeaveCost.Setback));
        }

        [Test]
        public void SaveDescribesBothBrothers()
        {
            GameSession session = AtRest("hp");
            session.Run.LoadoutOf(BrotherId.Big).Health = 1f;
            SaveGame save = session.CreateSave();
            Assert.That(save.Brothers.Count, Is.EqualTo(2));
            Assert.That(save.Brothers[0].Health, Is.EqualTo(1f));
            float start = save.Brothers[0].StartHealth;
            session.Execute(RunCommand.FinishRest());
            Assert.That(session.Floor.Players[0].Health, Is.EqualTo(start));
        }

        private static float RealValue(GameSession session, Player player, in ModEffect effect)
        {
            switch (effect.Kind)
            {
                case ModEffectKind.MaxHealth:
                    return player.MaxHealth;
                case ModEffectKind.MaxShield:
                    return player.MaxShield;
                case ModEffectKind.Speed:
                    return PlayerStats.Of(session.Context, player, Stat.MoveSpeed, player.Class.SpeedPxPerSecond)
                        / player.Motion.WeaponSpeedFactor;
                case ModEffectKind.AbilityCooldown:
                    return PlayerStats.Of(session.Context, player, Stat.AbilityCooldown, player.Class.AbilityCooldownSeconds);
                case ModEffectKind.RollCooldown:
                    return PlayerStats.Of(session.Context, player, Stat.RollCooldown, Content.Tuning.Player.RollCooldownSeconds);
                case ModEffectKind.DamageTaken:
                    return HitRules.ArmorFactor(session.Context, player, default);
                default:
                    return effect.After;
            }
        }

        private static TestWorld DownedBeside(RunOptions options, BrotherId helper = BrotherId.Big)
        {
            TestWorld world = RunWorlds.Room();
            world.Context.Run.Options = options;
            MotionService.Teleport(world.Small, world.Spot('1'));
            world.Hit(helper == BrotherId.Big ? world.Small : world.Big, 100000f);
            return world;
        }

        private static GameSession AtRest(params string[] offers)
        {
            return AtRest("tank", offers);
        }

        private static GameSession AtRest(string big, string[] offers)
        {
            GameSession session = GameSession.StartRun(Content, new RunSetup(11, big, "runner"));
            session.Context.Floor.Outcome = FloorOutcome.Completed;
            session.Step(default);
            session.Run.Rest.OfferLists[0].Clear();
            session.Run.Rest.OfferLists[0].AddRange(offers);
            return session;
        }
    }
}
