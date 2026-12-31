using System;
using System.Collections.Generic;

namespace NeonFrost.Tools.Commands
{
    /// <summary>Kennt alle Befehle. Ein neuer Befehl bekommt eine eigene Datei und hier eine Zeile.</summary>
    internal static class CommandList
    {
        public static IReadOnlyList<ICommand> All()
        {
            return new ICommand[]
            {
                new CheckCommand(),
                new RulesCommand(),
                new FieldsCommand(),
                new LevelsCommand(),
                new BotCommand(),
                new CampaignCommand(),
                new CalmCommand(),
                new SpeedCommand(),
                new TtkCommand(),
                new SoundsCommand(),
                new MusicCommand(),
                new NewCommand(),
                new ExplainCommand(),
                new PreviewCommand()
            };
        }

        public static int Run(string[] args, ToolContext context)
        {
            string wanted = args.Length > 0 ? args[0] : "";
            foreach (ICommand command in All())
            {
                if (command.Name == wanted)
                {
                    return command.Run(args[1..], context);
                }
            }

            context.Out.WriteLine(wanted.Length == 0 ? "Welcher Befehl?" : "Den Befehl \"" + wanted + "\" gibt es nicht.");
            foreach (ICommand command in All())
            {
                context.Out.WriteLine("  " + command.Name.PadRight(10) + command.Summary);
            }

            return 2;
        }
    }
}
