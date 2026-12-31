using System;
using System.Collections.Generic;
using System.Globalization;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Model;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Api
{
    /// <summary>
    /// Liest RunState aus der Speicherdatei. Gelesen wird mit denselben Werkzeugen wie Inhalte, darum nennt auch eine
    /// beschädigte Speicherdatei Zeile und Feld. Das Gegenstück ist SaveWriter; beide nennen dieselben Felder.
    /// </summary>
    internal static class SaveCodec
    {
        public const string FileName = "spielstand.json";
        public const int FormatVersion = 1;

        private const int MaxCount = 1000000;
        // Ein Spielstand ohne Angabe der Etage: aus der Zeit, als jede Ebene nur eine Karte hatte.
        private const int OldStage = 0;
        private const float MaxSeconds = 1e7f;
        private const int MaxListedCounts = 1000;

        /// <summary>Baut den Lauf; null, wenn die Datei Fehler hat (dann stehen sie in problems).</summary>
        /// <param name="isResting">Wahr, wenn am Lagerfeuer gespeichert wurde.</param>
        public static RunState Read(ContentDb content, string text, RunOptions options, out bool isResting, out ProblemList problems)
        {
            var context = new ContentReadContext();
            problems = context.Problems;
            isResting = false;
            FieldReader r = ContentFile.Open(new MemoryContentSource().With(FileName, text), FileName, "Spielstand", context);
            if (r == null)
            {
                return null;
            }

            r.Int("formatVersion", FormatVersion, FormatVersion, "Fassung des Spielstands");
            string seedText = r.Text("seed", "Startzahl");
            if (!ulong.TryParse(seedText, NumberStyles.None, CultureInfo.InvariantCulture, out ulong seed))
            {
                r.ReportRule("seed", "Startzahl unlesbar", seedText, "eine ganze Zahl in Anführungszeichen",
                    "Der Lauf lässt sich nicht fortsetzen.", "Beginne einen neuen Lauf.");
            }

            var run = new RunState(seed, options);
            isResting = r.Bool("resting", "am Lagerfeuer gespeichert");
            ReadRun(r, run);
            run.City = CityMemoryCodec.Read(r, content.Tuning.Campfire);
            ReadWanted(r.Object("wanted", "Fahndung"), run.Wanted);
            ReadStatistics(r.Object("statistics", "Statistik"), run.Statistics);
            foreach (FieldReader brother in r.ObjectList("brothers", 1, RunState.BrotherCount, "Gepäck der Brüder"))
            {
                run.SetLoadout(ReadLoadout(brother, run.Rest));
            }

            SettleStage(content, r, run);
            r.Finish();
            context.References.Check(kind => KnownKeys(content, kind), context.Problems);
            return context.Problems.Count == 0 ? run : null;
        }

        /// <summary>Hängt die Angaben für das Menü an den fertigen Text.</summary>
        public static SaveGame Describe(ContentDb content, RunState run, string text)
        {
            return new SaveGame(content, run, text);
        }

        private static void ReadRun(FieldReader r, RunState run)
        {
            run.Floor = r.Int("floor", 1, 99, "Ebene");
            run.Stage = r.IntOr("stage", 1, 99, OldStage, "Etage; fehlt in Spielständen aus der Zeit vor den Etagen");
            run.Level = r.Key("level", ContentKinds.Levels, "Karte");
            run.Credits = r.Int("credits", 0, MaxCount, "Credits");
            run.Chips = r.Int("chips", 0, MaxCount, "Klon-Chips");
            run.MaxChips = r.Int("maxChips", 0, MaxCount, "höchste Zahl an Klon-Chips");
            run.IsChipBought = r.Bool("chipBought", "Rückkauf verbraucht");
            run.Setbacks = r.Int("setbacks", 0, MaxCount, "Rückfälle");
            run.HighestFloorDone = r.Int("highestFloorDone", 0, 99, "höchste geschaffte Ebene");

            // Mit Ersatzwert: Spielstände von früher kennen den Heiligabend-Modus nicht.
            run.HolidayLevel = r.IntOr("holidayLevel", 0, 99, 0, "Stufe des Heiligabend-Modus");

            // Läufe von früher begannen im Winter und bleiben darin.
            run.IsAlwaysWinter = r.BoolOr("alwaysWinter", true, "Winter auf jeder Ebene");

            // Spielstände von früher kennen nur die Zahl der Geheimräume; sie steht in der Statistik und bleibt.
            foreach (FieldReader place in r.ObjectListOrEmpty("secretPlaces", MaxListedCounts, "Orte gezählter Geheimräume"))
            {
                run.SecretPlaceList.Add(new SecretPlace(place.Int("floor", 1, 99, "Ebene"), place.Int("stage", 1, 99, "Etage")));
            }
        }

        // Ein alter Stand auf einer Ebene, die inzwischen Etagen hat, nennt eine Karte von ganz oben: Er beginnt jetzt ganz unten.
        private static void SettleStage(ContentDb content, FieldReader r, RunState run)
        {
            FloorDef floor = FloorBuilder.FindFloor(content, run.Floor);
            bool isOld = run.Stage == OldStage;
            run.Stage = isOld ? 1 : run.Stage;
            if (floor == null)
            {
                return;
            }

            if (run.Stage > floor.LastStage)
            {
                r.ReportRule("stage", "Etage gibt es nicht", run.Stage.ToString(CultureInfo.InvariantCulture),
                    "1 bis " + floor.LastStage, "Der Lauf lässt sich nicht fortsetzen.", "Beginne einen neuen Lauf.");
            }
            else if (isOld && floor.Stages.Count > 0)
            {
                run.Level = FloorBuilder.PickLevel(content, run);
            }
        }

        private static void ReadWanted(FieldReader r, WantedState wanted)
        {
            wanted.Heat = r.Float("heat", 0f, MaxCount, "Hitze");
            wanted.Stars = r.Int("stars", 0, 3, "Sterne");
            wanted.ChaseLeft = r.Float("chaseLeft", 0f, MaxSeconds, "Rest der Verfolgung");
            wanted.KnownLeft = r.Float("knownLeft", 0f, MaxSeconds, "Rest der Bekanntheit");
        }

        private static void ReadStatistics(FieldReader r, RunStatistics statistics)
        {
            statistics.PlaySeconds = r.Float("playSeconds", 0f, MaxSeconds, "Spielzeit");
            statistics.Kills = r.Int("kills", 0, MaxCount, "Ausgeschaltete");
            statistics.Downs = r.Int("downs", 0, MaxCount, "Niedergänge");
            statistics.Revives = r.Int("revives", 0, MaxCount, "Aufgeholfen");
            statistics.EarnedCredits = r.Int("earnedCredits", 0, int.MaxValue, "verdiente Credits");
            statistics.ObjectivesDone = r.Int("objectivesDone", 0, MaxCount, "erledigte Aufträge");
            statistics.FloorsDone = r.Int("floorsDone", 0, MaxCount, "geschaffte Ebenen");

            // Ab hier mit Ersatzwert: Spielstände von früher kennen diese Zähler noch nicht.
            statistics.Psychos = r.IntOr("psychos", 0, MaxCount, 0, "gefallene Cyberpsychos");
            statistics.ChipsUsed = r.IntOr("chipsUsed", 0, MaxCount, 0, "verbrauchte Klon-Chips");
            statistics.SpentCredits = r.IntOr("spentCredits", 0, int.MaxValue, 0, "ausgegebene Credits");
            statistics.Implants = r.IntOr("implants", 0, MaxCount, 0, "eingebaute Implantate");
            statistics.DistancePx = r.FloatOr("distancePx", 0f, float.MaxValue, 0f, "gelaufener Weg");
            statistics.SecretRooms = r.IntOr("secretRooms", 0, MaxCount, 0, "gefundene Geheimräume");
            statistics.DamageDealt = r.FloatOr("damageDealt", 0f, float.MaxValue, 0f, "ausgeteilter Schaden");
            statistics.DamageTaken = r.FloatOr("damageTaken", 0f, float.MaxValue, 0f, "erlittener Schaden");
            ReadCounts(r, "bossKills", "besiegte Bosse", statistics.BossKillList);
            ReadCounts(r, "weaponKills", "Ausgeschaltete je Waffe", statistics.WeaponKillList);
        }

        // Die Kennung bleibt reiner Text: Eine später gestrichene Waffe soll keinen Spielstand verderben.
        private static void ReadCounts(FieldReader r, string name, string description, List<StatisticCount> counts)
        {
            foreach (FieldReader entry in r.ObjectListOrEmpty(name, MaxListedCounts, description))
            {
                counts.Add(new StatisticCount(entry.Text("key", "Kennung"), entry.Int("count", 1, MaxCount, "Anzahl")));
            }
        }

        private static BrotherLoadout ReadLoadout(FieldReader r, RestState rest)
        {
            var loadout = new BrotherLoadout(r.Enum<BrotherId>("brother", "Bruder"), r.Key("class", ContentKinds.Classes, "Klasse"))
            {
                Health = r.Float("health", 0f, MaxCount, "Leben"),
                Shield = r.Float("shield", 0f, MaxCount, "Schild"),
                Melee = r.Key("melee", ContentKinds.Weapons, "Nahkampfwaffe"),
                CollectedCredits = r.Int("collectedCredits", 0, int.MaxValue, "gesammelte Credits")
            };
            foreach (FieldReader gun in r.ObjectList("guns", 0, WeaponState.MaxGuns, "Schusswaffen"))
            {
                loadout.GunList.Add(new LoadoutGun(gun.Key("weapon", ContentKinds.Weapons, "Waffe"),
                    gun.Int("magazine", 0, MaxCount, "Schuss im Magazin"), gun.Int("reserve", 0, MaxCount, "Reserve")));
            }

            foreach (FieldReader item in r.ObjectList("items", 0, 100, "Items"))
            {
                loadout.ItemList.Add(new ItemStack(item.Key("item", ContentKinds.Items, "Item"), item.Int("count", 1, MaxCount, "Anzahl")));
            }

            loadout.ActiveGun = r.Int("activeGun", 0, Math.MathUtil.Clamp(loadout.GunList.Count - 1, 0, 1), "Waffe in der Hand");
            loadout.SelectedItem = r.Int("selectedItem", 0, System.Math.Max(0, loadout.ItemList.Count - 1), "gewähltes Item");

            // Mit Ersatzwert: Spielstände von früher kennen nur den einen Fernhack.
            loadout.HackProgram = r.EnumOr("hackProgram", HackProgram.Takeover, "gewählter Hack");
            loadout.ModList.AddRange(r.KeyList("mods", ContentKinds.Mods, 0, 100, "Implantate"));
            rest.OfferLists[(int)loadout.Brother].AddRange(r.KeyList("offers", ContentKinds.Mods, 0, 10, "Angebot am Lagerfeuer"));
            rest.ChosenMods[(int)loadout.Brother] = r.KeyOr("chosenMod", ContentKinds.Mods, "", "gewähltes Implantat");
            return loadout;
        }

        private static IReadOnlyCollection<string> KnownKeys(ContentDb content, string kind)
        {
            switch (kind)
            {
                case ContentKinds.Levels:
                    return content.Levels.Ids;
                case ContentKinds.Classes:
                    return content.Classes.Ids;
                case ContentKinds.Weapons:
                    return content.Weapons.Ids;
                case ContentKinds.Items:
                    return content.Items.Ids;
                case ContentKinds.Mods:
                    return content.Mods.Ids;
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind), "Der Spielstand verweist nicht auf " + kind + ".");
            }
        }
    }
}
