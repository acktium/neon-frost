using System;
using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Presentation.Frame;
using NUnit.Framework;

namespace NeonFrost.Presentation.Tests.World
{
    /// <summary>Prüft, was man von den Klon-Tanks sieht: die Gestalt im Glas, den Ring vor dem Aussteigen, das Warnlicht.</summary>
    public sealed class OutbreakPainterTests
    {
        private static readonly Lazy<ContentDb> Tanks = new Lazy<ContentDb>(LoadTanks);

        [Test]
        public void ABreakShowsWhereAndWhenTheCloneClimbsOut()
        {
            var world = new TestWorld(new TestMap("##########", "#A.......#", "#........#", "#....c...#", "#........#", "#........#",
                "##########"), content: Tanks.Value);
            world.Step();
            var stage = new Stage(world, Tanks.Value);
            Assert.That(stage.Shown("chars/zombie/").Count(), Is.EqualTo(1), "Im heilen Tank schwebt eine Gestalt.");
            Assert.That(Marks(stage), Is.Zero);

            PropDamageService.Break(world.Context, world.Floor.Props[0], world.Big.Id, SourceSide.Brother);
            world.Step();
            stage.Draw(world.Events);
            Assert.That(stage.Shown("chars/zombie/").Count(), Is.Zero);
            Assert.That(Marks(stage), Is.GreaterThan(4), "Der grüne Ring zeigt den Ort.");

            // Lichtblitze kommen gedämpft an (scene.json), auch dieser.
            float bright = 0.58f * Tanks.Value.Tuning.Scene.Flicker.FlashLightFactor;
            int pulses = 0;
            for (int i = 0; i < 7 * Sim.TickRate; i++)
            {
                world.Step();
                stage.Draw();
                pulses += stage.View.Lights.Any(light => light.Color.R > 200 && light.Color.G < 100 && light.Intensity > bright) ? 1 : 0;
            }

            Assert.That(pulses, Is.InRange(3, 12), "Wenige weiche Pulse, kein Flackern.");
            Assert.That(Marks(stage), Is.Zero);
        }

        private static int Marks(Stage stage)
        {
            return stage.View.Sprites.Count(draw => draw.Layer == SpriteLayer.GroundMark && draw.Color.G == 220 && draw.Color.B == 120);
        }

        private static ContentDb LoadTanks()
        {
            MemoryContentSource source = TestContent.CreateSource();
            ContentLoadResult content = ContentLoader.Load(source.With("tuning/outbreak.json",
                source.ReadText("tuning/outbreak.json").Replace("\"lab_tank\"", "\"crate\"")));
            Assert.That(content.Problems.Format(), Is.Empty);
            return content.Db;
        }
    }
}
