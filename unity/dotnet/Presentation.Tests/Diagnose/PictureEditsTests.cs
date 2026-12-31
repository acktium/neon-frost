using NeonFrost.Core.Content;
using NeonFrost.Core.Tests.Content;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Presentation.Diagnose;
using NUnit.Framework;

namespace NeonFrost.Presentation.Tests.Diagnose
{
    /// <summary>Der Bildtest versetzt nur die Startpunkte der gewünschten Karte; alles andere bleibt, wie es im Ordner steht.</summary>
    public sealed class PictureEditsTests
    {
        [Test]
        public void OnlyTheChosenLevelStartsElsewhere()
        {
            var original = new DirectoryContentSource(RealContent.ContentFolder);
            var moved = StartPlaces.Edit(original, StartPlaces.Move("e06_v01", (1600, 2100), (1560, 1900)));

            ContentDb before = ContentLoader.Load(original).Db;
            ContentLoadResult after = ContentLoader.Load(moved);

            Assert.That(after.IsLoaded, Is.True, after.Problems.Format());
            Assert.That(after.Db.Levels["e06_v01"].BigStart.X, Is.EqualTo(1600f));
            Assert.That(after.Db.Levels["e06_v01"].SmallStart.Y, Is.EqualTo(1900f));
            Assert.That(after.Db.Levels["e06_v02"].BigStart, Is.EqualTo(before.Levels["e06_v02"].BigStart));
        }

        [Test]
        public void AnEditThatHitsNothingIsAnError()
        {
            var original = new DirectoryContentSource(RealContent.ContentFolder);

            Assert.That(() => StartPlaces.Edit(original, new ContentEdit("weather.json", "gibtesnicht", "")), Throws.ArgumentException);
        }

        [TestCase("blizzard")]
        [TestCase("regen")]
        public void ThePictureTestCanChooseTheWeather(string weather)
        {
            IContentSource source = StartPlaces.Edit(new DirectoryContentSource(RealContent.ContentFolder), PictureEdits.Weather(weather));
            Assert.That(ContentLoader.Load(source).Db.Tuning.Weather.StartState, Is.EqualTo(weather));
        }

        [Test]
        public void ThePictureTestCanChooseTheWeatherOfASeason()
        {
            IContentSource source = StartPlaces.Edit(new DirectoryContentSource(RealContent.ContentFolder),
                PictureEdits.SeasonWeather("summer", "platzregen"));
            ContentLoadResult loaded = ContentLoader.Load(source);
            Assert.That(loaded.IsLoaded, Is.True, loaded.Problems.Format());
        }

        [Test]
        public void EveryPictureSceneHasItsOwnNameAndAKnownLevel()
        {
            ContentDb content = TestContent.Real;
            var scenes = PictureScene.All();
            Assert.That(scenes.ConvertAll(scene => scene.Name), Is.Unique);
            Assert.That(scenes.FindAll(scene => scene.Level.Length > 0 && !content.Levels.Contains(scene.Level)), Is.Empty);
        }

        [Test]
        public void WithoutTasksAndWithEarlyPatrolsTheContentStillLoads()
        {
            IContentSource source = StartPlaces.Edit(new DirectoryContentSource(RealContent.ContentFolder), PictureEdits.NoTasks("e01_v01"),
                PictureEdits.EarlyIncidents());
            ContentLoadResult loaded = ContentLoader.Load(source);
            Assert.That(loaded.IsLoaded, Is.True, loaded.Problems.Format());
            Assert.That(loaded.Db.Levels["e01_v01"].Objectives, Is.Empty);
        }
    }
}
