using System;
using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Model
{
    /// <summary>Läuft über alle Zustände, auch über jeden neuen: Jeder steht in StatusTable, wird gemeldet und endet von selbst.</summary>
    public sealed class StatusKindTests
    {
        private static StatusKind[] Kinds => (StatusKind[])Enum.GetValues(typeof(StatusKind));

        [TestCaseSource(nameof(Kinds))]
        public void EveryStatusHasOneRowInTheTable(StatusKind kind)
        {
            Assert.That(StatusTable.All.Count(entry => entry.Kind == kind), Is.EqualTo(1),
                "Ergänze in Core/Model/State/StatusTable.cs eine Zeile für " + kind + ".");
            Assert.That(StatusTable.All.Count(entry => entry.Key == StatusTable.Of(kind).Key), Is.EqualTo(1), "Kennung doppelt");
        }

        [TestCaseSource(nameof(Kinds))]
        public void EveryStatusHasAWordForTheHud(StatusKind kind)
        {
            Assert.That(TestContent.Real.Texts.Keys, Does.Contain("hud." + StatusTable.Of(kind).Key), "Wort fehlt in texts/hud.json");
        }

        [TestCaseSource(nameof(Kinds))]
        public void EveryStatusIsReportedAndEndsByItself(StatusKind kind)
        {
            var world = new TestWorld("######", "#A..u#", "######");
            Assert.That(StatusService.Start(world.Context, world.Npc, kind, 0.5f, world.Big.Id, SourceSide.Brother), Is.True);
            Assert.That(world.Npc.Status.Has(kind), Is.True);
            Assert.That(world.StepUntil(() => !world.Npc.Status.Has(kind), 1f), Is.True);
            Assert.That(world.CountEvents(SimEventKind.StatusEnded), Is.EqualTo(1));
        }

        [TestCaseSource(nameof(Kinds))]
        public void TheStrongerSourceCountsAndTheEndRestoresTheRestStrength(StatusKind kind)
        {
            var world = new TestWorld("######", "#A..u#", "######");
            StatusState status = world.Npc.Status;
            float rest = StatusTable.Of(kind).RestStrength;
            foreach (float strength in new[] { rest - 0.2f, rest - 0.4f, rest - 0.1f })
            {
                StatusService.StartWithStrength(world.Context, world.Npc, kind, 0.5f, strength, world.Big.Id, SourceSide.Brother);
            }

            Assert.That(status.Strength(kind), Is.EqualTo(rest - 0.4f).Within(0.001f));
            StatusService.End(world.Context, world.Npc, kind);
            Assert.That(status.Strength(kind), Is.EqualTo(rest));
        }
    }
}
