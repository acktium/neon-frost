using System.Collections.Generic;
using System.Globalization;
using System.Text;
using NeonFrost.Core.Model;

namespace NeonFrost.Core.Api
{
    /// <summary>Schreibt RunState als Speicherdatei. Das Gegenstück ist SaveCodec; beide nennen dieselben Felder.</summary>
    internal sealed class SaveWriter
    {
        private readonly StringBuilder text = new StringBuilder();
        private bool needsComma;

        public static string Write(RunState run, bool isResting)
        {
            var writer = new SaveWriter();
            writer.WriteRun(run, isResting);
            return writer.text.ToString();
        }

        private void WriteRun(RunState run, bool isResting)
        {
            Open("", '{');
            Number("formatVersion", SaveCodec.FormatVersion);
            Text("seed", run.Seed.ToString(CultureInfo.InvariantCulture));
            Flag("resting", isResting);
            Number("floor", run.Floor);
            Number("stage", run.Stage);
            Text("level", run.Level);
            Number("credits", run.Credits);
            Number("chips", run.Chips);
            Number("maxChips", run.MaxChips);
            Flag("chipBought", run.IsChipBought);
            Number("setbacks", run.Setbacks);
            Number("highestFloorDone", run.HighestFloorDone);
            Number("holidayLevel", run.HolidayLevel);
            Flag("alwaysWinter", run.IsAlwaysWinter);
            WriteSecrets(run.SecretPlaces);
            WriteCity(run.City);
            Open("wanted", '{');
            Number("heat", run.Wanted.Heat);
            Number("stars", run.Wanted.Stars);
            Number("chaseLeft", run.Wanted.ChaseLeft);
            Number("knownLeft", run.Wanted.KnownLeft);
            Close('}');
            WriteStatistics(run.Statistics);
            Open("brothers", '[');
            for (int i = 0; i < RunState.BrotherCount; i++)
            {
                if (run.LoadoutOf((BrotherId)i) != null)
                {
                    WriteLoadout(run.LoadoutOf((BrotherId)i), run.Rest);
                }
            }

            Close(']');
            Close('}');
        }

        private void WriteSecrets(IReadOnlyList<SecretPlace> places)
        {
            Open("secretPlaces", '[');
            foreach (SecretPlace place in places)
            {
                Open("", '{');
                Number("floor", place.Floor);
                Number("stage", place.Stage);
                Close('}');
            }

            Close(']');
        }

        private void WriteCity(CityMemory city)
        {
            Open("city", '{');
            Number("trust", city.Trust);
            Number("resistance", city.Resistance);
            Number("festival", city.Festival);
            Number("fear", city.Fear);
            Number("ruin", city.Ruin);
            Number("gang", city.Gang);
            Number("police", city.Police);
            Number("brotherTrust", city.BrotherTrust);
            Number("quarrels", city.Quarrels);
            Open("decisions", '[');
            foreach (CityDecision decision in city.Decisions)
            {
                Open("", '{');
                Text("question", decision.Question);
                Number("answer", decision.Answer);
                Number("floor", decision.Floor);
                Flag("agreed", decision.IsAgreed);
                Close('}');
            }

            Close(']');
            Close('}');
        }

        private void WriteStatistics(RunStatistics statistics)
        {
            Open("statistics", '{');
            Number("playSeconds", statistics.PlaySeconds);
            Number("kills", statistics.Kills);
            Number("downs", statistics.Downs);
            Number("revives", statistics.Revives);
            Number("earnedCredits", statistics.EarnedCredits);
            Number("objectivesDone", statistics.ObjectivesDone);
            Number("floorsDone", statistics.FloorsDone);
            Number("psychos", statistics.Psychos);
            Number("chipsUsed", statistics.ChipsUsed);
            Number("spentCredits", statistics.SpentCredits);
            Number("implants", statistics.Implants);
            Number("distancePx", statistics.DistancePx);
            Number("secretRooms", statistics.SecretRooms);
            Number("damageDealt", statistics.DamageDealt);
            Number("damageTaken", statistics.DamageTaken);
            WriteCounts("bossKills", statistics.BossKills);
            WriteCounts("weaponKills", statistics.WeaponKills);
            Close('}');
        }

        private void WriteCounts(string name, IReadOnlyList<StatisticCount> counts)
        {
            Open(name, '[');
            foreach (StatisticCount count in counts)
            {
                Open("", '{');
                Text("key", count.Key);
                Number("count", count.Count);
                Close('}');
            }

            Close(']');
        }

        private void WriteLoadout(BrotherLoadout loadout, RestState rest)
        {
            Open("", '{');
            Text("brother", loadout.Brother == BrotherId.Big ? "big" : "small");
            Text("class", loadout.Class);
            Number("health", loadout.Health);
            Number("shield", loadout.Shield);
            Text("melee", loadout.Melee);
            Number("collectedCredits", loadout.CollectedCredits);
            Open("guns", '[');
            foreach (LoadoutGun gun in loadout.Guns)
            {
                Open("", '{');
                Text("weapon", gun.Weapon);
                Number("magazine", gun.Magazine);
                Number("reserve", gun.Reserve);
                Close('}');
            }

            Close(']');
            Open("items", '[');
            foreach (ItemStack stack in loadout.Items)
            {
                Open("", '{');
                Text("item", stack.Item);
                Number("count", stack.Count);
                Close('}');
            }

            Close(']');
            Number("activeGun", loadout.ActiveGun);
            Number("selectedItem", loadout.SelectedItem);
            Text("hackProgram", NameOf(loadout.HackProgram));
            Texts("mods", loadout.Mods);
            Texts("offers", rest.OffersOf(loadout.Brother));
            if (rest.ChosenOf(loadout.Brother).Length > 0)
            {
                Text("chosenMod", rest.ChosenOf(loadout.Brother));
            }

            Close('}');
        }

        private void Open(string name, char bracket)
        {
            Begin(name);
            text.Append(bracket);
            needsComma = false;
        }

        private void Close(char bracket)
        {
            text.Append(bracket);
            needsComma = true;
        }

        // Alle Texte sind Kennungen oder Ziffern; Sonderzeichen kommen darin nicht vor.
        private static string NameOf(HackProgram program)
        {
            switch (program)
            {
                case HackProgram.Short: return "short";
                case HackProgram.Overheat: return "overheat";
                case HackProgram.Reset: return "reset";
                default: return "takeover";
            }
        }

        private void Text(string name, string value)
        {
            Begin(name);
            text.Append('"').Append(value).Append('"');
        }

        private void Texts(string name, IReadOnlyList<string> values)
        {
            Open(name, '[');
            foreach (string value in values)
            {
                Text("", value);
            }

            Close(']');
        }

        private void Number(string name, float value)
        {
            Begin(name);
            text.Append(value.ToString("R", CultureInfo.InvariantCulture));
        }

        private void Number(string name, int value)
        {
            Begin(name);
            text.Append(value.ToString(CultureInfo.InvariantCulture));
        }

        private void Flag(string name, bool value)
        {
            Begin(name);
            text.Append(value ? "true" : "false");
        }

        private void Begin(string name)
        {
            if (needsComma)
            {
                text.Append(',');
            }

            if (name.Length > 0)
            {
                text.Append('\n').Append('"').Append(name).Append("\": ");
            }

            needsComma = true;
        }
    }
}
