using System;
using System.Collections.Generic;
using NeonFrost.Tools.Check;

namespace NeonFrost.Tools.Commands
{
    /// <summary>Prüft das ganze Projekt Stufe für Stufe und endet mit genau einer Ergebniszeile.</summary>
    internal sealed class CheckCommand : ICommand
    {
        public string Name => "check";
        public string Summary => "prüft Regeln, Bau, Inhalte, Karten, Klänge, Tests und Bot (Zusatz: voll). Bequemer: PRUEFEN.bat. "
            + TimeLimit.Help;

        public int Run(string[] args, ToolContext context)
        {
            var rest = new List<string>(args);
            bool isPrepared = rest.Count > 0 && rest[0].StartsWith(Handover.Prefix, StringComparison.Ordinal);
            var report = new CheckReport(context.Out);
            if (isPrepared)
            {
                Handover.Read(rest[0], report);
                rest.RemoveAt(0);
            }

            bool full = rest.Count == 1 && rest[0] == Handover.Full;
            if (rest.Count > 0 && !full)
            {
                context.Out.WriteLine("Unbekannter Zusatz \"" + string.Join(" ", rest) + "\". Erlaubt ist nur: " + Handover.Full + ". "
                    + TimeLimit.Help);
                return 2;
            }

            CheckRun.Run(StageList.Create(full, isPrepared), context, report);
            return report.Finish();
        }
    }
}
