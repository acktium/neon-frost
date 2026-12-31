using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Run
{
    /// <summary>Nennt, wie eine Ebene für den Bot ausging.</summary>
    public enum BotOutcome
    {
        Done,

        /// <summary>Alle lagen ohne Klon-Chip: eine Ebene zurück, der Lauf geht weiter.</summary>
        Setback,

        /// <summary>Alle lagen, und es gab weder Klon-Chip noch Rückfall: Der Lauf ist zu Ende.</summary>
        Dead,

        /// <summary>Lange kein Fortschritt, auch nach einem Versuch, sich loszureißen; Place und Reason sagen, wo und woran.</summary>
        Stuck,

        /// <summary>Die erlaubten Schritte sind aufgebraucht.</summary>
        OutOfSteps
    }

    /// <summary>Hält das Ergebnis einer Ebene oder Etage.</summary>
    public sealed class BotFloorResult
    {
        internal BotFloorResult(GameSession session, FloorState floor, string level, BotOutcome outcome, string reason)
        {
            Floor = floor.Number;
            Stage = floor.Def.Stages.Count > 0 ? floor.Stage : 0;
            IsFloorDone = outcome == BotOutcome.Done && floor.Stage == floor.Def.LastStage;
            Level = level;
            Outcome = outcome;
            Steps = floor.Tick;
            Reason = reason;
            Place = floor.Players[0].Pos;
            Downs = session.Run.Statistics.Downs;
            Kills = session.Run.Statistics.Kills;
        }

        public int Floor { get; }

        /// <summary>Etage ab 1; 0 auf Ebenen ohne Etagen.</summary>
        public int Stage { get; }

        /// <summary>Wahr, wenn damit die ganze Ebene geschafft ist, nicht nur eine Etage.</summary>
        public bool IsFloorDone { get; }
        public string Level { get; }
        public BotOutcome Outcome { get; }

        /// <summary>Schritte seit Beginn der Ebene (60 je Sekunde).</summary>
        public int Steps { get; }

        /// <summary>Wo der erste Bruder zuletzt stand, in Weltpixeln.</summary>
        public Vec2 Place { get; }

        /// <summary>Was offen war, auf Deutsch; leer, wenn die Ebene geschafft ist.</summary>
        public string Reason { get; }

        /// <summary>Niedergänge im ganzen Lauf bis hierher.</summary>
        public int Downs { get; }

        public int Kills { get; }
    }

    /// <summary>
    /// Lässt zwei Bots einen Lauf spielen, nur über Eingaben und Entscheidungen, wie sie auch Menschen geben. Seine Ergebnisse
    /// zeigen Sackgassen und Abstürze; für die Balance sind sie nur ein Vergleich (W-20).
    /// </summary>
    public sealed class BotRun
    {
        // Erst losreißen, dann aufgeben. Wer nur hin und her läuft, macht lange Wege, aber keine Fortschritte.
        private const int BreakLooseAfterTicks = 25 * Sim.TickRate;
        private const int BreakLooseTicks = 7 * Sim.TickRate;
        private const int OnlyWalkingTicks = 120 * Sim.TickRate;

        private const int GiveUpAfterTicks = 4 * Sim.TickRate;

        private readonly GameSession session;
        private readonly IBotWatcher watcher;
        private readonly BotBrother big = new BotBrother(BrotherId.Big);
        private readonly BotBrother small = new BotBrother(BrotherId.Small);
        private int noWayTicks;
        private int firstObjective;
        private int lastProgressTick;
        private int lastDeedTick;
        private int looseUntilTick;
        private bool isLooseUsed;
        private int hits;
        private int lastProgressMark;
        private Vec2 lastProgressPos;

        /// <param name="build">Feste Ausrüstung für Vergleiche; null heißt: Startausrüstung der Klassen.</param>
        /// <param name="watcher">Sieht jedem Schritt zu; null ohne.</param>
        public BotRun(ContentDb content, RunSetup setup, BotBuild build = null, IBotWatcher watcher = null)
        {
            session = build == null ? GameSession.StartRun(content, setup) : build.Start(content, setup);
            this.watcher = watcher;
        }

        public GameSession Session => session;

        /// <summary>Spielt die laufende Ebene oder Etage, bis sie geschafft oder gescheitert ist, höchstens so viele Schritte.</summary>
        public BotFloorResult PlayFloor(int maxSteps)
        {
            GoOn();
            big.Forget();
            small.Forget();
            FloorState floor = session.Floor;
            string level = session.Run.Level;
            noWayTicks = 0;
            firstObjective = 0;
            lastProgressTick = 0;
            lastProgressMark = -1;
            lastDeedTick = 0;
            looseUntilTick = 0;
            isLooseUsed = false;
            hits = 0;
            for (int i = 0; i < maxSteps; i++)
            {
                BotGoal goal = GoalOf(floor);
                bool isLoose = floor.Tick < looseUntilTick;
                var input = new TickInput(big.Think(session.Context, goal, isLoose), small.Think(session.Context, goal, isLoose));
                watcher?.BeforeStep(session);
                IReadOnlyList<SimEvent> events = session.Step(input);
                watcher?.AfterStep(session, events);
                CountHits(floor, events);
                if (floor.Outcome != FloorOutcome.Running)
                {
                    if (session.Phase == SessionPhase.Summit)
                    {
                        session.Execute(RunCommand.Decide(0, 0));
                    }

                    return Result(floor, level, OutcomeOf(floor.Outcome));
                }

                if (!HasProgressed(floor))
                {
                    return Result(floor, level, BotOutcome.Stuck);
                }
            }

            return Result(floor, level, BotOutcome.OutOfSteps);
        }

        private static BotOutcome OutcomeOf(FloorOutcome outcome)
        {
            return outcome == FloorOutcome.Completed ? BotOutcome.Done
                : outcome == FloorOutcome.Setback ? BotOutcome.Setback
                : BotOutcome.Dead;
        }

        // Der Aufzug fährt ohne Aussicht. Am Lagerfeuer nimmt jeder das erste Angebot; ein Klon-Chip wird gekauft, sobald das Geld reicht.
        private void GoOn()
        {
            session.Execute(RunCommand.FinishRide());
            if (session.Phase != SessionPhase.Rest)
            {
                return;
            }

            for (int i = 0; i < RunState.BrotherCount; i++)
            {
                IReadOnlyList<string> offers = session.Run.Rest.OffersOf((BrotherId)i);
                if (offers.Count > 0)
                {
                    session.Execute(RunCommand.ChooseMod((BrotherId)i, offers[0]));
                }
            }

            session.Execute(RunCommand.BuyChip());
            session.Execute(RunCommand.FinishRest());
        }

        private BotGoal GoalOf(FloorState floor)
        {
            // Führt zum ersten Auftrag gerade kein Weg, kommt nach einer Weile der nächste dran.
            noWayTicks = big.HasPath || small.HasPath ? 0 : noWayTicks + 1;
            if (noWayTicks > GiveUpAfterTicks)
            {
                noWayTicks = 0;
                firstObjective++;
            }

            for (int i = 0; i < floor.Objectives.Count; i++)
            {
                Objective objective = floor.Objectives[(i + firstObjective) % floor.Objectives.Count];
                if (objective.IsResolved || objective.Def.IsSide
                    || !session.Context.Blocks.Goal(objective.Def.Id).TryFindGoal(floor, objective, out Vec2 pos))
                {
                    continue;
                }

                return GoalAt(floor, objective, pos);
            }

            return floor.Elevator.IsOpen ? new BotGoal(floor.Elevator.Pos, 0, false) : default;
        }

        // Geiseln spricht man an, Geräte mit einer Handlung benutzt man; alles andere wird beschossen.
        private static BotGoal GoalAt(FloorState floor, Objective objective, Vec2 pos)
        {
            foreach (int id in objective.Targets)
            {
                Npc npc = floor.FindNpc(id);
                if (npc != null && npc.Pos == pos)
                {
                    return new BotGoal(pos, id, npc.Origin.Role != SpawnRole.Hostage);
                }

                Prop prop = floor.FindProp(id);
                if (prop != null && prop.Pos == pos)
                {
                    return new BotGoal(pos, id, prop.Def.Interaction == null);
                }
            }

            return new BotGoal(pos, 0, true);
        }

        // Auch ein langer Kampf ist Fortschritt, solange die Brüder jemandem wehtun.
        private void CountHits(FloorState floor, IReadOnlyList<SimEvent> events)
        {
            foreach (SimEvent happened in events)
            {
                bool isBrother = happened.SourceId == floor.Players[0].Id || happened.SourceId == floor.Players[floor.Players.Count - 1].Id;
                bool isDeed = happened.Kind == SimEventKind.Hit && happened.Amount + happened.Amount2 > 0f
                    || happened.Kind == SimEventKind.PropDestroyed || happened.Kind == SimEventKind.Unlocked
                    || happened.Kind == SimEventKind.ElevatorOpened;
                hits += isBrother && isDeed || happened.Kind == SimEventKind.ElevatorOpened ? 1 : 0;
            }
        }

        // Fortschritt heißt: jemand getroffen oder besiegt, ein Ziel weiter oder ein gutes Stück gelaufen.
        private bool HasProgressed(FloorState floor)
        {
            const float FarPx = 260f;
            int mark = session.Run.Statistics.Kills * 1000 + session.Run.Statistics.Revives + hits;
            foreach (Objective objective in floor.Objectives)
            {
                mark += 100000 * (objective.State.Progress + (objective.IsResolved ? 1 : 0));
                foreach (int id in objective.Targets)
                {
                    // Auch ein Boss, der langsam Leben verliert, ist Fortschritt.
                    mark -= floor.FindActor(id) is Npc npc ? (int)(npc.HealthFraction * 100f) : 0;
                }
            }

            Vec2 pos = floor.Players[0].Pos;
            if (mark != lastProgressMark)
            {
                lastDeedTick = floor.Tick;
                isLooseUsed = false;
            }

            if (mark != lastProgressMark || Vec2.Distance(pos, lastProgressPos) > FarPx)
            {
                lastProgressMark = mark;
                lastProgressPos = pos;
                lastProgressTick = floor.Tick;
            }

            if (floor.Tick - lastProgressTick < BreakLooseAfterTicks || floor.Tick < looseUntilTick)
            {
                return floor.Tick - lastDeedTick < OnlyWalkingTicks;
            }

            // Einmal losreißen: Kampf und Beute lassen und den nächsten Auftrag versuchen. Hilft das nicht, steckt er fest.
            bool canBreakLoose = !isLooseUsed;
            isLooseUsed = true;
            looseUntilTick = floor.Tick + BreakLooseTicks;
            firstObjective++;
            return canBreakLoose;
        }

        private BotFloorResult Result(FloorState floor, string level, BotOutcome outcome)
        {
            return new BotFloorResult(session, floor, level, outcome, outcome == BotOutcome.Done ? "" : ReasonOf(floor));
        }

        private string ReasonOf(FloorState floor)
        {
            string way = big.HasPath && small.HasPath ? "" : ", kein Weg dorthin";
            foreach (Objective objective in floor.Objectives)
            {
                if (!objective.IsResolved && !objective.Def.IsSide)
                {
                    return "offen: " + objective.Def.Name + " (" + objective.State.Progress + " von " + objective.State.Total + ")" + way;
                }
            }

            return "Aufträge erledigt, Aufzug nicht erreicht" + way;
        }
    }
}
