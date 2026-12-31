namespace NeonFrost.Core.Content
{
    /// <summary>Formuliert jede Fehlerart an genau einer Stelle, damit gleiche Fehler überall gleich klingen.</summary>
    public static class ProblemFactory
    {
        public const string DefaultConsequence = "Das Spiel lädt diesen Inhalt nicht und startet nicht.";

        public static ContentProblem BadJson(string file, int line, int column, string message, string remedy)
        {
            return new ContentProblem(ProblemCode.BadJson, "Datei ist kein gültiges JSON", file, line, "",
                message + " (Spalte " + column + ")", "", "Die ganze Datei ist unlesbar; " + LowerFirst(DefaultConsequence), remedy);
        }

        public static ContentProblem UnknownField(string file, int line, string field, string suggestion, string knownFields)
        {
            string remedy = suggestion != null
                ? "Meintest du \"" + suggestion + "\"? Benenne das Feld um oder lösche es."
                : "Lösche das Feld oder benenne es um.";
            return new ContentProblem(ProblemCode.UnknownField, "unbekanntes Feld", file, line, field, "\"" + LastName(field) + "\"",
                knownFields, "Der Wert hätte keine Wirkung; " + LowerFirst(DefaultConsequence), remedy);
        }

        public static ContentProblem OutOfRange(string file, int line, string field, string actual, string range,
            string description, string consequence)
        {
            return new ContentProblem(ProblemCode.OutOfRange, "Wert außerhalb der Grenzen", file, line, field, actual,
                range + " (" + description + ")", consequence ?? DefaultConsequence, "Setze einen Wert " + ToRemedy(range) + ".");
        }

        public static ContentProblem BadCount(string file, int line, string field, int count, string range, string description)
        {
            return new ContentProblem(ProblemCode.OutOfRange, "falsche Anzahl von Einträgen", file, line, field,
                count + (count == 1 ? " Eintrag" : " Einträge"), range + " Einträge (" + description + ")", DefaultConsequence,
                "Ergänze oder lösche Einträge, bis die Anzahl stimmt.");
        }

        public static ContentProblem MissingField(string file, int line, string field, string allowed, string description)
        {
            return new ContentProblem(ProblemCode.MissingField, "Pflichtfeld fehlt", file, line, field, "",
                allowed + " (" + description + ")",
                DefaultConsequence, "Ergänze das Feld \"" + LastName(field) + "\".");
        }

        public static ContentProblem WrongType(string file, int line, string field, string actual, string expected, string description)
        {
            return new ContentProblem(ProblemCode.WrongType, "falsche Art von Wert", file, line, field, actual,
                expected + " (" + description + ")", DefaultConsequence, "Schreibe hier " + expected + " hin.");
        }

        public static ContentProblem UnknownValue(string file, int line, string field, string actual, string choices,
            string description, string suggestion)
        {
            return new ContentProblem(ProblemCode.UnknownValue, "unbekannter Wert", file, line, field, "\"" + actual + "\"",
                choices + " (" + description + ")", DefaultConsequence,
                suggestion != null ? "Meintest du \"" + suggestion + "\"?" : "Nimm einen der erlaubten Werte.");
        }

        public static ContentProblem MissingReference(string file, int line, string field, string targetKind, string key, string suggestion)
        {
            string remedy = suggestion != null
                ? "Meintest du \"" + suggestion + "\"? Sonst lege \"" + key + "\" unter Content/" + targetKind + " an."
                : "Lege \"" + key + "\" unter Content/" + targetKind + " an oder nenne etwas Vorhandenes.";
            return new ContentProblem(ProblemCode.MissingReference, "Verweis zeigt ins Leere", file, line, field, "\"" + key + "\"",
                "eine Kennung aus " + targetKind, DefaultConsequence, remedy);
        }

        public static ContentProblem NakedDigit(string file, int line, string field, string template, char digit)
        {
            return new ContentProblem(ProblemCode.NakedDigit, "nackte Ziffer im Beschreibungstext", file, line, field,
                "\"" + template + "\" enthält " + digit, "Zahlen nur als Platzhalter wie {damage}",
                "Ändert jemand den Wert, stimmt der Text nicht mehr.", "Ersetze die Zahl durch den passenden Platzhalter.");
        }

        public static ContentProblem BadPlaceholder(string file, int line, string field, string actual, string known, string suggestion)
        {
            return new ContentProblem(ProblemCode.BadPlaceholder, "Platzhalter lässt sich nicht füllen", file, line, field, actual, known,
                "Im Spiel stünde eine geschweifte Klammer statt der Zahl.",
                suggestion != null ? "Meintest du {" + suggestion + "}?"
                : "Nimm einen der erlaubten Platzhalter und schließe jede Klammer.");
        }

        public static ContentProblem DuplicateField(string file, int line, string field)
        {
            return new ContentProblem(ProblemCode.DuplicateField, "Feld steht doppelt", file, line, field,
                "zweiter Eintrag \"" + field + "\"",
                "jedes Feld einmal", "Es ist unklar, welcher Wert gilt; " + LowerFirst(DefaultConsequence),
                "Lösche einen der beiden Einträge.");
        }

        public static ContentProblem UnreadableFile(string file, string reason)
        {
            return new ContentProblem(ProblemCode.UnreadableFile, "Datei lässt sich nicht lesen", file, 0, "", reason, "",
                DefaultConsequence, "Prüfe, ob die Datei da ist, als UTF-8 gespeichert wurde und von keinem Programm gesperrt ist.");
        }

        /// <summary>Verletzte Fachregel, zum Beispiel eine Ruhegrenze (W-10).</summary>
        public static ContentProblem BrokenRule(string file, int line, string field, string title, string actual, string allowed,
            string consequence, string remedy)
        {
            return new ContentProblem(ProblemCode.BrokenRule, title, file, line, field, actual, allowed, consequence, remedy);
        }

        // Aus "0,1 bis 6" wird "zwischen 0,1 und 6"; "höchstens 6" bleibt "von höchstens 6".
        private static string ToRemedy(string range)
        {
            int split = range.IndexOf(" bis ", System.StringComparison.Ordinal);
            return split < 0 ? "von " + range : "zwischen " + range.Substring(0, split) + " und " + range.Substring(split + 5);
        }

        private static string LastName(string field)
        {
            return field.Substring(field.LastIndexOf('.') + 1);
        }

        private static string LowerFirst(string sentence)
        {
            return char.ToLowerInvariant(sentence[0]) + sentence.Substring(1);
        }
    }
}
