using System.Linq;
using NeonFrost.Core.Abilities;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;
using NeonFrost.Core.Tests.Enemies;
using NeonFrost.Core.Tests.Run;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Systems
{
    /// <summary>
    /// Prüft, dass der Kern alles meldet, was die Anzeige erklären soll: Verstärkung in Stufen, Streife, Zeugen, Rückfall,
    /// Herkunft eines Klon-Chips, Tasten ohne Wirkung und die Leine.
    /// </summary>
    public sealed class HudSignalTests
    {
        [Test]
        public void ReinforcementReportsCallReminderAndArrival()
        {
            TestWorld world = SplitHall(4, isRestricted: true);
            CallReinforcement(world);
            AlarmTuning tuning = world.Context.Tuning.Alarm;
            SimEvent call = world.Events.First(happened => happened.Kind == SimEventKind.Reinforcement);
            Assert.That(call.Amount, Is.EqualTo(tuning.ReinforcementCount));
            Assert.That(call.Amount2, Is.EqualTo(tuning.ReinforcementEtaSeconds));
            bool hasArrived = world.StepUntil(() =>
            {
                world.Floor.Alarm.Left = 10f;
                return Stages(world).Contains("arrived");
            }, tuning.ReinforcementEtaSeconds + 6f);
            Assert.That(hasArrived, Is.True);
            Assert.That(Stages(world), Is.EqualTo(new[] { "soon", "arrived" }));
        }

        [Test]
        public void ReinforcementIsCalledOffWhenItGetsQuiet()
        {
            TestWorld world = SplitHall(4, isRestricted: true);
            CallReinforcement(world);
            world.Big.Ability.CloakLeft = 1000f;
            world.Floor.Alarm.Left = 0.05f;
            world.Step((int)(12f * Sim.TickRate));
            Assert.That(Stages(world), Is.EqualTo(new[] { "cancelled" }));
            Assert.That(world.Floor.Npcs, Is.Empty);
            Assert.That(world.Floor.Alarm.Reinforcements, Is.Zero, "Der Lärm zählt neu.");
        }

        [Test]
        public void SubmachineGunCallsAfterAboutNineSecondsAndQuietWeaponsNever()
        {
            FloorContext c = GameSession.StartRun(TestContent.Real, new RunSetup(1, "tank", "runner")).Context;
            c.Floor.NpcList.Clear();
            TileRect guarded = c.Floor.Level.Rooms.First(room => room.IsRestricted).Tiles;
            c.Floor.PlayerOf(BrotherId.Big).Pos = c.Map.CenterOf(guarded.X + guarded.Width / 2, guarded.Y + guarded.Height / 2);
            float seconds = SecondsUntilCall(c, c.Content.Weapons["smg"]);
            Assert.That(seconds, Is.EqualTo(8.6f).Within(0.5f));
            AlarmTuning tuning = c.Tuning.Alarm;
            foreach (WeaponDef weapon in c.Content.Weapons.All)
            {
                if (weapon.NoiseRadiusPx < tuning.ReinforcementMinNoiseRadiusPx)
                {
                    Assert.That(SecondsUntilCall(c, weapon), Is.EqualTo(float.MaxValue), weapon.Id);
                }
            }
        }

        [Test]
        public void PushDependsOnTheBody()
        {
            var arena = new EnemyArena(6);
            CombatTuning combat = arena.World.Context.Tuning.Combat;
            Npc boss = arena.Spawn("krampus", new Vec2(300f, 0f));
            Assert.That(PushOf(arena, boss), Is.Zero, "Bosse stehen fest.");
            Assert.That(PushOf(arena, arena.Big), Is.EqualTo(100f * combat.PlayerKnockbackFactor).Within(0.01f));
            Npc person = arena.Spawn("thug", new Vec2(200f, 100f));
            Assert.That(PushOf(arena, person), Is.EqualTo(100f * combat.KnockbackPersonFactor).Within(0.01f));
        }

        [Test]
        public void PatrolAnnouncesPlaceAndTime()
        {
            TestWorld world = SplitHall(4);
            WantedState wanted = world.Context.Run.Wanted;
            wanted.Heat = world.Context.Tuning.Wanted.StarHeat[1];
            WantedService.ReportCrime(world.Context, "kill", world.Big.Id, 0, world.Big.Pos);
            bool isComing = world.StepUntil(() =>
            {
                wanted.ChaseLeft = 30f;
                return world.Floor.Police.IsPatrolComing;
            }, 60f);
            Assert.That(isComing, Is.True);
            SimEvent announced = world.Events.Single(happened => happened.Kind == SimEventKind.PatrolAnnounced);
            Assert.That(announced.Amount, Is.EqualTo(world.Context.Tuning.Wanted.PatrolWarningSeconds));
            Assert.That(announced.Pos, Is.EqualTo(world.Floor.Police.PatrolPos));
        }

        [Test]
        public void CrimeNamesTheNearestWitness()
        {
            var arena = new EnemyArena(1);
            arena.Spawn("civilian", new Vec2(150f, 160f));
            Npc near = arena.Spawn("civilian", new Vec2(150f, 60f));
            arena.Strike(arena.Spawn("civilian", new Vec2(150f, 0f)), 100000f);
            SimEvent crime = arena.World.Events.First(happened => happened.Kind == SimEventKind.Crime);
            Assert.That(crime.Amount, Is.EqualTo(2f));
            Assert.That(arena.World.Events.First(happened => happened.Kind == SimEventKind.WitnessReported).SourceId, Is.EqualTo(near.Id));
        }

        [Test]
        public void SetbackAndChipsTellTheirReason()
        {
            TestWorld world = RunWorlds.Room(3);
            world.Context.Run.Chips = 1;
            world.Context.Run.Credits = 101;
            RunWorlds.KnockDownAll(world);
            Assert.That(world.StepUntil(() => !world.Big.IsDowned, 3f), Is.True);
            Assert.That(world.Events.Single(happened => happened.Kind == SimEventKind.ChipsChanged).Key, Is.EqualTo("used"));
            world.Big.InvulnerableLeft = 0f;
            world.Small.InvulnerableLeft = 0f;
            RunWorlds.KnockDownAll(world);
            Assert.That(world.StepUntil(() => world.Floor.Outcome != FloorOutcome.Running, 5f), Is.True);
            SimEvent fell = world.Events.Single(happened => happened.Kind == SimEventKind.FellBack);
            Assert.That(fell.Amount, Is.EqualTo(2f));
            Assert.That(fell.Amount2, Is.EqualTo(101 - world.Context.Run.Credits));
        }

        [TestCase(1, 0, 0, DefeatOutcome.End)]
        [TestCase(3, 0, 0, DefeatOutcome.Setback)]
        [TestCase(3, 99, 0, DefeatOutcome.End)]
        [TestCase(3, 0, 2, DefeatOutcome.Chip)]
        public void DefeatPreviewNamesWhatReallyHappens(int floor, int setbacks, int chips, DefeatOutcome expected)
        {
            GameSession session = GameSession.StartRun(TestContent.Db,
                new RunSetup(1, TestContent.Class, TestContent.Class, startFloor: floor));
            session.Run.Setbacks = setbacks;
            session.Run.Chips = chips;
            session.Run.Credits = 101;
            DefeatPreview preview = HudPreview.Defeat(session);
            Assert.That(preview.Outcome, Is.EqualTo(expected));
            Assert.That(preview.SecondsLeft, Is.EqualTo(TestContent.Db.Tuning.Revive.ChipDelaySeconds));
            Assert.That(preview.ChipsAfter, Is.EqualTo(System.Math.Max(0, chips - 1)));
            Assert.That(preview.CreditsLost > 0, Is.EqualTo(expected == DefeatOutcome.Setback));
        }

        [Test]
        public void KeysWithoutEffectAnswerOnce()
        {
            TestWorld world = RunWorlds.Room();
            world.Big.Weapons.GunList.RemoveRange(1, world.Big.Weapons.GunList.Count - 1);
            world.Big.Inventory.ItemList.Clear();
            world.Big.Ability.CooldownLeft = 5f;
            Press(world, Buttons.SwitchGun);
            Press(world, Buttons.UseItem);
            Press(world, Buttons.Ability);
            string[] keys = world.Events.Where(happened => happened.Kind == SimEventKind.Refused)
                .Select(happened => happened.Key).ToArray();
            Assert.That(keys, Is.EqualTo(new[] { RefusalKeys.NoSecondGun, RefusalKeys.PocketsEmpty, RefusalKeys.AbilityCooling }));
        }

        [Test]
        public void SilentBonusNeedsNeitherAlarmNorHunt()
        {
            Assert.That(FinishJob(1, wasWanted: false).State.WasSilent, Is.True);
            Assert.That(FinishJob(1, wasWanted: true).State.WasSilent, Is.False);
        }

        [TestCase(6)]
        [TestCase(10)]
        public void BossFloorsPayNoSilentBonus(int floor)
        {
            Objective objective = FinishJob(floor, wasWanted: false);
            Assert.That(objective.State.WasSilent, Is.False);
            Assert.That(objective.State.RewardCredits, Is.EqualTo(ObjectiveSystem.RewardOf(objective.Def, floor)));
        }

        [Test]
        public void LeashReportsWhomItHoldsBack()
        {
            var world = new TestWorld(new TestMap(
                new[] { new string('#', 60), "#.A" + new string('.', 56) + "#", "#.B" + new string('.', 56) + "#", new string('#', 60) }),
                options: new RunOptions(keepTogether: true));
            world.Step(30, Inputs.Walk(Vec2.Right));
            Assert.That(world.CountEvents(SimEventKind.HeldBack), Is.Zero, "Nah beieinander zieht nichts.");
            Assert.That(world.StepUntil(() => world.CountEvents(SimEventKind.HeldBack) > 0, 20f, Inputs.Walk(Vec2.Right)), Is.True);
            Assert.That(world.Events.First(happened => happened.Kind == SimEventKind.HeldBack).SourceId, Is.EqualTo(world.Big.Id));
        }

        // Eine Mauer teilt die Halle: Drüben ist man außer Sicht, dort kommen Streife und Verstärkung an.
        private static TestWorld SplitHall(int floor, bool isRestricted = false)
        {
            var rows = new string[14];
            for (int y = 0; y < rows.Length; y++)
            {
                rows[y] = y == 0 || y == rows.Length - 1 ? new string('#', 34)
                    : "#............" + (y == 11 ? "." : "#") + new string('.', 19) + "#";
            }

            rows[2] = "#.A" + rows[2].Substring(3);
            // Verstärkung ruft nur Lärm im Sperrbereich, Streifen kommen nur unter freiem Himmel.
            var map = new TestMap(rows) { IsOutdoor = !isRestricted, RestrictedTiles = isRestricted ? "1, 1, 12, 12" : null };
            var world = new TestWorld(map, floor: floor);
            world.Step();
            return world;
        }

        private static void CallReinforcement(TestWorld world)
        {
            FloorContext c = world.Context;
            AlarmService.Raise(c, world.Big.Pos, 0, AlarmReasons.Noise);
            bool isCalled = world.StepUntil(() =>
            {
                NoiseService.Make(c, world.Big.Pos, c.Tuning.Combat.ExplosionNoiseRadiusPx, world.Big.Id,
                    cause: NoiseCause.Explosion);
                return world.CountEvents(SimEventKind.Reinforcement) > 0;
            }, 2f);
            Assert.That(isCalled, Is.True);
        }

        private static string[] Stages(TestWorld world)
        {
            return world.Events.Where(happened => happened.Kind == SimEventKind.ReinforcementStage).Select(happened => happened.Key)
                .ToArray();
        }

        // Dauerfeuer ohne Nachladen bei laufendem Alarm, höchstens eine halbe Minute.
        private static float SecondsUntilCall(FloorContext c, WeaponDef weapon)
        {
            const float longest = 30f;
            Player big = c.Floor.PlayerOf(BrotherId.Big);
            c.Floor.Alarm.Noise = 0f;
            c.Floor.Alarm.Reinforcements = 0;
            c.Floor.Alarm.ReinforcementLeft = 0f;
            if (weapon.Kind != WeaponKind.Melee)
            {
                big.Weapons.GunList[big.Weapons.ActiveGun] = new WeaponSlot(weapon);
            }

            float next = 0f;
            for (float time = 0f; time < longest; time += c.Dt)
            {
                c.Floor.NoiseList.Clear();
                c.Floor.Alarm.Left = 10f;
                if (time >= next)
                {
                    next += 1f / weapon.AttacksPerSecond;
                    NoiseService.Make(c, big.Pos, weapon.NoiseRadiusPx, big.Id, cause: NoiseCause.Shot);
                }

                AlarmReinforcement.CollectNoise(c);
                if (c.Floor.Alarm.ReinforcementLeft > 0f)
                {
                    return time;
                }
            }

            return float.MaxValue;
        }

        private static float PushOf(EnemyArena arena, Actor actor)
        {
            actor.Knockback = Vec2.Zero;
            MotionService.Push(arena.World.Context, actor, Vec2.Right, 100f);
            return actor.Knockback.Length;
        }

        private static void Press(TestWorld world, Buttons button)
        {
            world.Step(1, Inputs.Press(button));
            world.Step(40);
        }

        private static Objective FinishJob(int floor, bool wasWanted)
        {
            TestWorld world = RunWorlds.Room(floor);
            Npc target = RunWorlds.AddNpc(world, TestContent.Dummy, world.Spot('2'));
            Objective objective = RunWorlds.AddObjective(world, "kill", target.Id);
            world.Floor.Police.WasWanted = wasWanted;
            world.Hit(target, 100000f);
            world.Step(5);
            Assert.That(objective.State.Status, Is.EqualTo(ObjectiveStatus.Done));
            return objective;
        }
    }
}
