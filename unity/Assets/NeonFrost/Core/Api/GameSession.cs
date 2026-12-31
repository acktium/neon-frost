using System;
using System.Collections.Generic;
using NeonFrost.Core.Content;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Registry;
using NeonFrost.Core.Run;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Api
{
    /// <summary>
    /// Führt einen Lauf vom Start bis zum Ende. Spiel, Bot, Tests und Wiederholung benutzen alle diesen einen Weg:
    /// StartRun oder Resume, dann Step je Schritt und Execute für die seltenen Entscheidungen.
    /// </summary>
    public sealed class GameSession
    {
        // Eigener Zufallsstrom der Rast, getrennt von denen der Ebene.
        private const ulong RestStream = 7UL;

        private readonly List<SimEvent> events = new List<SimEvent>();
        private readonly ContentDb content;
        private readonly BlockLibrary blocks;
        private string checkpoint;

        // Preview braucht die Inhalte auch in der Rast, wo es keine Ebene gibt.
        internal ContentDb Content => content;

        private GameSession(ContentDb content, RunState run)
        {
            this.content = content;
            blocks = new BlockLibrary(content);
            Run = run;
        }

        public SessionPhase Phase { get; private set; }
        public RunState Run { get; }

        /// <summary>Laufende Ebene; in den übrigen Phasen die letzte, damit sie noch zu sehen ist. Nach Resume in die Rast null.</summary>
        public FloorState Floor => Context?.Floor;

        internal FloorContext Context { get; private set; }

        /// <summary>Beginnt einen neuen Lauf auf der ersten Ebene.</summary>
        public static GameSession StartRun(ContentDb content, RunSetup setup)
        {
            Defs.FloorDef first = FloorBuilder.FloorOf(content, setup.StartFloor);
            if (setup.StartStage > first.LastStage)
            {
                throw new ArgumentException("Ebene " + first.Number + " hat keine Etage " + setup.StartStage + ".");
            }

            var run = new RunState(setup.Seed, setup.Options)
            {
                Floor = setup.StartFloor,
                Stage = setup.StartStage > 0 ? setup.StartStage : first.StageOf(setup.Level),
                Level = setup.Level,
                Credits = content.Tuning.Economy.StartCredits,
                HolidayLevel = MathUtil.Clamp(setup.HolidayLevel, 0, content.Tuning.Run.HolidayMax),
                IsAlwaysWinter = setup.IsAlwaysWinter,
                City = new CityMemory { BrotherTrust = content.Tuning.Campfire.BrotherTrustStart }
            };
            for (int i = 0; i < RunState.BrotherCount; i++)
            {
                var brother = (BrotherId)i;
                if (setup.ClassOf(brother).Length > 0)
                {
                    run.SetLoadout(LoadoutService.CreateStart(content, brother, setup.ClassOf(brother)));
                }
            }

            run.MaxChips = run.IsSolo ? content.Tuning.Run.ChipsSolo : content.Tuning.Run.ChipsCoop;
            run.Chips = run.MaxChips;
            var session = new GameSession(content, run);
            session.EnterFloor();
            return session;
        }

        /// <summary>Setzt einen gespeicherten Lauf fort. Der Spielstand muss mit SaveGame.TryRead geprüft sein.</summary>
        public static GameSession Resume(ContentDb content, SaveGame save, RunOptions options = null)
        {
            RunState run = SaveCodec.Read(content, save.Text, options ?? new RunOptions(), out bool isResting, out ProblemList problems);
            if (run == null)
            {
                throw new InvalidOperationException("Der Spielstand passt nicht zu den Inhalten:\n" + problems.Format());
            }

            var session = new GameSession(content, run);
            if (isResting)
            {
                session.Phase = CampfireService.IsAtSummit(content, run) ? SessionPhase.Summit : SessionPhase.Rest;
            }
            else
            {
                session.EnterFloor();
            }

            return session;
        }

        /// <summary>
        /// Rechnet nach dem Laden einer Ebene vor, was sonst mitten im Spiel ruckelte (Wegenetze). Darf fehlen: Der Lauf bleibt
        /// auf die Zahl genau derselbe. Darum rufen Bot und Tests es nicht auf.
        /// </summary>
        public void Prepare()
        {
            if (Phase == SessionPhase.Floor)
            {
                PathFinder.Prepare(Context.Floor, content.Tuning);
            }
        }

        /// <summary>
        /// Rechnet einen Schritt von 1/60 s. Die Liste der Ereignisse gilt nur bis zum nächsten Aufruf.
        /// Außerhalb der Phase Floor geschieht nichts und die Liste ist leer.
        /// </summary>
        public IReadOnlyList<SimEvent> Step(in TickInput input)
        {
            events.Clear();
            if (Phase != SessionPhase.Floor)
            {
                return events;
            }

            Context.Input = input;
            Context.Floor.Tick++;
            Pipeline.Step(Context);
            if (Context.Floor.Outcome != FloorOutcome.Running)
            {
                LeaveFloor(Context.Floor.Outcome);
            }

            return events;
        }

        /// <summary>Führt eine Entscheidung aus oder lehnt sie ab; abgelehnt ändert sich nichts.</summary>
        public CommandResult Execute(in RunCommand command)
        {
            if (command.Kind == RunCommandKind.SetOptions)
            {
                Run.Options = command.Options ?? throw new ArgumentException("SetOptions braucht Options.");
                return CommandResult.Done;
            }

            if (command.Kind == RunCommandKind.FinishRide && Phase == SessionPhase.Elevator)
            {
                EnterFloor();
                return CommandResult.Done;
            }

            if (Phase == SessionPhase.Summit && command.Kind == RunCommandKind.Decide)
            {
                return DecideTheEnd(command);
            }

            if (Phase != SessionPhase.Rest || command.Kind == RunCommandKind.FinishRide)
            {
                return CommandResult.Refused("");
            }

            switch (command.Kind)
            {
                case RunCommandKind.ChooseMod:
                    return RestService.ChooseMod(content, Run, command.Brother, command.Key);
                case RunCommandKind.BuyChip:
                    return RestService.BuyChip(content, Run);
                case RunCommandKind.UndoMod:
                    return RestService.UndoMod(Run, command.Brother);
                case RunCommandKind.Decide:
                    return CampfireService.Decide(content, Run, command.Answer, command.OtherAnswer);
                case RunCommandKind.FinishRest:
                    RestService.Finish(content, Run);
                    EnterFloor();
                    return CommandResult.Done;
                default:
                    throw new ArgumentOutOfRangeException(nameof(command));
            }
        }

        /// <summary>
        /// Spielstand zum Weiterspielen: der Beginn der laufenden Ebene oder Etage oder die Rast mit allen Entscheidungen bis
        /// jetzt, ebenso auf der Spitze vor der Abstimmung. Im Aufzug ist es schon der Beginn der nächsten Etage.
        /// Nach dem Ende des Laufs gibt es keinen; dann ist das Ergebnis null.
        /// </summary>
        public SaveGame CreateSave()
        {
            switch (Phase)
            {
                case SessionPhase.Floor:
                    // Verbrauchte Chips und ein fälliger Rückfall gelten auch nach Verlassen und Fortsetzen.
                    return Checkpoint.Settle(content, Run, Context.Floor, checkpoint);
                case SessionPhase.Rest:
                case SessionPhase.Summit:
                    return SaveCodec.Describe(content, Run, SaveWriter.Write(Run, isResting: true));
                case SessionPhase.Elevator:
                    return SaveCodec.Describe(content, Run, SaveWriter.Write(Run, isResting: false));
                default:
                    return null;
            }
        }

        // Erst jetzt steht das Ende fest: Boss, Funde und die letzte Stimme zählen mit.
        private CommandResult DecideTheEnd(in RunCommand command)
        {
            CommandResult result = CampfireService.Decide(content, Run, command.Answer, command.OtherAnswer);
            if (result.IsDone)
            {
                Run.Ending = EndingRules.Of(content.Tuning.Endings, Run).Id;
                Phase = SessionPhase.Victory;
            }

            return result;
        }

        private void EnterFloor()
        {
            if (Run.Level.Length == 0)
            {
                Run.Level = FloorBuilder.PickLevel(content, Run);
            }

            checkpoint = SaveWriter.Write(Run, isResting: false);
            Context = FloorBuilder.Build(content, blocks, Run, events);
            Phase = SessionPhase.Floor;
        }

        private void LeaveFloor(FloorOutcome outcome)
        {
            foreach (Player player in Context.Floor.Players)
            {
                Run.SetLoadout(LoadoutService.Store(player));
            }

            if (outcome == FloorOutcome.Defeat)
            {
                Phase = SessionPhase.GameOver;
                return;
            }

            if (outcome == FloorOutcome.Setback)
            {
                // Was der Rückfall kostet (Credits, Leben), hat ReviveSystem schon verrechnet.
                Setback.FallBack(content, Run);
                EnterFloor();

                // Nach einem Rückfall gilt die längere Schutzzeit aus tuning/revive.
                foreach (Player player in Context.Floor.Players)
                {
                    player.InvulnerableLeft = System.MathF.Max(player.InvulnerableLeft, content.Tuning.Revive.SetbackInvulnerableSeconds);
                }

                return;
            }

            if (Run.Stage < FloorBuilder.FloorOf(content, Run.Floor).LastStage)
            {
                // Eine Etage ist keine Ebene: keine Rast, kein Implantat, kein Sieg.
                Run.Stage++;
                Run.Level = FloorBuilder.PickLevel(content, Run);
                Phase = SessionPhase.Elevator;
                return;
            }

            Run.Statistics.FloorsDone++;
            if (Run.Floor >= content.Tuning.Run.FloorCount)
            {
                // An dieser Marke erkennt auch ein Spielstand, dass nur noch die Abstimmung fehlt.
                Run.HighestFloorDone = Run.Floor;
                Phase = SessionPhase.Summit;
                return;
            }

            // Erst die Angebote, dann die Marke: RestService erkennt an ihr, ob die Ebene schon einmal geschafft war.
            RestService.Begin(content, blocks, Run, new Rng(FloorContext.SeedOf(Run), RestStream));
            Run.HighestFloorDone = System.Math.Max(Run.HighestFloorDone, Run.Floor);
            Run.Floor++;
            Run.Stage = 1;

            // Schon jetzt auslosen, damit auch der in der Rast gespeicherte Lauf auf dieselbe Karte führt.
            Run.Level = FloorBuilder.PickLevel(content, Run);
            Phase = SessionPhase.Rest;
        }
    }
}
