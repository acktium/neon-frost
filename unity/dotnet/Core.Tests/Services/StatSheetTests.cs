using System;
using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Services;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Services
{
    /// <summary>Prüft das Rechenblatt und dass Dauerwirkungen aus JSON den richtigen Wert treffen.</summary>
    public sealed class StatSheetTests
    {
        [Test]
        public void ExplainShowsTheWholeCalculationInGerman()
        {
            StatSheet sheet = new StatSheet().Start(Stat.MoveSpeed, 265f);
            sheet.Multiply(StatSourceKind.Permanent, "Reflexbeine", 1.12f);
            sheet.Multiply(StatSourceKind.Temporary, "nichts", 1f);
            sheet.Add(StatSourceKind.Permanent, "Schuhe", 5f);
            Assert.That(sheet.Value, Is.EqualTo(302.4f).Within(0.01f));
            Assert.That(sheet.Explain(), Is.EqualTo("302,4 = 265 + 5 (Schuhe) × 1,12 (Reflexbeine)"));
        }

        [Test]
        public void EveryValueFromJsonHasTheSameNameInTheCode()
        {
            string[] fromJson = Enum.GetNames(typeof(StatKind));
            Assert.That(Enum.GetNames(typeof(Stat)).Take(fromJson.Length), Is.EqualTo(fromJson));
        }

        [Test]
        public void ClassPassiveChangesTheValueAndNamesItsSource()
        {
            var world = new TestWorld("########", "#A.....#");
            float value = PlayerStats.Of(world.Context, world.Big, Stat.CreditGain, 100f);
            Assert.That(value, Is.Not.EqualTo(100f));
            Assert.That(world.Context.Sheet.Explain(), Does.Contain(world.Big.Class.Name));
        }

        [Test]
        public void SpeedExplanationMatchesTheRealSpeed()
        {
            GameSession session = GameSession.StartRun(TestContent.Db, new RunSetup(1, TestContent.Class, ""));
            Assert.That(Preview.ExplainSpeed(session, session.Floor.Players[0]), Does.StartWith(
                session.Floor.Players[0].Class.SpeedPxPerSecond.ToString("0") + " = "));
        }
    }
}
