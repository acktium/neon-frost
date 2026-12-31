using System;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Run
{
    /// <summary>
    /// Macht aus dem Stand vom Ebenenbeginn den Spielstand für jetzt. Die Ebene beginnt beim Fortsetzen von vorn, aber
    /// verbrauchte Klon-Chips bleiben verbraucht, und wer geht, während alle liegen, bezahlt so, als wäre er geblieben.
    /// </summary>
    internal static class Checkpoint
    {
        /// <summary>Was es kostet, den Lauf jetzt zu verlassen; Settle verrechnet genau das.</summary>
        public static LeaveCost CostOf(ContentDb content, RunState run, FloorState floor)
        {
            if (floor.Defeat.AllDownSeconds <= 0f)
            {
                return LeaveCost.Nothing;
            }

            return run.Chips > 0 ? LeaveCost.Chip : Setback.IsAllowed(content.Tuning, run) ? LeaveCost.Setback : LeaveCost.RunEnds;
        }

        /// <param name="floorStart">Text vom Beginn der Ebene aus SaveWriter.</param>
        /// <returns>Der Spielstand; null, wenn der Lauf damit zu Ende wäre.</returns>
        public static SaveGame Settle(ContentDb content, RunState run, FloorState floor, string floorStart)
        {
            LeaveCost cost = CostOf(content, run, floor);
            RunState saved = SaveCodec.Read(content, floorStart, run.Options, out bool _, out ProblemList problems)
                ?? throw new InvalidOperationException("Der eigene Zwischenstand ist unlesbar:\n" + problems.Format());
            saved.Chips = System.Math.Max(0, saved.Chips - floor.Defeat.ChipsUsed);
            saved.Statistics.ChipsUsed += floor.Defeat.ChipsUsed;

            // Gespielte Zeit ist gespielt, auch wenn die Ebene von vorn beginnt.
            saved.Statistics.PlaySeconds = run.Statistics.PlaySeconds;
            if (cost == LeaveCost.RunEnds)
            {
                return null;
            }

            if (cost != LeaveCost.Nothing)
            {
                Pay(content, saved, cost, floor);
            }

            return SaveCodec.Describe(content, saved, SaveWriter.Write(saved, isResting: false));
        }

        // Dieselbe Reihenfolge wie im Spiel: erst der Chip, dann der Rückfall.
        private static void Pay(ContentDb content, RunState saved, LeaveCost cost, FloorState floor)
        {
            if (cost == LeaveCost.Chip)
            {
                saved.Chips = System.Math.Max(0, saved.Chips - 1);
                saved.Statistics.ChipsUsed++;
                return;
            }

            saved.Credits = Setback.CreditsAfter(content.Tuning, saved.Credits);
            saved.Setbacks++;
            saved.Floor--;
            saved.Level = FloorBuilder.PickLevel(content, saved);
            foreach (Player player in floor.Players)
            {
                float health = player.MaxHealth * content.Tuning.Revive.SetbackHealthFraction;
                HealService.InitializeLoadout(saved.LoadoutOf(player.Brother), health);
            }
        }
    }
}
