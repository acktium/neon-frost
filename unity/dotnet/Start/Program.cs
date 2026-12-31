using System;
using System.Text;
using NeonFrost.Tools;

namespace NeonFrost.Start
{
    /// <summary>Einstieg von PRUEFEN.bat; meldet auch den eigenen Absturz auf Deutsch.</summary>
    internal static class Program
    {
        private static int Main(string[] args)
        {
            Console.OutputEncoding = new UTF8Encoding(false);
            string root = "";
            try
            {
                root = ToolContext.FindUnityRoot(AppContext.BaseDirectory);
                return PreCheck.Run(args, new ToolContext(root, Console.Out));
            }
            catch (Tools.Check.TimeLimitException late)
            {
                Console.Out.WriteLine(late.Finding.Format());
                Console.Out.WriteLine("FEHLER (1) - zuerst: " + late.Finding.Id + " in " + late.Finding.File);
                return 1;
            }
            catch (Exception error)
            {
                Console.Out.WriteLine("Das Prüfprogramm selbst ist abgestürzt. Das ist kein Fehler an deinen Inhalten.");
                Console.Out.WriteLine("Tu das: Gib deinem Agenten diese Meldung.");
                Console.Out.WriteLine(Tools.Check.BuildOutput.HidePaths(error.ToString(), root));
                Console.Out.WriteLine("FEHLER (1) - zuerst: ABSTURZ in dotnet/Start");
                return 1;
            }
        }
    }
}
