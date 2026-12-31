using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Interactions;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Mods;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Core.World;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.World
{
    /// <summary>Prüft Türen: von selbst, leise, verriegelt, mit Karte, Dietrich und Hack, aufgebrochen, und wer eingeklemmt wird.</summary>
    public sealed class DoorTests
    {
        /// <summary>Hackt Türen in einem Viertel der Zeit des Dietrichs.</summary>
        private sealed class TestHacking : Passive
        {
            public override void Contribute(StatSheet sheet, FloorState floor, Actor owner, PassiveSlot slot)
            {
                if (sheet.Stat == Stat.DoorHackSeconds)
                {
                    sheet.Multiply(StatSourceKind.Permanent, "Test", 0.25f);
                }
            }
        }

        private static readonly string[] ClosedDoor = { "##########", "#A..D...n#", "##########" };
        private static readonly string[] LockedDoor = { "##########", "#A..L....#", "##########" };

        private static DoorTuning Doors(TestWorld world)
        {
            return world.Context.Tuning.Doors;
        }

        private static Vec2 InFrontOf(TestWorld world, Door door)
        {
            return DoorActions.CenterOf(world.Context, door) - new Vec2(40f, 0f);
        }

        private static string TileOf(TestWorld world, Door door)
        {
            return world.Context.Map.At(door.TileX, door.TileY).Id;
        }

        private static TestWorld AtTheDoor(string[] rows)
        {
            var world = new TestWorld(rows);
            foreach (Npc npc in world.Floor.Npcs)
            {
                npc.Removed = true;
            }

            MotionService.Teleport(world.Big, InFrontOf(world, world.Floor.Doors[0]));
            return world;
        }

        private static float CountHoldSeconds(TestWorld world, PlayerCommand command, System.Func<bool> done)
        {
            int start = world.Floor.Tick;
            Assert.That(world.StepUntil(done, 20f, command), Is.True);
            return (world.Floor.Tick - start) * world.Context.Dt;
        }

        [Test]
        public void ADoorOpensForAStandingBrotherAndClosesBehindHim()
        {
            TestWorld world = AtTheDoor(ClosedDoor);
            Door door = world.Floor.Doors[0];
            world.Step();
            Assert.That(door.State.IsOpen, Is.True);
            Assert.That(TileOf(world, door), Is.EqualTo(TileKeys.OpenDoor));
            Assert.That(world.CountEvents(SimEventKind.DoorChanged), Is.EqualTo(1));

            MotionService.Teleport(world.Big, world.Spot('A'));
            Assert.That(world.StepUntil(() => !door.State.IsOpen, Doors(world).OpenSeconds + 0.5f), Is.True);
            Assert.That(TileOf(world, door), Is.EqualTo(TileKeys.Door));
        }

        [Test]
        public void EveryWayThroughADoorSaysWhatTheKeyDoes()
        {
            TestWorld world = AtTheDoor(LockedDoor);
            Assert.That(PromptOf(world), Is.EqualTo("stations.door_pick"));
            LoadoutService.AddItem(world.Big.Inventory.ItemList, PickupKeys.Keycard, 1);
            Assert.That(PromptOf(world), Is.EqualTo("stations.door_key"));

            world = AtTheDoor(ClosedDoor);
            world.Big.Motion.IsSneaking = true;
            Assert.That(PromptOf(world), Is.EqualTo("stations.door_open"));
            world.Floor.Doors[0].State.IsOpen = true;
            Assert.That(PromptOf(world), Is.EqualTo("stations.door_close"));
        }

        private static string PromptOf(TestWorld world)
        {
            Assert.That(InteractionList.TryFind(world.Context, world.Big, out InteractionTarget target), Is.True);
            Assert.That(TestContent.Real.Texts.Contains(target.TextKey), Is.True, target.TextKey);
            return target.TextKey;
        }

        [Test]
        public void ADoorNeverClosesOnSomeoneInIt()
        {
            TestWorld world = AtTheDoor(ClosedDoor);
            Door door = world.Floor.Doors[0];
            world.Step();
            MotionService.Teleport(world.Big, DoorActions.CenterOf(world.Context, door));
            world.Big.Mode = PlayerMode.Downed;
            for (int i = 0; i < 600; i++)
            {
                world.Step();
                Assert.That(door.State.IsOpen, Is.True);
            }
        }

        [Test]
        public void ADoorStaysShutForASneakingBrotherUntilHeHoldsTheKey()
        {
            TestWorld world = AtTheDoor(ClosedDoor);
            Door door = world.Floor.Doors[0];
            PlayerCommand sneak = Inputs.Press(Buttons.Sneak);
            world.Step(120, sneak);
            Assert.That(door.State.IsOpen, Is.False);

            PlayerCommand open = Inputs.Press(Buttons.Sneak | Buttons.Interact);
            float seconds = CountHoldSeconds(world, open, () => door.State.IsOpen);
            Assert.That(seconds, Is.EqualTo(Doors(world).SneakOpenSeconds).Within(0.05f));

            // Wer weiterhält, schließt sie nicht versehentlich gleich wieder.
            world.Step(90, open);
            Assert.That(door.State.IsOpen, Is.True);
            world.Step(1, sneak);
            CountHoldSeconds(world, open, () => !door.State.IsOpen);
        }

        [Test]
        public void ALockRightInFrontWinsOverAThingNearby()
        {
            TestWorld world = AtTheDoor(LockedDoor);
            Door door = world.Floor.Doors[0];
            Prop vending = Run.RunWorlds.AddProp(world, "vending", world.Big.Pos - new Vec2(50f, 0f));
            world.Step(2);
            Assert.That(NextTarget(world), Is.EqualTo(door.Id));
            MotionService.Teleport(world.Big, InFrontOf(world, door) - new Vec2(14f, 0f));
            Assert.That(NextTarget(world), Is.EqualTo(vending.Id));
        }

        [Test]
        public void ALockBeatsAThingNobodyTouches()
        {
            TestWorld world = AtTheDoor(LockedDoor);
            Door door = world.Floor.Doors[0];
            MotionService.Teleport(world.Big, InFrontOf(world, door) - new Vec2(10f, 0f));
            float half = Run.RunWorlds.AddProp(world, "vending", Vec2.Zero).Body.Width * 0.5f;
            float gap = world.Context.Tuning.Interaction.TouchRangePx;
            Run.RunWorlds.AddProp(world, "vending", world.Big.Pos - new Vec2(half + gap + 3f, 0f));
            Assert.That(NextTarget(world), Is.EqualTo(door.Id));
        }

        private static int NextTarget(TestWorld world)
        {
            Assert.That(Interactions.InteractionList.TryFind(world.Context, world.Big, out Interactions.InteractionTarget target), Is.True);
            return target.Id;
        }

        [Test]
        public void ALockedDoorNeedsMeansAndStaysOpenableAfterwards()
        {
            TestWorld world = AtTheDoor(LockedDoor);
            Door door = world.Floor.Doors[0];
            world.Step(60);
            Assert.That(door.State.IsOpen, Is.False);
            float seconds = CountHoldSeconds(world, Inputs.Press(Buttons.Interact), () => !door.State.IsLocked);
            Assert.That(seconds, Is.EqualTo(Doors(world).LockpickSeconds).Within(0.05f));
            Assert.That(world.CountEvents(SimEventKind.Unlocked), Is.EqualTo(1));
            world.Step(2);
            Assert.That(door.State.IsOpen, Is.True);
        }

        [Test]
        public void AKeycardOpensAtOnceAndIsUsedUp()
        {
            TestWorld world = AtTheDoor(LockedDoor);
            Door door = world.Floor.Doors[0];
            world.Big.Inventory.ItemList.Clear();
            world.Big.Inventory.ItemList.Add(new ItemStack("medkit", 1));
            world.Big.Inventory.ItemList.Add(new ItemStack(PickupKeys.Keycard, 1));
            world.Big.Inventory.Selected = 1;
            world.Step(1, Inputs.Press(Buttons.Interact));
            Assert.That(door.State.IsLocked, Is.False);
            Assert.That(world.Big.Inventory.CountOf(PickupKeys.Keycard), Is.EqualTo(0));
            Assert.That(world.Big.Inventory.Current.Item, Is.EqualTo("medkit"));
        }

        [Test]
        public void WhoCanHackKeepsHisKeycard()
        {
            TestWorld world = AtTheDoor(LockedDoor);
            world.Big.Passives.SlotList.Add(new PassiveSlot("test", new TestHacking()));
            float hack = PlayerStats.Of(world.Context, world.Big, Stat.DoorHackSeconds, Doors(world).LockpickSeconds);
            world.Big.Inventory.ItemList.Add(new ItemStack(PickupKeys.Keycard, 1));
            Door door = world.Floor.Doors[0];
            float seconds = CountHoldSeconds(world, Inputs.Press(Buttons.Interact), () => !door.State.IsLocked);
            Assert.That(seconds, Is.EqualTo(hack).Within(0.05f));
            Assert.That(world.Big.Inventory.CountOf(PickupKeys.Keycard), Is.EqualTo(1));
        }

        [Test]
        public void AGuardPassesALockedDoorAndItLocksAgain()
        {
            var world = new TestWorld("##########", "#u..L....#", "##########", "A");
            Door door = world.Floor.Doors[0];
            Npc guard = world.Npc;
            guard.Faction = Doors(world).UnlockedForFactions[0];
            MotionService.Teleport(guard, InFrontOf(world, door));
            guard.PrevPos = guard.Pos - new Vec2(1f, 0f);
            DoorSystem.Step(world.Context);
            Assert.That(door.State.IsOpen, Is.True);
            Assert.That(door.State.IsLocked, Is.True);

            MotionService.Teleport(guard, world.Spot('u'));
            Assert.That(world.StepUntil(() => !door.State.IsOpen, 10f), Is.True);
            Assert.That(TileOf(world, door), Is.EqualTo(TileKeys.LockedDoor));
        }

        [Test]
        public void AFigureWithoutAKeyIsHeldByTheLock()
        {
            var world = new TestWorld("##########", "#u..L....#", "##########", "A");
            Door door = world.Floor.Doors[0];
            MotionService.Teleport(world.Npc, InFrontOf(world, door));
            world.Npc.PrevPos = world.Npc.Pos - new Vec2(1f, 0f);
            DoorSystem.Step(world.Context);
            Assert.That(door.State.IsOpen, Is.False);
        }

        [Test]
        public void WeakHitsBounceOffALockHoweverMany()
        {
            TestWorld world = AtTheDoor(LockedDoor);
            Door door = world.Floor.Doors[0];
            float limit = Doors(world).LockedMinHitDamage;
            for (int i = 0; i < 200; i++)
            {
                Assert.That(TileService.Damage(world.Context, door.TileX, door.TileY, limit - 1f, world.Big.Id), Is.False);
            }

            Assert.That(TileOf(world, door), Is.EqualTo(TileKeys.LockedDoor));
            Assert.That(TileService.Damage(world.Context, door.TileX, door.TileY, 1e6f, world.Big.Id), Is.True);
            world.Step();
            Assert.That(door.State.IsDestroyed, Is.True);
            Assert.That(world.Context.Map.IsSolid(door.TileX, door.TileY), Is.False);
        }

        [Test]
        public void UnlockAroundTouchesOnlyWhatTheCircleReaches()
        {
            var world = new TestWorld("############", "#A.L....L..#", "############");
            Vec2 near = DoorActions.CenterOf(world.Context, world.Floor.Doors[0]);
            Assert.That(DoorActions.UnlockAround(world.Context, near, 60f, world.Big.Id), Is.EqualTo(1));
            Assert.That(world.Floor.Doors.Select(door => door.State.IsLocked), Is.EqualTo(new[] { false, true }));
        }

        [Test]
        public void ADoorRolledThroughIsLoud()
        {
            TestWorld quiet = AtTheDoor(ClosedDoor);
            DoorSystem.Step(quiet.Context);
            TestWorld loud = AtTheDoor(ClosedDoor);
            loud.Big.Mode = PlayerMode.Rolling;
            DoorSystem.Step(loud.Context);
            Assert.That(quiet.Floor.Noises.Single().IsLoud, Is.False);
            Assert.That(loud.Floor.Noises.Single().IsLoud, Is.True);
            Assert.That(loud.Floor.Noises.Single().RadiusPx, Is.GreaterThan(quiet.Floor.Noises.Single().RadiusPx));
        }
    }
}
