using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Run;
using NeonFrost.Tools.Measure;

namespace NeonFrost.Tools.Commands
{
    /// <summary>
    /// Druckt für jede Waffe die Sekunden je besiegtem Gegner, gemessen im echten Kern an drei Gegnern nacheinander. Die
    /// Grundlage, um eine zu starke Waffe gezielt zu entschärfen (W-12).
    /// </summary>
    internal sealed class TtkCommand : ICommand
    {
        private const string Usage = "Aufruf: ttk [--ebene n] [--build a|b|c] [--implantate n] [--waffen smg,railgun]"
            + " [--gegner guard,thug,heavy]";
        private const int Kills = 3;
        private const int MaxMods = 50;
        private const int NameWidth = 18;
        private const int ColumnWidth = 10;

        private static readonly string[] DefaultEnemies = { "guard", "thug", "heavy" };

        public string Name => "ttk";
        public string Summary => "Sekunden je Gegner für jede Waffe (Zusatz: --ebene n --build a|b|c --waffen a,b --gegner a,b)";

        public int Run(string[] args, ToolContext context)
        {
            int floor = 1;
            int mods = -1;
            string buildName = "";
            string[] weapons = Array.Empty<string>();
            string[] enemies = DefaultEnemies;
            for (int i = 0; i < args.Length; i += 2)
            {
                string value = i + 1 < args.Length ? args[i + 1] : "";
                bool isNumber = int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out int number);
                bool isKnown = value.Length > 0;
                switch (args[i])
                {
                    case "--ebene":
                        floor = number;
                        isKnown = isNumber && number > 0;
                        break;
                    case "--implantate":
                        mods = number;
                        isKnown = isNumber && number <= MaxMods;
                        break;
                    case "--build":
                        buildName = value;
                        break;
                    case "--waffen":
                        weapons = value.Split(',');
                        break;
                    case "--gegner":
                        enemies = value.Split(',');
                        break;
                    default:
                        isKnown = false;
                        break;
                }

                if (!isKnown)
                {
                    context.Out.WriteLine("\"" + (args[i] + " " + value).Trim() + "\" verstehe ich nicht.");
                    context.Out.WriteLine(Usage);
                    return 2;
                }
            }

            ContentDb content = ToolContent.Load(context);
            if (content == null)
            {
                return 1;
            }

            Budgets budgets = Budgets.Load(context);
            if (budgets == null)
            {
                return 1;
            }

            BotBuild build = buildName.Length > 0 ? budgets.BuildOf(buildName) : null;
            if (buildName.Length > 0 && build == null)
            {
                context.Out.WriteLine("Die Ausrüstung \"" + buildName + "\" gibt es nicht in dotnet/Tools/" + Budgets.FileName + ".");
                return 2;
            }

            weapons = weapons.Length > 0 ? weapons : content.Weapons.Ids.ToArray();
            string missing = weapons.Where(id => !content.Weapons.Contains(id))
                .Concat(enemies.Where(id => !content.Enemies.Contains(id))).FirstOrDefault();
            if (missing != null || floor > content.Tuning.Run.FloorCount)
            {
                context.Out.WriteLine(missing != null ? "\"" + missing + "\" gibt es nicht." : "Diese Ebene gibt es nicht.");
                return 2;
            }

            string[] worn = build == null ? Array.Empty<string>() : build.Mods.ToArray();
            mods = mods < 0 ? worn.Length : mods;
            context.Out.WriteLine(build == null ? "Kai trägt kein Implantat."
                : "Kai trägt die " + worn.Length + " Implantate der Ausrüstung " + buildName + ".");
            Print(context, new WeaponTrial(content, floor, mods, shooterMods: worn), content, weapons, enemies);
            context.Out.WriteLine("Ebene " + floor + ", Leben der Gegner wie bei " + mods + " Implantaten je Bruder.");
            return 0;
        }

        private static void Print(ToolContext context, WeaponTrial trial, ContentDb content, string[] weapons, string[] enemies)
        {
            context.Out.WriteLine("Sekunden je Gegner, " + Kills + " nacheinander; - heißt: in 30 s nicht geschafft.");
            context.Out.WriteLine("Waffe".PadRight(NameWidth) + "Stufe " + string.Concat(enemies.Select(id => id.PadLeft(ColumnWidth)))
                + "   Schaden je s samt Nachladen");
            IEnumerable<string> rows = weapons.Select(id => content.Weapons[id]).OrderBy(weapon => weapon.Tier).ThenBy(weapon => weapon.Id)
                .AsParallel().AsOrdered().Select(weapon => Row(trial, weapon, enemies));
            foreach (string row in rows)
            {
                context.Out.WriteLine(row);
            }
        }

        private static string Row(WeaponTrial trial, WeaponDef weapon, string[] enemies)
        {
            IEnumerable<string> cells = enemies.Select(enemy =>
            {
                float seconds = trial.SecondsPerKill(weapon.Id, enemy, Kills);
                return (seconds < 0f ? "-" : Series.Number(seconds)).PadLeft(ColumnWidth);
            });
            return weapon.Id.PadRight(NameWidth) + weapon.Tier.ToString(CultureInfo.InvariantCulture).PadLeft(5) + " "
                + string.Concat(cells) + "   " + Series.Number(weapon.SustainedDamagePerSecond);
        }
    }
}
