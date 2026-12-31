using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Model;
using NeonFrost.Core.Objectives;
using NeonFrost.Core.Services;

namespace NeonFrost.Core.Systems
{
    /// <summary>
    /// Führt alle offenen Aufträge, zahlt den Lohn und gibt dem Aufzug Strom, sobald kein Hauptauftrag mehr offen ist.
    /// Ein gescheiterter Auftrag gilt als aufgelöst: Er bringt nichts, sperrt die Brüder aber nicht ein.
    /// </summary>
    internal static class ObjectiveSystem
    {
        internal static void Step(FloorContext c)
        {
            bool isAnyOpen = false;
            foreach (Objective objective in c.Floor.ObjectiveList)
            {
                if (!objective.IsResolved)
                {
                    Advance(c, objective);
                }

                isAnyOpen |= !objective.IsResolved && !objective.Def.IsSide;
            }

            if (!isAnyOpen && !c.Floor.Elevator.IsOpen)
            {
                c.Floor.Elevator.IsOpen = true;
                c.Emit(new SimEvent(SimEventKind.ElevatorOpened, pos: c.Floor.Elevator.Pos));
            }
        }

        /// <summary>Nimmt mitten im Spiel einen Nebenauftrag an.</summary>
        public static Objective AddSide(FloorContext c, ObjectiveDef def)
        {
            var objective = new Objective(c.Floor.NextId(), def);
            c.Floor.ObjectiveList.Add(objective);
            c.Blocks.Goal(def.Id).Prepare(c, objective);
            Report(c, objective, "open");
            return objective;
        }

        /// <summary>Lohn eines Auftrags auf dieser Ebene ohne den Bonus für die leise Lösung.</summary>
        public static int RewardOf(ObjectiveDef def, int floor)
        {
            return def.RewardCredits + def.RewardCreditsPerFloor * floor;
        }

        private static void Advance(FloorContext c, Objective objective)
        {
            ObjectiveGoal goal = c.Blocks.Goal(objective.Def.Id);
            if (goal == null)
            {
                return;
            }

            int before = objective.State.Progress;
            goal.Step(c, objective);
            switch (objective.State.Status)
            {
                case ObjectiveStatus.Done:
                    Finish(c, objective);
                    break;
                case ObjectiveStatus.Failed:
                    Report(c, objective, "failed");
                    break;
                default:
                    if (objective.State.Progress != before)
                    {
                        Report(c, objective, "open");
                    }

                    break;
            }
        }

        private static void Finish(FloorContext c, Objective objective)
        {
            LootTuning loot = c.Tuning.Loot;
            int reward = RewardOf(objective.Def, c.Floor.Number);
            objective.State.WasSilent = c.Floor.Alarm.Count == 0 && !c.Floor.Police.WasWanted && string.IsNullOrEmpty(c.Floor.Def.Boss);
            if (objective.State.WasSilent)
            {
                reward += loot.SilentBonusCredits + loot.SilentBonusCreditsPerFloor * c.Floor.Number;
            }

            objective.State.RewardCredits = reward;
            c.Run.Statistics.ObjectivesDone++;
            Report(c, objective, "done");
            CreditService.Earn(c, reward, null);
        }

        private static void Report(FloorContext c, Objective objective, string key)
        {
            c.Emit(new SimEvent(SimEventKind.ObjectiveChanged, targetId: objective.Id, amount: objective.State.Progress,
                amount2: objective.State.Total, key: key));
        }
    }
}
