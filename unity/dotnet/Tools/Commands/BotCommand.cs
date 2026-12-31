using System;
using System.Collections.Generic;
using System.Globalization;
using NeonFrost.Core.Content;
using NeonFrost.Core.Run;

namespace NeonFrost.Tools.Commands
{
    /// <summary>Lässt zwei Bots spielen und nennt je Ebene, ob sie geschafft ist, wo sie starben oder wo sie festhingen.</summary>
    internal sealed class BotCommand : ICommand
    {
        /// <summary>Exit-Code, wenn der Bot irgendwo nicht weiterkam; ein Absturz endet mit 1.</summary>
        public const int StuckExitCode = 3;

        private const string Usage = "Aufruf: bot [--ebene n] [--etage n] "
            + "[--karte e07_v02] [--seed s oder s1,s2] [--schritte k] [--klassen big,small]";

        public string Name => "bot";
        public string Summary => "spielt Ebenen einzeln und ohne Bild "
            + "(Zusatz: --ebene n --etage n --karte e07_v02 --seed 1,2 --schritte k --klassen big,small)";

        public int Run(string[] args, ToolContext context)
        {
            if (!BotOptions.TryRead(args, out BotOptions options, out string problem))
            {
                context.Out.WriteLine(problem);
                context.Out.WriteLine(Usage);
                return 2;
            }

            ContentDb content = ToolContent.Load(context);
            if (content == null)
            {
                return 1;
            }

            if (!BotPlay.Accepts(content, options, context))
            {
                return 2;
            }

            bool isStuck = false;
            foreach (BotFloorResult result in BotPlay.Floors(content, options))
            {
                context.Out.WriteLine(BotPlay.Describe(result));
                isStuck |= BotPlay.IsStuck(result);
            }

            return isStuck ? StuckExitCode : 0;
        }
    }

    /// <summary>Hält die Zusätze des Befehls bot.</summary>
    internal sealed class BotOptions
    {
        public const int DefaultSteps = 36000;

        /// <summary>0 heißt: alle Ebenen, jede für sich.</summary>
        public int Floor { get; set; }

        /// <summary>0 heißt: alle Etagen der Ebene, jede für sich.</summary>
        public int Stage { get; set; }

        /// <summary>Feste Karte statt einer ausgelosten; leer heißt auslosen. Sie legt auch die Ebene fest.</summary>
        public string Level { get; set; } = "";

        public IReadOnlyList<ulong> Seeds { get; set; } = new[] { 1UL };
        public int Steps { get; set; } = DefaultSteps;
        public string BigClass { get; set; } = "tank";
        public string SmallClass { get; set; } = "runner";

        /// <summary>Name einer festen Ausrüstung aus messwerte.json; leer heißt: Startausrüstung.</summary>
        public string Build { get; set; } = "";

        public static bool TryRead(string[] args, out BotOptions options, out string problem)
        {
            options = new BotOptions();
            problem = "";
            for (int i = 0; i < args.Length; i += 2)
            {
                string value = i + 1 < args.Length ? args[i + 1] : "";
                if (!options.TrySet(args[i], value))
                {
                    problem = "\"" + (args[i] + " " + value).Trim() + "\" verstehe ich nicht.";
                    return false;
                }
            }

            return true;
        }

        private bool TrySet(string name, string value)
        {
            bool isNumber = ulong.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out ulong number);
            switch (name)
            {
                case "--ebene":
                    Floor = isNumber ? (int)Math.Min(number, int.MaxValue) : 0;
                    return Floor > 0;
                case "--etage":
                    Stage = isNumber ? (int)Math.Min(number, int.MaxValue) : 0;
                    return Stage > 0;
                case "--karte":
                    Level = value;
                    return value.Length > 0;
                case "--seed":
                    return TryReadSeeds(value);
                case "--schritte":
                    Steps = isNumber ? (int)Math.Min(number, int.MaxValue) : 0;
                    return Steps > 0;
                case "--klassen":
                    string[] classes = value.Split(',');
                    BigClass = classes[0];
                    SmallClass = classes.Length == 2 ? classes[1] : "";
                    return classes.Length == 2 && BigClass.Length > 0 && SmallClass.Length > 0;
                case "--build":
                    Build = value;
                    return value.Length > 0;
                default:
                    return false;
            }
        }

        private bool TryReadSeeds(string value)
        {
            var seeds = new List<ulong>();
            foreach (string part in value.Split(','))
            {
                if (!ulong.TryParse(part, NumberStyles.None, CultureInfo.InvariantCulture, out ulong seed))
                {
                    return false;
                }

                seeds.Add(seed);
            }

            Seeds = seeds;
            return true;
        }
    }
}
