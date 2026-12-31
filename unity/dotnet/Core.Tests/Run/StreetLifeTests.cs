using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Run
{
    /// <summary>Prüft die friedlichen Vorfälle: Weihnachtsmann, Sternsinger, Brand mit Feuerwehr, Sanitäter.</summary>
    public sealed class StreetLifeTests
    {
        // Zwei Häuserblöcke geben Deckung, damit jemand ungesehen dazukommen kann.
        private static readonly string[] Street =
        {
            "##############################",
            "#............................#",
            "#.A..........................#",
            "#.B..........................#",
            "#............................#",
            "#.......####......####.......#",
            "#.......####......####.......#",
            "#.......####......####.......#",
            "#............................#",
            "#..........1.........2.......#",
            "#............................#",
            "#............................#",
            "#...........................E#",
            "##############################"
        };

        private static CityTuning Tuning => TestContent.Db.Tuning.City;

        [Test]
        public void NoSantaOutsideWinter()
        {
            var world = new TestWorld(new TestMap(Street) { IsOutdoor = true }, floor: 3);
            Assert.That(world.Floor.Season, Is.EqualTo(Season.Summer));
            Assert.That(Start(world, IncidentKind.Santa), Is.False);
            Assert.That(world.Floor.NewNpcs, Is.Empty);
        }

        [Test]
        public void ASantaTurnsUpUnseenAndOnlyOnce()
        {
            TestWorld world = Outdoor();
            FloorContext c = world.Context;
            Assert.That(Start(world, IncidentKind.Santa), Is.True);
            Npc santa = c.Floor.NewNpcs.Single();
            Assert.That(santa.Kind, Is.EqualTo("drunk_santa"));
            foreach (Player player in c.Floor.Players)
            {
                Assert.That(Vec2.Distance(player.Pos, santa.Pos), Is.GreaterThanOrEqualTo(Tuning.Santa.DistanceMinPx));
                Assert.That(Core.World.LineOfSight.IsClear(c.Floor, player.Pos, santa.Pos), Is.False);
            }

            Assert.That(c.Events.Any(e => e.Kind == SimEventKind.Notice && e.Key == "run.santa"), Is.True);
            world.Step();
            Assert.That(c.Floor.Stations.Incident.IsRunning, Is.False, "Er hält keinen anderen Vorfall auf.");
            Assert.That(Start(world, IncidentKind.Santa), Is.False);
        }

        [TestCase(1, 26)]
        [TestCase(4, 44)]
        public void HelpingHimUpGivesAnItemAndCreditsOnce(int floor, int credits)
        {
            TestWorld world = RunWorlds.Room(floor);
            Npc santa = RunWorlds.AddNpc(world, "drunk_santa", world.Spot('1'));
            Assert.That(OfferOf(world), Is.EqualTo("stations.help_santa"));
            RunWorlds.Use(world);
            string[] gifts = world.Events.Where(e => e.Kind == SimEventKind.LootDropped).Select(e => e.Key).ToArray();
            Assert.That(gifts, Has.Length.EqualTo(2).And.Contain(PickupKeys.Credits));
            Assert.That(Tuning.Santa.Items, Does.Contain(gifts.First(key => key != PickupKeys.Credits)));
            Assert.That(world.Context.Run.Credits + world.Floor.Pickups.Where(p => p.Item == PickupKeys.Credits).Sum(p => p.Amount),
                Is.EqualTo(credits));
            Assert.That(santa.Brain.IsServed, Is.True);
            world.Floor.PickupList.Clear();
            Assert.That(OfferOf(world), Is.EqualTo("stations.talk"), "Danach redet er nur noch.");
        }

        [Test]
        public void SingersStandAtTheTreeAndSingWhileSomeoneListens()
        {
            TestWorld world = Outdoor();
            Prop tree = RunWorlds.AddProp(world, "xmas_tree", world.Spot('2'));
            Assert.That(Start(world, IncidentKind.Carol), Is.True);
            IncidentState incident = world.Floor.Stations.Incident;
            Assert.That(incident.Members, Has.Count.EqualTo(3));
            world.Step(5 * Sim.TickRate);
            Assert.That(incident.Left, Is.EqualTo(Tuning.Carol.Seconds), "Ohne Zuhörer läuft ihre Zeit nicht.");
            Assert.That(SongsOf(world), Is.Zero);

            Gather(world, tree.Pos + new Vec2(-150f, 80f));
            world.Step(12 * Sim.TickRate);
            Assert.That(SongsOf(world), Is.InRange(2, 6));
            world.Step((int)(Tuning.Carol.Seconds * Sim.TickRate));
            Assert.That(incident.IsRunning, Is.False);
            Assert.That(incident.Leaving, Has.Count.EqualTo(3));
        }

        [Test]
        public void ADonationHealsEveryoneStandingAndIsRefusedWhenNobodyIsHurt()
        {
            TestWorld world = Outdoor();
            Prop tree = RunWorlds.AddProp(world, "xmas_tree", world.Spot('2'));
            Start(world, IncidentKind.Carol);
            world.Step();
            Gather(world, tree.Pos + new Vec2(0f, 120f));
            world.Context.Run.Credits = 100;
            RunWorlds.Use(world);
            Assert.That(world.Context.Run.Credits, Is.EqualTo(100));
            Assert.That(world.Events.Any(e => e.Kind == SimEventKind.Refused && e.Key == "stations.donate_healthy"), Is.True);

            world.Hit(world.Big, 30f);
            world.Hit(world.Small, 30f);
            float big = world.Big.Health;
            float small = world.Small.Health;
            RunWorlds.Use(world);
            Assert.That(world.Context.Run.Credits, Is.EqualTo(100 - Tuning.Carol.PriceCredits));
            Assert.That(world.Big.Health, Is.EqualTo(big + Tuning.Carol.Health).Within(0.01f));
            Assert.That(world.Small.Health, Is.EqualTo(small + Tuning.Carol.Health).Within(0.01f));
        }

        [Test]
        public void NobodySingsWithoutATreeOrRightInFrontOfTheBrothers()
        {
            TestWorld world = Outdoor();
            Assert.That(Start(world, IncidentKind.Carol), Is.False);
            RunWorlds.AddProp(world, "xmas_tree", world.Big.Pos + new Vec2(150f, 0f));
            Assert.That(Start(world, IncidentKind.Carol), Is.False);
        }

        [Test]
        public void FiremenWalkInAndPutTheFireOut()
        {
            TestWorld world = Outdoor();
            RunWorlds.AddProp(world, "dumpster", world.Spot('1'));
            Assert.That(Start(world, IncidentKind.Fire), Is.True);
            IncidentState incident = world.Floor.Stations.Incident;
            Zone fire = world.Floor.City.Fire;
            Assert.That(fire.Pos, Is.EqualTo(world.Spot('1')), "Am liebsten brennt, was dort steht.");
            world.Step((int)(Tuning.Fire.AlarmSeconds * Sim.TickRate) - 10);
            Assert.That(world.Floor.Npcs, Is.Empty);
            Assert.That(world.StepUntil(() => world.Floor.City.Sprayers.Count > 0, 25f), Is.True, "Sie kommen an und löschen.");
            Assert.That(world.StepUntil(() => !incident.IsRunning, 15f), Is.True);
            Assert.That(world.Events.Any(e => e.Kind == SimEventKind.Notice && e.Key == "run.fire_out"), Is.True);
            world.Step(2);
            Assert.That(world.Floor.Zones, Is.Empty);
            Assert.That(world.Floor.City.Fire, Is.Null);
            Assert.That(world.Floor.Npcs.Count(npc => npc.Kind == "fireman" && npc.Health >= npc.MaxHealth), Is.EqualTo(2),
                "Keiner läuft durch das Feuer.");
        }

        [Test]
        public void WithoutACrewTheFireBurnsShorter()
        {
            // Ein offener Platz ohne jede Deckung: Ungesehen kommt niemand dazu.
            TestWorld world = OpenField();
            Assert.That(Start(world, IncidentKind.Fire), Is.True);
            IncidentState incident = world.Floor.Stations.Incident;
            Assert.That(world.StepUntil(() => !incident.IsRunning, Tuning.Fire.LonelySeconds + 1f), Is.True);
            Assert.That(world.Floor.Npcs, Is.Empty);
            Assert.That(world.CountEvents(SimEventKind.Notice), Is.Zero, "Versprochen wird keine Feuerwehr.");
        }

        [Test]
        public void NothingCatchesFireNextToSomeone()
        {
            TestWorld world = Outdoor();
            RunWorlds.AddProp(world, "dumpster", world.Spot('1'));
            RunWorlds.AddNpc(world, "civilian", world.Spot('1') + new Vec2(60f, 0f));
            Start(world, IncidentKind.Fire);
            Assert.That(world.Floor.City.Fire == null || world.Floor.City.Fire.Pos != world.Spot('1'), Is.True);
        }

        [Test]
        public void MedicsComeForTheFallenAndHelpWhoeverLiesThere()
        {
            TestWorld world = Outdoor();
            Assert.That(Start(world, IncidentKind.Medics), Is.False, "Ohne Gefallenen kommen sie nicht.");
            Npc victim = RunWorlds.AddNpc(world, "thug", world.Spot('1'));
            Npc bystander = RunWorlds.AddNpc(world, "civilian", world.Spot('1') + new Vec2(90f, 0f));
            HealService.Initialize(bystander, 5f, bystander.MaxHealth);
            world.Hit(victim, 100000f);
            world.Step();
            Assert.That(Start(world, IncidentKind.Medics), Is.True);
            MotionService.Teleport(world.Small, world.Spot('1') + new Vec2(0f, 90f));
            world.Hit(world.Small, 100000f);
            Assert.That(world.Small.IsDowned, Is.True);
            IncidentState incident = world.Floor.Stations.Incident;
            Assert.That(world.StepUntil(() => !incident.IsRunning, Tuning.Medics.Seconds + 1f), Is.True);
            Assert.That(world.Small.IsDowned, Is.False);
            Assert.That(world.Small.Health, Is.EqualTo(world.Small.MaxHealth * Tuning.Medics.ReviveHealthFraction).Within(0.5f));
            Assert.That(bystander.Health, Is.EqualTo(bystander.MaxHealth));
            Assert.That(Start(world, IncidentKind.Medics), Is.False, "Um denselben kümmern sie sich nur einmal.");
        }

        [Test]
        public void RobotsAndPeopleIndoorsNeedNoMedics()
        {
            TestWorld world = Outdoor();
            world.Hit(RunWorlds.AddNpc(world, "elfbot", world.Spot('1')), 100000f);
            world.Step();
            Assert.That(world.Floor.City.HasBody, Is.False);
            TestWorld inside = RunWorlds.Room();
            inside.Hit(RunWorlds.AddNpc(inside, "thug", inside.Spot('2')), 100000f);
            inside.Step();
            Assert.That(inside.Floor.City.HasBody, Is.False);
        }

        [Test]
        public void NobodyWhoTurnsUpEverAttacks()
        {
            foreach (string kind in new[] { Tuning.Santa.Kind, Tuning.Carol.Singer, Tuning.Fire.Fireman, Tuning.Medics.Medic })
            {
                EnemyDef enemy = TestContent.Db.Enemies[kind];
                Assert.That(enemy.Attack == null && enemy.Faction == Faction.Civil, Is.True, kind);
            }
        }

        [Test]
        public void EveryPeacefulIncidentFindsAPlaceOnRealMaps()
        {
            var started = new System.Collections.Generic.HashSet<IncidentKind>();
            foreach (int floor in new[] { 1, 2, 3 })
            {
                foreach (IncidentKind kind in new[] { IncidentKind.Santa, IncidentKind.Carol, IncidentKind.Fire, IncidentKind.Medics })
                {
                    GameSession session = GameSession.StartRun(TestContent.Real, new RunSetup(3, "tank", "runner", startFloor: floor));
                    FloorContext c = session.Context;
                    c.Floor.City.HasBody = true;
                    c.Floor.City.BodyPos = c.Floor.PlayerList[0].Pos;
                    if (StreetLife.TryStart(c, c.Floor.Stations.Incident, kind))
                    {
                        started.Add(kind);
                    }
                }
            }

            Assert.That(started, Has.Count.EqualTo(4), string.Join(", ", started));
        }

        private static int SongsOf(TestWorld world)
        {
            return world.Events.Count(e => e.Kind == SimEventKind.Bark && e.Key == "barks.singer");
        }

        private static string OfferOf(TestWorld world)
        {
            Interactions.InteractionList.TryFind(world.Context, world.Big, out Interactions.InteractionTarget target);
            return target.TextKey;
        }

        private static bool Start(TestWorld world, IncidentKind kind)
        {
            return StreetLife.TryStart(world.Context, world.Floor.Stations.Incident, kind);
        }

        private static void Gather(TestWorld world, Vec2 pos)
        {
            MotionService.Teleport(world.Big, pos);
            MotionService.Teleport(world.Small, pos + new Vec2(0f, 40f));
        }

        // Es fängt nichts von selbst an: Der erste Vorfall liegt weit hinter dem Ende jedes Tests.
        private static TestWorld Outdoor()
        {
            return Quiet(new TestWorld(new TestMap(Street) { IsOutdoor = true }));
        }

        private static TestWorld OpenField()
        {
            string[] rows = Enumerable.Repeat("#" + new string('.', 28) + "#", 14).ToArray();
            rows[0] = rows[13] = new string('#', 30);
            rows[2] = "#.A" + new string('.', 26) + "#";
            rows[3] = "#.B" + new string('.', 26) + "#";
            return Quiet(new TestWorld(new TestMap(rows) { IsOutdoor = true }));
        }

        private static TestWorld Quiet(TestWorld world)
        {
            world.Floor.Stations.Incident.NextLeft = 10000f;
            return world;
        }
    }
}
