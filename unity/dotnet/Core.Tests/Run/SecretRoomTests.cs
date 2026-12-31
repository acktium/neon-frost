using System.Collections.Generic;
using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Interactions;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Run
{
    /// <summary>Prüft, wer den Geheimraum verrät, was die Informantin verkauft und wann er als entdeckt gilt.</summary>
    public sealed class SecretRoomTests
    {
        private static FloorContext Floor(SpawnRole role)
        {
            LevelDef level = TestContent.Real.Levels.All.First(entry => entry.Spawns.Any(spawn => spawn.Role == SpawnRole.Informant)
                && (role == SpawnRole.None ? entry.Spawns.All(spawn => spawn.Role != SpawnRole.Target)
                    : entry.Spawns.Any(spawn => spawn.Role == role)));
            FloorContext c = RealFloor.Of(level);
            c.Run.Credits = 5000;
            return c;
        }

        // Spricht eine Figur so an, wie es die Aktionstaste täte.
        private static string Talk(FloorContext c, Npc npc)
        {
            Player player = c.Floor.PlayerOf(BrotherId.Big);
            MotionService.Teleport(player, npc.Pos);
            foreach (Npc other in c.Floor.NpcList)
            {
                if (other != npc && Math.Vec2.Distance(other.Pos, npc.Pos) < 100f)
                {
                    MotionService.Teleport(other, npc.Pos + new Math.Vec2(5000f, 0f));
                }
            }

            var person = new PersonInteraction();
            Assert.That(person.TryFind(c, player, out InteractionTarget target), Is.True);
            Assert.That(target.Id, Is.EqualTo(npc.Id));
            person.Complete(c, player, target);
            return target.TextKey;
        }

        private static string[] Heard(FloorContext c)
        {
            return c.Events.Select(e => e.Key ?? "").ToArray();
        }

        [Test]
        public void InformantMarksTheRoomNamesTheTargetAndThenSellsKeycards()
        {
            FloorContext c = Floor(SpawnRole.Target);
            Npc informant = c.Floor.Npcs.First(npc => npc.Origin.Role == SpawnRole.Informant);
            Assert.That(c.Floor.IsSecretKnown, Is.False);
            Assert.That(Talk(c, informant), Is.EqualTo("stations.info_target_secret"));
            Assert.That(c.Floor.IsSecretKnown, Is.True);
            Assert.That(Heard(c), Does.Contain("stations.secret_marked").And.Contain("stations.hint_target"));

            Player big = c.Floor.PlayerOf(BrotherId.Big);
            int before = c.Run.Credits;
            Assert.That(Talk(c, informant), Is.EqualTo("stations.buy_keycard"));
            Assert.That(Talk(c, informant), Is.EqualTo("stations.buy_keycard"), "So oft man will.");
            Assert.That(big.Inventory.CountOf(PickupKeys.Keycard), Is.EqualTo(2));
            Assert.That(c.Run.Credits, Is.LessThan(before));
        }

        [Test]
        public void InformantNeverSellsWhatIsKnownAlready()
        {
            FloorContext c = Floor(SpawnRole.None);
            Npc informant = c.Floor.Npcs.First(npc => npc.Origin.Role == SpawnRole.Informant);
            foreach (Npc npc in c.Floor.NpcList.Where(npc => npc.Origin.Drops == PickupKeys.Keycard))
            {
                npc.Removed = true;
                HealService.Initialize(npc, 0f, npc.MaxHealth);
            }

            Assert.That(SecretRoomService.TryReveal(c), Is.True);
            Assert.That(SecretRoomService.TryReveal(c), Is.False);
            Assert.That(Talk(c, informant), Is.EqualTo("stations.buy_keycard"));
        }

        [Test]
        public void HoboTellsWhereTheRoomIs()
        {
            FloorContext c = RealFloor.Of(TestContent.Real.Levels.All.First(entry => entry.Spawns.Any(spawn => spawn.Kind == "hobo")));
            c.Run.Credits = 100;
            Talk(c, c.Floor.Npcs.First(npc => npc.Kind == "hobo"));
            Assert.That(c.Floor.IsSecretKnown, Is.True);
            Assert.That(Heard(c), Does.Contain("stations.hint_secret"));
        }

        [Test]
        public void TerminalMarksTheRoom()
        {
            FloorContext c = RealFloor.Of(TestContent.Real.Levels.All.First(entry => entry.Props.Any(prop => prop.Kind == "terminal")));
            StationDevices.Use(c, c.Floor.PlayerOf(BrotherId.Big), c.Floor.Props.First(prop => prop.Def.Id == "terminal"), 0);
            Assert.That(c.Floor.IsSecretKnown, Is.True);
        }

        [Test]
        public void EnteringItIsReportedOnce()
        {
            FloorContext c = Floor(SpawnRole.None);
            SecretRoomService.Step(c);
            Assert.That(c.Floor.IsSecretFound, Is.False);
            MotionService.Teleport(c.Floor.PlayerOf(BrotherId.Small), RealFloor.CenterOf(c, SecretRoomService.RoomOf(c.Floor)));
            SecretRoomService.Step(c);
            SecretRoomService.Step(c);
            Assert.That(c.Floor.IsSecretFound, Is.True);
            Assert.That(Heard(c).Count(key => key == "stations.secret_found"), Is.EqualTo(1));
            Assert.That(SecretRoomService.TryReveal(c), Is.False, "Was entdeckt ist, wird nicht mehr verraten.");
        }

        // Der Tresorraum steht in Stahl; sprengen lassen sich nur Tür und Safe.
        [Test]
        public void SafeTextsPromiseOnlyWhatExplosivesCanDo()
        {
            Defs.ObjectiveDef steal = TestContent.Real.Objectives["steal"];
            IEnumerable<string> texts = steal.Titles.Concat(steal.Descriptions).Concat(steal.Ways);
            Assert.That(texts.Any(text => text.Contains("Wand") || text.Contains("Wände")), Is.False);
            Assert.That(TestContent.Real.Tuning.Tiles.Kinds["door_locked"].IsDestructible, Is.True);
            Assert.That(TestContent.Real.Props["safe"].Interaction.OpensAtHitDamage, Is.GreaterThan(0f));
        }
    }
}
