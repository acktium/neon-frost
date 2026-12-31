using System.Collections.Generic;
using System.IO;
using NeonFrost.Core.Content;
using NeonFrost.Core.Run;

namespace NeonFrost.Tools.Measure
{
    /// <summary>
    /// Liest dotnet/Tools/messwerte.json: Vergleichswerte der gespielten Python-Fassung für die Ruhe im Kampf, das Budget für die
    /// Rechenzeit und die festen Ausrüstungen a, b und c. Es sind Maßstäbe der Werkzeuge, keine Werte des Spiels.
    /// </summary>
    internal sealed class Budgets
    {
        public const string FileName = "messwerte.json";
        private const int MaxFloor = 99;

        private readonly Dictionary<int, float> bullets = new Dictionary<int, float>();
        private readonly Dictionary<int, float> fighting = new Dictionary<int, float>();
        private readonly Dictionary<int, float> milliseconds = new Dictionary<int, float>();
        private readonly Dictionary<string, BotBuild> builds = new Dictionary<string, BotBuild>();

        private Budgets(FieldReader r)
        {
            WarnAboveFactor = r.Float("warnAboveFactor", 1f, 10f, "ab diesem Vielfachen des Vergleichswerts wird gewarnt");
            WarnPeakFactor = r.Float("warnPeakFactor", 1f, 10f,
                "so weit darf der Wert, unter dem 90 % der Kampfsekunden liegen, über dem mittleren Vergleichswert sein");
            foreach (FieldReader entry in r.ObjectList("calm", 0, MaxFloor, "Vergleichswerte je Ebene, im Mittel je Kampfsekunde"))
            {
                int floor = entry.Int("floor", 1, MaxFloor, "Ebene");
                Take(entry, "bullets", floor, bullets, "Gegnerkugeln in der Luft");
                Take(entry, "fighting", floor, fighting, "Gegner im Kampf mit einem Bruder");
            }

            foreach (FieldReader entry in r.ObjectList("speed", 0, MaxFloor, "Budget je Ebene für einen Schritt des Kerns"))
            {
                Take(entry, "typicalMs", entry.Int("floor", 1, MaxFloor, "Ebene"), milliseconds,
                    "Millisekunden, die ein Schritt üblicherweise braucht");
            }

            foreach (FieldReader entry in r.ObjectList("builds", 0, MaxFloor, "feste Ausrüstungen"))
            {
                builds[entry.Text("name", "Name für --build")] = new BotBuild(entry.TextList("guns", 0, 2, "Schusswaffen"),
                    entry.TextOr("melee", "", "Nahkampfwaffe"), entry.TextList("mods", 0, MaxFloor, "Implantate"));
            }

            r.Finish();
        }

        public float WarnAboveFactor { get; }
        public float WarnPeakFactor { get; }

        /// <summary>Lädt die Datei; bei Fehlern werden sie gedruckt, und das Ergebnis ist null.</summary>
        public static Budgets Load(ToolContext context)
        {
            var read = new ContentReadContext();
            FieldReader r = ContentFile.Open(new DirectoryContentSource(Path.Combine(context.DotnetFolder, "Tools")), FileName,
                "Messwerte", read);
            Budgets budgets = r == null ? null : new Budgets(r);
            if (read.Problems.Count == 0)
            {
                return budgets;
            }

            context.Out.WriteLine("In dotnet/Tools/" + FileName + ":");
            context.Out.WriteLine(read.Problems.Format());
            return null;
        }

        /// <summary>Vergleichswert oder 0, wenn es für diese Ebene keinen gibt.</summary>
        public float BulletsOn(int floor) => bullets.GetValueOrDefault(floor);

        public float FightingOn(int floor) => fighting.GetValueOrDefault(floor);

        public float MillisecondsOn(int floor) => milliseconds.GetValueOrDefault(floor);

        public BotBuild BuildOf(string name) => builds.GetValueOrDefault(name);

        /// <summary>Liegt ein Messwert deutlich über dem Vergleich? Ohne Vergleichswert nie.</summary>
        public bool IsTooHigh(float measured, float reference)
        {
            return reference > 0f && measured > reference * WarnAboveFactor;
        }

        /// <summary>Drängt sich in jeder zehnten Kampfsekunde weit mehr, als der mittlere Vergleichswert erwarten lässt?</summary>
        public bool IsPeakTooHigh(float ninetyPercent, float reference)
        {
            return reference > 0f && ninetyPercent > reference * WarnPeakFactor;
        }

        private static void Take(FieldReader entry, string name, int floor, Dictionary<int, float> target, string description)
        {
            if (entry.Has(name))
            {
                target[floor] = entry.Float(name, 0.01f, 1000f, description);
            }
        }
    }
}
