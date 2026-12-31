using NeonFrost.Core.Content;
using NeonFrost.Core.Run;
using NeonFrost.Tools.Commands;

namespace NeonFrost.Tools.Measure
{
    /// <summary>Hält alles, was ein Messbefehl braucht: Zusätze, Inhalte, Maßstäbe, Ausrüstung.</summary>
    internal sealed class MeasureSetup
    {
        private MeasureSetup(int exitCode)
        {
            ExitCode = exitCode;
        }

        public BotOptions Options { get; private set; }
        public ContentDb Content { get; private set; }
        public Budgets Budgets { get; private set; }

        /// <summary>Null heißt: Startausrüstung der Klassen.</summary>
        public BotBuild Build { get; private set; }

        /// <summary>Womit der Befehl endet, wenn TryRead scheitert.</summary>
        public int ExitCode { get; }

        /// <summary>Liest Zusätze und Dateien; scheitert etwas, ist der Grund schon gedruckt.</summary>
        public static bool TryRead(string[] args, ToolContext context, string usage, out MeasureSetup setup)
        {
            setup = new MeasureSetup(2);
            if (!BotOptions.TryRead(args, out BotOptions options, out string problem))
            {
                context.Out.WriteLine(problem);
                context.Out.WriteLine(usage);
                return false;
            }

            setup.Options = options;
            setup.Content = ToolContent.Load(context);
            setup.Budgets = Measure.Budgets.Load(context);
            if (setup.Content == null || setup.Budgets == null)
            {
                setup = new MeasureSetup(1);
                return false;
            }

            if (!BotPlay.Accepts(setup.Content, options, context))
            {
                return false;
            }

            setup.Build = options.Build.Length == 0 ? null : setup.Budgets.BuildOf(options.Build);
            if (options.Build.Length > 0 && setup.Build == null)
            {
                context.Out.WriteLine("Die Ausrüstung \"" + options.Build
                    + "\" steht nicht in dotnet/Tools/" + Measure.Budgets.FileName + ".");
                return false;
            }

            return true;
        }
    }
}
