using System;
using NeonFrost.Core.Content;
using NeonFrost.Core.Model;

namespace NeonFrost.Core.Api
{
    /// <summary>
    /// Hält einen gespeicherten Lauf als fertigen Text samt den Angaben für das Menü. Gespeichert wird immer der Beginn einer
    /// Ebene oder die Rast, nie die Lage mitten im Kampf; die Karte entsteht beim Laden neu aus Startzahl und Kennung.
    /// </summary>
    public sealed class SaveGame
    {
        internal SaveGame(ContentDb content, RunState run, string text)
        {
            Text = text;
            Floor = run.Floor;
            Stage = run.Stage;
            BigClass = run.LoadoutOf(BrotherId.Big)?.Class ?? "";
            SmallClass = run.LoadoutOf(BrotherId.Small)?.Class ?? "";
            PlaySeconds = run.Statistics.PlaySeconds;
            Credits = run.Credits;
            Chips = run.Chips;
            Kills = run.Statistics.Kills;
            Brothers = SavedBrother.AllOf(content, run);
        }

        /// <summary>Inhalt der Speicherdatei (JSON).</summary>
        public string Text { get; }

        /// <summary>Ebene, auf der es weitergeht.</summary>
        public int Floor { get; }

        /// <summary>Etage, auf der es weitergeht; 1 auf Ebenen ohne Etagen.</summary>
        public int Stage { get; }

        /// <summary>Kennung aus classes; leer, wenn der Bruder nicht mitspielt.</summary>
        public string BigClass { get; }

        public string SmallClass { get; }
        public float PlaySeconds { get; }
        public int Credits { get; }

        /// <summary>Übrige Klon-Chips.</summary>
        public int Chips { get; }

        /// <summary>Ausgeschaltete im ganzen Lauf.</summary>
        public int Kills { get; }

        /// <summary>Mitspielende Brüder, Kai zuerst.</summary>
        public System.Collections.Generic.IReadOnlyList<SavedBrother> Brothers { get; }

        /// <summary>
        /// Liest eine Speicherdatei. Ist sie beschädigt oder nennt sie Inhalte, die es nicht mehr gibt, ist das Ergebnis falsch
        /// und problems nennt die Gründe auf Deutsch.
        /// </summary>
        public static bool TryRead(ContentDb content, string text, out SaveGame save, out ProblemList problems)
        {
            RunState run = SaveCodec.Read(content, text, new RunOptions(), out bool _, out problems);
            save = run == null ? null : SaveCodec.Describe(content, run, text);
            return save != null;
        }

        public override string ToString()
        {
            return "Ebene " + Floor + ", " + TimeSpan.FromSeconds(PlaySeconds).ToString(@"h\:mm");
        }
    }
}
