using System.Collections.Generic;
using NeonFrost.Tools.Check;

namespace NeonFrost.Tools.Rules
{
    /// <summary>Eine Leitplanke aus ARCHITEKTUR.md, Abschnitt 8, als Textsuche.</summary>
    internal interface IRule
    {
        /// <summary>
        /// Nummer der Leitplanke, zum Beispiel A4; "C#9" steht für die Sprachgrenze aus Abschnitt 3, "TEXT" für Spieltexte im Code.
        /// </summary>
        string Id { get; }

        IEnumerable<Finding> Check(SourceSet sources);
    }
}
