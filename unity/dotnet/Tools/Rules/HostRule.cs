using System.Collections.Generic;
using System.Text.RegularExpressions;
using NeonFrost.Tools.Check;

namespace NeonFrost.Tools.Rules
{
    /// <summary>A12: hält die Unity-Schicht klein und frei von Mitteln, die Abläufe verstecken.</summary>
    internal sealed class HostRule : IRule
    {
        public const int MaxLines = 3000;

        private const string HostFolder = "Assets/NeonFrost/Host";
        private const int FallbackWindow = 300;

        private static readonly ForbiddenPattern[] Patterns =
        {
            new ForbiddenPattern("GameObject.Find", @"\bGameObject\s*\.\s*Find\w*",
                "Gib das Objekt im Konstruktor oder beim Aufbau in Boot weiter."),
            new ForbiddenPattern("Suche in der Szene", @"\bFind(?:Any|First)?Objects?(?:Of|By)\w*",
                "Gib das Objekt im Konstruktor oder beim Aufbau in Boot weiter."),
            new ForbiddenPattern("SendMessage", @"\b(?:SendMessage|BroadcastMessage)(?:Upwards)?\s*\(", "Rufe die Methode direkt auf."),
            new ForbiddenPattern("altes Input", @"\bInput\s*\.\s*(?:Get\w+|mouse\w+|anyKey\w*|touch\w*)",
                "Geräte liest nur InputReader über das neue Input System."),
            new ForbiddenPattern("Time.timeScale", @"\bTime\s*\.\s*timeScale\b", "Pause und Zeitlupe regelt GameApp, nicht Unity."),
            new ForbiddenPattern("async void", @"\basync\s+void\b", "Fehler gingen verloren. Lade der Reihe nach beim Start.")
        };

        private static readonly Regex Update = new Regex(@"\bvoid\s+(?:Update|FixedUpdate|LateUpdate)\s*\(\s*\)",
            RegexOptions.CultureInvariant);
        private static readonly Regex ShaderFind = new Regex(@"\bShader\s*\.\s*Find\s*\(", RegexOptions.CultureInvariant);
        private static readonly Regex Fallback = new Regex(@"\?\?|==\s*null|!=\s*null|\bis\s+null\b", RegexOptions.CultureInvariant);

        public string Id => "A12";

        public IEnumerable<Finding> Check(SourceSet sources)
        {
            int lines = 0;
            int updates = 0;
            foreach (SourceFile file in sources.Files)
            {
                if (!file.IsCSharp || file.Layer != Layer.Host)
                {
                    continue;
                }

                lines += file.LineCount;
                foreach (ForbiddenPattern pattern in Patterns)
                {
                    foreach (Finding finding in pattern.Find(Id, "im Host verboten", file))
                    {
                        yield return finding;
                    }
                }

                foreach (Match match in Update.Matches(file.Code))
                {
                    updates++;
                    if (updates > 1)
                    {
                        yield return new Finding(Id, "mehr als ein Update()", file.Path, file.LineAt(match.Index), match.Value,
                            "Das einzige Update() steht in GameHost; rufe von dort aus auf.");
                    }
                }

                foreach (Match match in ShaderFind.Matches(file.Code))
                {
                    int length = System.Math.Min(FallbackWindow, file.Code.Length - match.Index);
                    if (!Fallback.IsMatch(file.Code.Substring(match.Index, length)))
                    {
                        yield return new Finding(Id, "Shader.Find ohne Rückfall", file.Path, file.LineAt(match.Index), "Shader.Find",
                            "Prüfe das Ergebnis auf null und nimm dann einen Ersatz-Shader oder zeige die Fehlerseite.");
                    }
                }
            }

            if (lines > MaxLines)
            {
                yield return new Finding(Id, "Unity-Schicht zu groß", HostFolder, 0, lines + " Zeilen, erlaubt sind " + MaxLines,
                    "Verschiebe Entscheidungen nach Presentation; der Host zeichnet nur.");
            }
        }
    }
}
