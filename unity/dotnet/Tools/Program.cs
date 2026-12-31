using System;
using System.Text;
using NeonFrost.Tools.Commands;

namespace NeonFrost.Tools
{
    /// <summary>Startet die Werkzeuge: sucht den Projektordner, wählt den Befehl und meldet Abstürze auf Deutsch.</summary>
    internal static class Program
    {
        private static int Main(string[] args)
        {
            Console.OutputEncoding = new UTF8Encoding(false);
            try
            {
                return CommandList.Run(args, new ToolContext(ToolContext.FindUnityRoot(AppContext.BaseDirectory), Console.Out));
            }
            catch (Check.TimeLimitException late)
            {
                Console.Out.WriteLine(late.Finding.Format());
                Console.Out.WriteLine("FEHLER (1) - zuerst: " + late.Finding.Id + " in " + late.Finding.File);
                return 1;
            }
            catch (Exception broken) when (Audio.SoundCheck.BrokenFile(broken) != null)
            {
                // Eine unlesbare Klangdatei ist ein Fehler an den Inhalten, kein Absturz des Werkzeugs.
                Check.Finding finding = Audio.SoundCheck.Unreadable(Audio.SoundCheck.BrokenFile(broken));
                Console.Out.WriteLine(finding.Format());
                Console.Out.WriteLine("FEHLER (1) - zuerst: " + finding.Id + " in " + finding.File);
                return 1;
            }
            catch (Exception error)
            {
                Console.Out.WriteLine("Das Werkzeug selbst ist abgestürzt. Das ist kein Fehler an deinen Inhalten.");
                Console.Out.WriteLine("Tu das: Gib deinem Agenten diese Meldung.");
                Console.Out.WriteLine(error);
                Console.Out.WriteLine("FEHLER (1) - zuerst: ABSTURZ in dotnet/Tools");
                return 1;
            }
        }
    }
}
