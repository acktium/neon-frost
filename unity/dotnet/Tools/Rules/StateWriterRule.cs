using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NeonFrost.Tools.Check;

namespace NeonFrost.Tools.Rules
{
    /// <summary>
    /// A5: Leben und Schild ändern nur die Schadens- und Heildienste, den Ort einer Figur nur MotionService. Geschosse, Funde und
    /// Zonen dürfen ihr eigenes System bewegen: Erkannt werden sie am Typ, mit dem die Variable in der Datei steht, sonst am Namen.
    /// </summary>
    internal sealed class StateWriterRule : IRule
    {
        /// <summary>Die einzigen Dateien, die Health und Shield setzen dürfen.</summary>
        public static readonly IReadOnlyList<string> HealthWriters = new[]
        {
            "Assets/NeonFrost/Core/Services/DamageService.cs",
            "Assets/NeonFrost/Core/Services/HealService.cs",
            "Assets/NeonFrost/Core/Services/PropDamageService.cs"
        };

        /// <summary>Die einzigen Dateien, die Pos und PrevPos einer Figur setzen dürfen.</summary>
        public static readonly IReadOnlyList<string> PosWriters = new[]
        {
            "Assets/NeonFrost/Core/Services/MotionService.cs"
        };

        /// <summary>Klassen aus Core/Model, die einen Ort haben, aber keine Figuren sind.</summary>
        public static readonly IReadOnlyList<string> TypesWithFreePos = new[] { "Projectile", "Pickup", "Zone", "Prop", "Door" };

        /// <summary>Endungen von Variablennamen, an denen ein Ort ohne Figur zu erkennen ist.</summary>
        public static readonly IReadOnlyList<string> NamesWithFreePos = new[]
        {
            "projectile", "bullet", "pickup", "alarm", "elevator", "zone"
        };

        // Ohne Punkt davor: Auch eine Methode im Model selbst darf das nicht. Den Ort setzt dort nur ein Konstruktor.
        private static readonly ForbiddenPattern OwnState = new ForbiddenPattern("Leben oder Schild im Model geändert",
            @"(?<=[;{}]\s*)(?:Health|Shield)\s*(?:[-+*/]=|=(?![=>])|\+\+|--)",
            "Model-Klassen enthalten keine Regeln. Senken: DamageService. Erhöhen: HealService.");

        private const string Title = "Zustand am Dienst vorbei geändert";

        private static readonly ForbiddenPattern Health = new ForbiddenPattern("Leben oder Schild gesetzt",
            @"\.\s*(?:Health|Shield)\s*(?:[-+*/]?=(?![=>])|\+\+|--)|\bref\s+[\w.\[\]]+\.(?:Health|Shield)\b",
            "Senken: DamageService.Apply. Erhöhen: HealService.");

        private static readonly Regex Pos = new Regex(@"\.\s*(?:Pos|PrevPos)\s*[-+*/]?=(?![=>])", RegexOptions.CultureInvariant);

        public string Id => "A5";

        public IEnumerable<Finding> Check(SourceSet sources)
        {
            foreach (SourceFile file in sources.Files)
            {
                if (!file.IsCSharp || file.Layer != Layer.Core)
                {
                    continue;
                }

                if (file.Path.StartsWith("Assets/NeonFrost/Core/Model/", StringComparison.Ordinal))
                {
                    foreach (Finding finding in OwnState.Find(Id, Title, file))
                    {
                        yield return finding;
                    }
                }

                if (!Contains(HealthWriters, file.Path))
                {
                    foreach (Finding finding in Health.Find(Id, Title, file))
                    {
                        yield return finding;
                    }
                }

                if (Contains(PosWriters, file.Path))
                {
                    continue;
                }

                foreach (Match match in Pos.Matches(file.Code))
                {
                    if (!HasFreePos(OwnerBefore(file.Code, match.Index), file.Code))
                    {
                        yield return new Finding(Id, Title, file.Path, file.LineAt(match.Index), "Ort gesetzt",
                            "Bewege Figuren mit MotionService.Move oder MotionService.Teleport.");
                    }
                }
            }
        }

        // Der Name direkt vor dem Punkt; leer bei Players[0].Pos und ähnlichem, dann gilt die Regel.
        private static string OwnerBefore(string code, int dot)
        {
            int start = dot;
            while (start > 0 && (char.IsLetterOrDigit(code[start - 1]) || code[start - 1] == '_'))
            {
                start--;
            }

            return code.Substring(start, dot - start);
        }

        private static bool HasFreePos(string owner, string code)
        {
            if (owner.Length == 0)
            {
                return false;
            }

            foreach (string ending in NamesWithFreePos)
            {
                if (owner.EndsWith(ending, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            string declared = @"\b(?:" + string.Join("|", TypesWithFreePos) + @")\s+" + Regex.Escape(owner) + @"\b";
            return Regex.IsMatch(code, declared, RegexOptions.CultureInvariant);
        }

        private static bool Contains(IReadOnlyList<string> paths, string path)
        {
            foreach (string allowed in paths)
            {
                if (string.Equals(allowed, path, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
