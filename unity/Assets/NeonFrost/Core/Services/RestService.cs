using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Registry;
using NeonFrost.Core.Run;

namespace NeonFrost.Core.Services
{
    /// <summary>
    /// Führt das Lagerfeuer zwischen zwei Ebenen. Hier gibt es keine Ebene und keinen Player; geändert wird nur RunState.
    /// GameSession ruft Begin beim Betreten und reicht die Entscheidungen der Brüder herein.
    /// </summary>
    internal static class RestService
    {
        // Die Oberfläche der Rast hat genau so viele Karten je Bruder.
        private const int OffersPerBrother = 3;

        /// <summary>
        /// Bereitet die Angebote vor: je Bruder drei Implantate, die er nicht hat und die programmiert sind. War die Ebene schon
        /// einmal geschafft (nach einem Rückfall), gibt es keine. Geheilt wird beim Betreten der nächsten Ebene (LoadoutService).
        /// </summary>
        public static void Begin(ContentDb content, BlockLibrary blocks, RunState run, Rng rng)
        {
            run.Rest.Clear();
            if (run.Floor <= run.HighestFloorDone)
            {
                return;
            }

            for (int i = 0; i < RunState.BrotherCount; i++)
            {
                BrotherLoadout loadout = run.LoadoutOf((BrotherId)i);
                if (loadout != null)
                {
                    List<string> choice = Offerable(content, blocks, loadout);
                    rng.Shuffle(choice);
                    run.Rest.OfferLists[i].AddRange(choice.GetRange(0, System.Math.Min(OffersPerBrother, choice.Count)));
                }
            }
        }

        private static List<string> Offerable(ContentDb content, BlockLibrary blocks, BrotherLoadout loadout)
        {
            var result = new List<string>();
            foreach (ModDef mod in content.Mods.All)
            {
                if (!loadout.ModList.Contains(mod.Id) && blocks.CanOffer(mod))
                {
                    result.Add(mod.Id);
                }
            }

            return result;
        }

        /// <summary>Merkt ein angebotenes Implantat vor; jeder Bruder genau eines. Eingebaut wird es erst beim Aufbruch.</summary>
        public static CommandResult ChooseMod(ContentDb content, RunState run, BrotherId brother, string mod)
        {
            BrotherLoadout loadout = run.LoadoutOf(brother);
            bool isOffered = false;
            foreach (string offer in run.Rest.OffersOf(brother))
            {
                isOffered |= offer == mod;
            }

            if (loadout == null || !isOffered || run.Rest.ChosenOf(brother).Length > 0)
            {
                return CommandResult.Refused("stations.no_offer");
            }

            run.Rest.ChosenMods[(int)brother] = mod;
            return CommandResult.Done;
        }

        /// <summary>Nimmt die Wahl zurück. In Spielständen von früher war sie schon eingebaut; dann bleibt sie es.</summary>
        public static CommandResult UndoMod(RunState run, BrotherId brother)
        {
            string chosen = run.Rest.ChosenOf(brother);
            if (chosen.Length == 0 || run.LoadoutOf(brother).ModList.Contains(chosen))
            {
                return CommandResult.Refused("stations.no_offer");
            }

            run.Rest.ChosenMods[(int)brother] = "";
            return CommandResult.Done;
        }

        /// <summary>Beim Aufbruch: baut ein, was gewählt ist, und räumt die Angebote weg.</summary>
        public static void Finish(ContentDb content, RunState run)
        {
            for (int i = 0; i < RunState.BrotherCount; i++)
            {
                string chosen = run.Rest.ChosenOf((BrotherId)i);
                if (chosen.Length > 0 && LoadoutService.AddMod(content, run.LoadoutOf((BrotherId)i), chosen))
                {
                    run.Statistics.Implants++;
                }
            }

            run.Rest.Clear();
        }

        /// <summary>Kauft den einen Klon-Chip des Laufs; abgelehnt mit Grund, wenn er nichts brächte oder das Geld fehlt.</summary>
        public static CommandResult BuyChip(ContentDb content, RunState run)
        {
            int price = Prices.OfChipAtRest(content.Tuning.Economy, run);
            string refusal = ChipRefusal(run, price);
            if (refusal != null)
            {
                return CommandResult.Refused(refusal);
            }

            run.Credits -= price;
            run.Statistics.SpentCredits += price;
            run.Chips++;
            run.IsChipBought = true;
            return CommandResult.Done;
        }

        /// <summary>Warum es gerade keinen Klon-Chip gibt, als Textschlüssel; null heißt: Er ist zu haben. Gilt auch beim Doc.</summary>
        public static string ChipRefusal(RunState run, int price)
        {
            if (run.IsChipBought)
            {
                return "stations.chip_sold_out";
            }

            if (run.Chips >= run.MaxChips)
            {
                return "stations.chip_full";
            }

            return run.Credits < price ? "stations.no_credits" : null;
        }
    }
}
