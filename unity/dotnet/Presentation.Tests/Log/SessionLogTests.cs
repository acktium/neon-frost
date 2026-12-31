using System;
using System.Collections.Generic;
using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Model;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Presentation.App;
using NeonFrost.Presentation.Log;
using NeonFrost.Presentation.Tests.Ui;
using NUnit.Framework;

namespace NeonFrost.Presentation.Tests.Log
{
    /// <summary>Prüft das Protokoll einer Partie: jede Zeile lesbar, Aufnahmen alle zehn Sekunden, Schaden summiert, nie störend.</summary>
    public sealed class SessionLogTests
    {
        private const string FirstSlot = SaveNames.LogPrefix + "1";
        private static readonly SimEvent[] Nothing = Array.Empty<SimEvent>();

        private MemorySaveStore saves;
        private SessionLog log;
        private GameSession session;

        [SetUp]
        public void Begin()
        {
            saves = new MemorySaveStore();
            log = new SessionLog(saves);
            session = GameSession.StartRun(TestContent.Db, new RunSetup(3UL, "runner", "runner"));
        }

        private Player Big => session.Floor.PlayerOf(BrotherId.Big);

        // Nur die gestellten Ereignisse zählen; das echte Geschehen eines leeren Schritts ist hier uninteressant.
        private void Step(params SimEvent[] events)
        {
            session.Step(default);
            Big.InvulnerableLeft = 1f;
            session.Floor.PlayerOf(BrotherId.Small).InvulnerableLeft = 1f;
            log.NoteStep(session, session.Floor, events);
        }

        private JsonValue[] Lines()
        {
            log.Rest(session);
            Assert.That(saves.TryLoad(FirstSlot, out string text), Is.True);
            return text.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(Parse).ToArray();
        }

        private static JsonValue Parse(string line)
        {
            var problems = new ProblemList();
            JsonValue value = JsonReader.Read("protokoll", line, problems);
            Assert.That(problems.Format(), Is.Empty, line);
            return value;
        }

        private static string KindOf(JsonValue line)
        {
            return line.Find("art").Value.Text;
        }

        private JsonValue Only(string kind)
        {
            return Lines().Single(line => KindOf(line) == kind);
        }

        [Test]
        public void ASessionStartsWithRunAndFloor()
        {
            Step();
            JsonValue[] lines = Lines();
            Assert.That(lines.Take(2).Select(KindOf), Is.EqualTo(new[] { "start", "floor" }));
            Assert.That(lines[1].Find("karte").Value.Text, Is.EqualTo(session.Run.Level));
            Assert.That(lines[1].Find("brueder").Value.Items.Count, Is.EqualTo(session.Floor.Players.Count));
        }

        [Test]
        public void SnapshotsComeEveryTenSeconds()
        {
            const int Snapshots = 3;
            for (int i = 0; i <= Snapshots * SessionLog.SnapSeconds * Sim.TickRate; i++)
            {
                Step();
            }

            float[] times = Lines().Where(line => KindOf(line) == "snap").Select(line => (float)line.Find("bei").Value.Number).ToArray();
            Assert.That(times.Length, Is.EqualTo(Snapshots));
            for (int i = 0; i < Snapshots; i++)
            {
                Assert.That(times[i], Is.EqualTo((i + 1) * SessionLog.SnapSeconds).Within(0.11f));
            }
        }

        [Test]
        public void EveryKindOfEventGetsItsLine()
        {
            Step();
            Npc npc = session.Floor.Npcs[0];
            Objective objective = session.Floor.Objectives[0];
            objective.State.Status = ObjectiveStatus.Done;
            Step(new SimEvent(SimEventKind.Death, Big.Id, npc.Id, key: npc.Kind, flags: HitFlags.Elite),
                new SimEvent(SimEventKind.Death, Big.Id, npc.Id, key: npc.Kind),
                new SimEvent(SimEventKind.ObjectiveChanged, targetId: objective.Id, key: "done"),
                new SimEvent(SimEventKind.PickedUp, Big.Id, key: "medkit", amount2: 35f),
                new SimEvent(SimEventKind.PickedUp, Big.Id, key: "credits"),
                new SimEvent(SimEventKind.ItemUsed, Big.Id, key: "medkit"),
                new SimEvent(SimEventKind.ModInstalled, Big.Id, key: "hp"),
                new SimEvent(SimEventKind.Hit, npc.Id, Big.Id, amount: 5f, key: "ballistic"),
                new SimEvent(SimEventKind.Downed, npc.Id, Big.Id),
                new SimEvent(SimEventKind.Revived, 0, Big.Id, key: "chip"),
                new SimEvent(SimEventKind.ChipsChanged, amount: -1f, amount2: 2f));
            string[] kinds = Lines().Select(KindOf).ToArray();
            Assert.That(kinds, Is.EqualTo(new[]
            {
                "start", "floor", "kill", "mission", "pickup", "item", "mod", "down", "revive", "chip"
            }));
            Assert.That(Only("down").Find("durch").Value.Text, Is.EqualTo(npc.Kind + "/ballistic"));
        }

        [Test]
        public void DamageIsSummedPerFloorAndSource()
        {
            Step();
            int npc = session.Floor.Npcs[0].Id;
            string kind = session.Floor.Npcs[0].Kind;
            Step(new SimEvent(SimEventKind.Hit, npc, Big.Id, amount: 5f, amount2: 2f, key: "ballistic"));
            Step(new SimEvent(SimEventKind.Hit, npc, Big.Id, amount: 3f, key: "ballistic"),
                new SimEvent(SimEventKind.Hit, 0, Big.Id, amount: 1f, key: "fire"),
                new SimEvent(SimEventKind.Hit, Big.Id, npc, amount: 50f, key: "ballistic"));
            log.Rest(null);
            JsonValue end = Only("floor_end");
            Assert.That(end.Find("grund").Value.Text, Is.EqualTo("verlassen"));
            Assert.That(end.Find("schaden_big").Value.Number, Is.EqualTo(11d));
            Assert.That(end.Find("schaden_small").Value.Number, Is.EqualTo(0d));
            JsonValue sources = end.Find("schaden_durch").Value;
            Assert.That(sources.Find(kind + "/ballistic").Value.Number, Is.EqualTo(10d));
            Assert.That(sources.Find("umwelt/fire").Value.Number, Is.EqualTo(1d));
            Assert.That(sources.Members.Count, Is.EqualTo(2));
        }

        [Test]
        public void HitchesAreNotedButNotEveryOne()
        {
            for (int i = 0; i < 3 * Sim.TickRate; i++)
            {
                Step();
            }

            log.NoteFrame(0.016f);
            log.NoteFrame(0.3f);
            log.NoteFrame(0.3f);
            Assert.That(Only("hitch").Find("ms").Value.Number, Is.EqualTo(300d));
        }

        [Test]
        public void AFailingStoreNeverStopsTheGame()
        {
            var store = new BrokenStore();
            log = new SessionLog(store);
            Step();
            log.Rest(session);
            Assert.That(log.HasFailed, Is.True);
            store.IsBroken = false;
            Step(new SimEvent(SimEventKind.ItemUsed, Big.Id, key: "medkit"));
            log.Rest(session);
            Assert.That(log.HasFailed, Is.False);
            Assert.That(store.TryLoad(FirstSlot, out string text) && text.Contains("\"floor\"") && text.Contains("\"item\""), Is.True);
        }

        [Test]
        public void EverySessionGetsItsOwnSlotUntilTheyAreUsedUp()
        {
            for (int i = 0; i <= LogFile.SlotCount; i++)
            {
                var file = new LogFile(saves);
                file.Add("{\"nummer\":" + i + "}");
                file.Save();
            }

            Assert.That(saves.TryLoad(FirstSlot, out string first) && first.Contains(":" + LogFile.SlotCount), Is.True);
            Assert.That(
                saves.TryLoad(SaveNames.LogPrefix + LogFile.SlotCount, out string last) && last.Contains(":" + (LogFile.SlotCount - 1)),
                Is.True);
            Assert.That(saves.TryLoad(SaveNames.LogPrefix + (LogFile.SlotCount + 1), out string _), Is.False);
        }

        [Test]
        public void TheGameWritesItsOwnLog()
        {
            var driver = new AppDriver(saves);
            driver.StartRun();
            driver.Wait(1f);
            driver.Tap(NeonFrost.Presentation.Input.GameKey.Escape);
            Assert.That(saves.TryLoad(FirstSlot, out string text), Is.True);
            string[] kinds = text.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(line => KindOf(Parse(line))).ToArray();
            Assert.That(kinds.Take(2), Is.EqualTo(new[] { "start", "floor" }));
        }

        private sealed class BrokenStore : ISaveStore
        {
            private readonly MemorySaveStore inner = new MemorySaveStore();

            public bool IsBroken { get; set; } = true;

            public bool TryLoad(string name, out string text) => inner.TryLoad(name, out text);

            public bool TrySave(string name, string text) => !IsBroken && inner.TrySave(name, text);

            public bool TryRecover(string name, out string text) => inner.TryRecover(name, out text);

            public void Delete(string name) => inner.Delete(name);
        }
    }
}
