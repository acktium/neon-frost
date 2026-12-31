using System;
using System.Collections.Generic;

namespace NeonFrost.Tools.Check
{
    /// <summary>Erklärt häufige Meldungen des Compilers auf Deutsch, samt dem Weg heraus.</summary>
    internal static class CompilerHints
    {
        private const string Fallback =
            "Lies die Zeile und die darüber. Der erste Fehler ist meist die Ursache der übrigen. Hilft das nicht: Gib deinem Agenten "
            + "diese Meldung.";

        private const string UnknownName =
            "Prüfe die Schreibweise (Groß und klein zählt). Stimmt sie, fehlt oben in der Datei ein \"using\".";

        private const string WrongLayer =
            "Core darf Presentation und Unity nicht kennen, Presentation Unity nicht (A1). Lösche das \"using\" und lege den Code in die "
            + "Schicht, die es darf. Ergänze keinen Verweis in csproj oder asmdef.";

        // Namen, an denen ein Griff in eine höhere Schicht zu erkennen ist; der Compiler nennt sie in Anführungszeichen.
        private static readonly IReadOnlyList<string> UpperLayers = new[]
        {
            "\"UnityEngine\"", "\"UnityEditor\"", "\"Unity\"", "\"Presentation\"", "\"Host\"",
            "'UnityEngine'", "'UnityEditor'", "'Unity'", "'Presentation'", "'Host'"
        };

        private static readonly IReadOnlyDictionary<string, string> ById = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "CS0029", "Der Wert hat die falsche Art. Kommazahlen brauchen ein f am Ende (0.5f)." },
            { "CS0101", "Den Namen gibt es schon. Benenne eine der beiden Klassen um." },
            { "CS0102", "Den Namen gibt es in dieser Klasse schon. Benenne einen der beiden um." },
            { "CS0103", UnknownName },
            { "CS0111", "Diese Methode steht schon in der Klasse. Lösche die doppelte." },
            { "CS0117", "Dieses Mitglied gibt es dort nicht. Prüfe die Schreibweise." },
            { "CS0122", "Das ist von hier aus nicht erlaubt. Benutze den Dienst, der dafür da ist, statt den Zugriff zu öffnen." },
            { "CS0165", "Gib der Variablen einen Startwert." },
            { "CS0200", "Der Wert ist nur lesbar. Zustand ändern nur die Dienste in Core/Services." },
            { "CS0219", "Die Variable wird nie benutzt. Lösche sie." },
            { "CS0234", UnknownName },
            { "CS0246", UnknownName },
            { "CS0266", "Der Wert hat die falsche Art. Wandle ihn ausdrücklich um: (int)wert oder (float)wert." },
            { "CS0272", "Der Wert ist nur lesbar. Presentation und Host dürfen den Spielzustand nicht ändern (A3)." },
            { "CS0414", "Das Feld wird nie gelesen. Lösche es." },
            { "CS0534", "Der Klasse fehlt eine Methode, die ihre Basisklasse verlangt. Ergänze sie." },
            { "CS0535", "Der Klasse fehlt ein Mitglied, das ihre Schnittstelle verlangt. Ergänze es." },
            { "CS0649", "Das Feld bekommt nie einen Wert. Setze es im Konstruktor oder lösche es." },
            { "CS0664", "Kommazahlen brauchen ein f am Ende: 0.5f." },
            { "CS1002", "Am Ende dieser Anweisung fehlt ein Strichpunkt." },
            { "CS1026", "Es fehlt eine schließende runde Klammer." },
            { "CS1061", "Dieses Mitglied gibt es dort nicht. Prüfe die Schreibweise." },
            { "CS1501", "Die Methode verlangt andere Angaben. Sieh nach, wie sie an anderer Stelle aufgerufen wird." },
            { "CS1503", "Eine Angabe hat die falsche Art. Sieh nach, was die Methode erwartet." },
            { "CS1513", "Es fehlt eine schließende geschweifte Klammer. Zähle die Klammern der letzten geänderten Methode." },
            { "CS7036", "Beim Aufruf fehlt eine Angabe. Sieh nach, was die Methode oder Klasse erwartet." },
            { "CS8400", "Dieses Sprachmittel kann Unity nicht (höchstens C# 9). Schreibe es klassisch." },
            { "CS8773", "Dieses Sprachmittel kann Unity nicht (höchstens C# 9). Schreibe es klassisch." },
            { "MSB3021", "Eine Datei ist gesperrt. Schließe laufende Prüfungen und versuche es noch einmal." },
            { "MSB3027", "Eine Datei ist gesperrt. Schließe laufende Prüfungen und versuche es noch einmal." },
            { "NETSDK1045", "Das installierte .NET ist zu alt. Installiere .NET 7 oder neuer von dotnet.microsoft.com." },
            { "NU1301", "Die Testpakete ließen sich nicht laden. Der allererste Bau braucht das Internet." }
        };

        /// <param name="message">Text des Compilers; er verrät, ob eine verbotene Schicht gemeint ist.</param>
        public static string For(string id, string message = "")
        {
            if (id == "CS0234" || id == "CS0246")
            {
                foreach (string layer in UpperLayers)
                {
                    if (message.Contains(layer))
                    {
                        return WrongLayer;
                    }
                }
            }

            return ById.TryGetValue(id, out string hint) ? hint : Fallback;
        }
    }
}
