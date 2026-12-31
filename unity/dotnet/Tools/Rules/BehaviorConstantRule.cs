using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NeonFrost.Tools.Check;

namespace NeonFrost.Tools.Rules
{
    /// <summary>
    /// Zweiter Teil von A7: findet Konstanten, deren Name nach Spielverhalten klingt (Sekunden, Chancen, Reichweiten, Tempo,
    /// Sterne). Solche Zahlen stehen in Content, damit man sie ohne Code ändern kann; ein Kommentar daneben genügt nicht.
    /// Körpermaße (...RadiusPx) von Geschossen und Geräten zählen nicht dazu: Sie hängen an den Bildern. In der Oberfläche gilt
    /// das für Lesezeiten. Das Überblenden (Fade...) und Eingabesperren (...LockSeconds) sind Technik und bleiben im Code.
    /// </summary>
    internal sealed class BehaviorConstantRule : IRule
    {
        private const string Core = "Assets/NeonFrost/Core/";
        private const string Presentation = "Assets/NeonFrost/Presentation/";

        private static readonly IReadOnlyList<string> CoreFolders = new[]
        {
            Core + "Systems/", Core + "Services/", Core + "Brains/", Core + "Abilities/", Core + "Items/", Core + "Mods/",
            Core + "Objectives/", Core + "HitEffects/", Core + "Weapons/", Core + "Interactions/"
        };

        private static readonly IReadOnlyList<string> ScreenFolders = new[]
        {
            Presentation + "Hud/", Presentation + "Menu/", Presentation + "Feedback/"
        };

        private static readonly Regex Constant = new Regex(
            @"\bconst\s+(?:float|int|double)\s+(?<name>\w+)\s*=\s*-?[\d.]+[fFdD]?\s*;", RegexOptions.CultureInvariant);

        private static readonly Regex Behavior = new Regex(
            @"(?:Seconds|PerSecond|Chance|RangePx|SpeedFactor|DamageFactor|Cosine|Stars|Every)$|Suspicion",
            RegexOptions.CultureInvariant);

        private static readonly Regex Reading = new Regex(@"(?<!Lock)Seconds$|PerSecond$", RegexOptions.CultureInvariant);
        private static readonly Regex Fade = new Regex("Fade", RegexOptions.CultureInvariant);

        public string Id => "A7-WERT";

        public IEnumerable<Finding> Check(SourceSet sources)
        {
            foreach (SourceFile file in sources.Files)
            {
                bool isCore = StartsWithAny(file.Path, CoreFolders);
                if (!file.IsCSharp || !isCore && !StartsWithAny(file.Path, ScreenFolders))
                {
                    continue;
                }

                foreach (Match constant in Constant.Matches(file.Code))
                {
                    string name = constant.Groups["name"].Value;
                    if (isCore ? Behavior.IsMatch(name) : Reading.IsMatch(name) && !Fade.IsMatch(name))
                    {
                        yield return new Finding(Id, "Verhaltenszahl als Konstante", file.Path, file.LineAt(constant.Index), constant.Value,
                            "Lege die Zahl als Feld in Content/tuning/... oder in die Datei des Bausteins und lies sie dort "
                            + "(rezepte/wert-aendern.md).");
                    }
                }
            }
        }

        private static bool StartsWithAny(string path, IReadOnlyList<string> folders)
        {
            foreach (string folder in folders)
            {
                if (path.StartsWith(folder, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
