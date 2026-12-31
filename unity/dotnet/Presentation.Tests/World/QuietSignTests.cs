using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Presentation.Frame;
using NUnit.Framework;

namespace NeonFrost.Presentation.Tests.World
{
    /// <summary>Prüft, dass über vielen Köpfen nur wenige Zeichen und Namen stehen, und zwar die der Nächsten.</summary>
    public sealed class QuietSignTests
    {
        private static readonly FeedbackTuning Tuning = TestContent.Real.Tuning.Feedback;

        [TestCase(3)]
        [TestCase(9)]
        public void OnlyTheNearestCarryTheirImplantNames(int floor)
        {
            Stage stage = Crowd(floor);
            string affix = TestContent.Real.Affixes.All.First().Id;
            foreach (Npc npc in stage.World.Floor.NpcList)
            {
                npc.AffixList.Add(affix);
            }

            stage.Draw();
            string name = TestContent.Real.Affixes[affix].Name;
            UiItem[] names = stage.Plan.Ui.Where(item => item.Kind == UiKind.Text && item.Content == name).ToArray();
            int most = floor >= Tuning.SignNamesLateFloor ? Tuning.SignNamesLateMax : Tuning.SignNamesMax;
            Assert.That(names.Length, Is.EqualTo(most * 2), "Schatten und Schrift");
        }

        [Test]
        public void OnlyTheMostSuspiciousShowsAQuestionMark()
        {
            Stage stage = Crowd(2);
            float suspicion = 0.2f;
            foreach (Npc npc in stage.World.Floor.NpcList)
            {
                npc.Brain.Suspicion = suspicion;
                suspicion += 0.1f;
            }

            stage.Draw();
            Assert.That(stage.Shown("icons/marker_question").Count(), Is.EqualTo(Tuning.SignSuspiciousMax));
        }

        [Test]
        public void EverySearcherShowsASignButOnlyTheNearestAClock()
        {
            Stage stage = Crowd(4);
            int before = stage.View.Sprites.Count(draw => draw.Layer == SpriteLayer.Overhead);
            foreach (Npc npc in stage.World.Floor.NpcList)
            {
                npc.Brain.Mood = NpcMood.Search;
                npc.Brain.MoodLeft = 3f;
            }

            stage.Draw();
            Assert.That(stage.Shown("icons/marker_question").Count(), Is.EqualTo(5));
            int all = stage.View.Sprites.Count(draw => draw.Layer == SpriteLayer.Overhead) - before - 5;
            foreach (Npc npc in stage.World.Floor.NpcList.Skip(Tuning.SignSearchersMax))
            {
                npc.Brain.Mood = NpcMood.Calm;
            }

            stage.Draw();
            int few = stage.View.Sprites.Count(draw => draw.Layer == SpriteLayer.Overhead) - before - Tuning.SignSearchersMax;
            Assert.That(all, Is.EqualTo(few), "Fünf Suchende tragen nicht mehr Uhren als die erlaubten.");
        }

        [Test]
        public void WhoEntersStandsInARing()
        {
            Stage stage = Crowd(5);
            int before = stage.View.Sprites.Count;
            EntranceState entrance = stage.World.Floor.Entrance;
            entrance.ActorId = stage.World.Npc.Id;
            entrance.Role = EntranceRole.Psycho;
            entrance.Total = 1f;
            entrance.Left = 0.5f;
            stage.Draw();
            Assert.That(stage.View.Sprites.Count, Is.GreaterThan(before));
        }

        private static Stage Crowd(int floor)
        {
            var map = new TestMap(new[]
            {
                "##############",
                "#............#",
                "#..n.n.n.n.n.#",
                "#............#",
                "#..A....B....#",
                "##############"
            });
            return new Stage(new TestWorld(map, floor: floor), TestContent.Real);
        }
    }
}
