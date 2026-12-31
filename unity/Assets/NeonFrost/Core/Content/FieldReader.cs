using System;
using System.Collections.Generic;

namespace NeonFrost.Core.Content
{
    /// <summary>
    /// Liest die Felder eines JSON-Objekts mit Art, Grenzen und deutscher Beschreibung und sammelt alle Fehler.
    /// Jeder Aufruf ist die einzige Quelle für Grenze, Fehlermeldung und Feldliste (docs/felder.md).
    /// Nach einem Fehler kommt ein beliebiger erlaubter Wert zurück; er wird nie benutzt, weil das Laden dann scheitert.
    /// Freiwillige Felder heißen "...Or" und verlangen ihren Vorgabewert ausdrücklich.
    /// </summary>
    public sealed class FieldReader
    {
        private const string TextRange = "Text, nicht leer";

        private readonly JsonValue source;
        private readonly FieldAccess access;
        private readonly List<FieldReader> children = new List<FieldReader>();

        public FieldReader(JsonValue source, string file, string contentKind, ContentReadContext context)
            : this(source, new FieldAccess(source, file, contentKind, context, "", "", false))
        {
        }

        private FieldReader(JsonValue source, FieldAccess access)
        {
            this.source = source;
            this.access = access;
        }

        internal FieldAccess Access => access;
        internal JsonValue Source => source;
        public string File => access.File;
        public ContentReadContext Context => access.Context;

        /// <summary>Zeile, in der dieses Objekt beginnt.</summary>
        public int Line => source.Line;

        public bool Has(string name)
        {
            return access.Has(name);
        }

        /// <summary>Zeile des Feldes; fehlt es, die Zeile des Objekts.</summary>
        public int LineOf(string name)
        {
            JsonMember member = source.Find(name);
            return member != null ? member.Line : source.Line;
        }

        /// <summary>Voller Feldpfad für Meldungen: onHit[0].seconds.</summary>
        public string PathOf(string name)
        {
            return access.PathOf(name);
        }

        /// <summary>
        /// Ab hier gehören die Felder in der Feldliste zu einem eigenen Abschnitt, zum Beispiel "Trefferwirkung stun".
        /// Aufrufen, sobald das Feld "type" gelesen ist.
        /// </summary>
        public void SwitchCatalogKind(string newContentKind)
        {
            access.ContentKind = newContentKind;
            access.CatalogPath = "";
        }

        public float Float(string name, float min, float max, string description, string consequence = null)
        {
            return ReadFloat(name, min, max, null, description, consequence);
        }

        public float FloatOr(string name, float min, float max, float fallback, string description, string consequence = null)
        {
            return ReadFloat(name, min, max, fallback, description, consequence);
        }

        public int Int(string name, int min, int max, string description, string consequence = null)
        {
            return ReadInt(name, min, max, null, description, consequence);
        }

        public int IntOr(string name, int min, int max, int fallback, string description, string consequence = null)
        {
            return ReadInt(name, min, max, fallback, description, consequence);
        }

        public bool Bool(string name, string description)
        {
            JsonValue value = access.Take(name, JsonKind.Bool, "Ja/Nein", "true oder false", null, description);
            return value != null && value.Bool;
        }

        public bool BoolOr(string name, bool fallback, string description)
        {
            JsonValue value = access.Take(name, JsonKind.Bool, "Ja/Nein", "true oder false", fallback ? "true" : "false", description);
            return value != null ? value.Bool : fallback;
        }

        public string Text(string name, string description)
        {
            JsonValue value = access.Take(name, JsonKind.Text, "Text", TextRange, null, description);
            return access.CheckNotEmpty(value, PathOf(name), description);
        }

        public string TextOr(string name, string fallback, string description)
        {
            JsonValue value = access.Take(name, JsonKind.Text, "Text", TextRange, Quote(fallback), description);
            return value != null ? access.CheckNotEmpty(value, PathOf(name), description) : fallback;
        }

        /// <summary>Auswahl aus einem C#-Enum; in der Datei steht der Name mit kleinem Anfangsbuchstaben (SemiAuto = "semiAuto").</summary>
        public T Enum<T>(string name, string description) where T : struct, System.Enum
        {
            return ReadEnum<T>(name, null, description);
        }

        public T EnumOr<T>(string name, T fallback, string description) where T : struct, System.Enum
        {
            return ReadEnum<T>(name, fallback, description);
        }

        /// <summary>Verweis auf anderen Inhalt; targetKind ist dessen Ordner (weapons, sounds ...). Geprüft wird nach dem Laden.</summary>
        public string Key(string name, string targetKind, string description)
        {
            JsonValue value = access.Take(name, JsonKind.Text, "Verweis", "Kennung aus " + targetKind, null, description);
            return access.AddReference(value, targetKind, PathOf(name), description);
        }

        /// <summary>Wie Key; der Vorgabewert "" oder null heißt "kein Verweis" und wird nicht geprüft.</summary>
        public string KeyOr(string name, string targetKind, string fallback, string description)
        {
            JsonValue value = access.Take(name, JsonKind.Text, "Verweis", "Kennung aus " + targetKind, Quote(fallback), description);
            if (value != null)
            {
                return access.AddReference(value, targetKind, PathOf(name), description);
            }

            if (!string.IsNullOrEmpty(fallback) && !access.IsMuted)
            {
                Context.References.Add(new KeyReference(targetKind, fallback, File, source.Line, PathOf(name)));
            }

            return fallback;
        }

        public IReadOnlyList<string> KeyList(string name, string targetKind, int minCount, int maxCount, string description)
        {
            var result = new List<string>();
            string range = FieldAccess.Count(minCount, maxCount) + " Kennungen aus " + targetKind;
            foreach (FieldEntry entry in access.TakeList(name, JsonKind.Text, "Verweis-Liste", range, null, minCount, maxCount,
                description))
            {
                result.Add(access.AddReference(entry.Value, targetKind, entry.Path, description));
            }

            return result;
        }

        public IReadOnlyList<float> FloatList(string name, float min, float max, int minCount, int maxCount, string description)
        {
            return ReadFloatList(name, min, max, minCount, maxCount, null, description);
        }

        public IReadOnlyList<float> FloatListOr(string name, float min, float max, int minCount, int maxCount,
            IReadOnlyList<float> fallback, string description)
        {
            return ReadFloatList(name, min, max, minCount, maxCount, fallback, description);
        }

        public IReadOnlyList<string> TextList(string name, int minCount, int maxCount, string description)
        {
            return ReadTextList(name, minCount, maxCount, null, description);
        }

        public IReadOnlyList<string> TextListOr(string name, int minCount, int maxCount, IReadOnlyList<string> fallback, string description)
        {
            return ReadTextList(name, minCount, maxCount, fallback, description);
        }

        /// <summary>Pflicht-Unterobjekt. Fehlt es, meldet der Rückgabewert keine weiteren Fehler für seine Felder.</summary>
        public FieldReader Object(string name, string description)
        {
            JsonValue value = access.Take(name, JsonKind.Object, "Objekt", "ein Objekt { ... }", null, description);
            return AddChild(value ?? JsonValue.OfObject(source.Line, source.Column, Array.Empty<JsonMember>()),
                name, name, access.IsMuted || value == null);
        }

        /// <summary>Freiwilliges Unterobjekt; null, wenn es fehlt.</summary>
        public FieldReader ObjectOrNull(string name, string description)
        {
            JsonValue value = access.Take(name, JsonKind.Object, "Objekt", "ein Objekt { ... }", "nicht vorhanden", description);
            return value != null ? AddChild(value, name, name, false) : null;
        }

        public IReadOnlyList<FieldReader> ObjectList(string name, int minCount, int maxCount, string description)
        {
            return ReadObjectList(name, minCount, maxCount, null, description);
        }

        /// <summary>Freiwillige Objektliste; leer, wenn das Feld fehlt.</summary>
        public IReadOnlyList<FieldReader> ObjectListOrEmpty(string name, int maxCount, string description)
        {
            return ReadObjectList(name, 0, maxCount, "leer", description);
        }

        /// <summary>Meldet eine verletzte Fachregel (D12) an der Stelle dieses Feldes.</summary>
        public void ReportRule(string name, string title, string actual, string allowed, string consequence, string remedy)
        {
            Context.Problems.Add(ProblemFactory.BrokenRule(File, LineOf(name), PathOf(name), title, actual, allowed, consequence, remedy));
        }

        /// <summary>
        /// Schließt das Lesen ab, auch für alle Unterobjekte: Jedes Feld, nach dem niemand gefragt hat, ist ein Fehler.
        /// Am Ende jedes Lesers genau einmal am Wurzelobjekt aufrufen; danach ist Lesen ein Programmierfehler.
        /// </summary>
        public void Finish()
        {
            if (!access.Finish())
            {
                return;
            }

            foreach (FieldReader child in children)
            {
                child.Finish();
            }
        }

        private float ReadFloat(string name, float min, float max, float? fallback, string description, string consequence)
        {
            string range = FieldRange.Of(min, max);
            string shown = FieldRange.WithUnit(name, description);
            string fallbackText = fallback.HasValue ? GermanNumber.Format(fallback.Value) : null;
            JsonValue value = access.Take(name, JsonKind.Number, "Kommazahl", range, fallbackText, shown);
            return value == null ? fallback ?? min : access.CheckFloat(value, min, max, PathOf(name), range, shown, consequence);
        }

        private int ReadInt(string name, int min, int max, int? fallback, string description, string consequence)
        {
            string range = FieldRange.Of(min, max);
            string shown = FieldRange.WithUnit(name, description);
            string fallbackText = fallback.HasValue ? GermanNumber.Format(fallback.Value) : null;
            JsonValue value = access.Take(name, JsonKind.Number, "ganze Zahl", range, fallbackText, shown);
            if (value == null)
            {
                return fallback ?? min;
            }

            double number = value.Number;
            if (number != System.Math.Floor(number))
            {
                Context.Problems.Add(ProblemFactory.WrongType(File, value.Line, PathOf(name), value.Describe(), "eine ganze Zahl", shown));
                return min;
            }

            if (number < min || number > max)
            {
                Context.Problems.Add(ProblemFactory.OutOfRange(File, value.Line, PathOf(name), value.Describe(), range, shown,
                    consequence));
                return min;
            }

            return (int)number;
        }

        private T ReadEnum<T>(string name, T? fallback, string description) where T : struct, System.Enum
        {
            string[] names = System.Enum.GetNames(typeof(T));
            string[] choices = System.Array.ConvertAll(names, FieldRange.LowerFirst);
            string range = string.Join(", ", choices);
            string fallbackText = fallback.HasValue ? FieldRange.LowerFirst(fallback.Value.ToString()) : null;
            JsonValue value = access.Take(name, JsonKind.Text, "Auswahl", range, fallbackText, description);
            if (value == null)
            {
                return fallback ?? default;
            }

            int index = System.Array.IndexOf(choices, value.Text);
            if (index >= 0)
            {
                return (T)System.Enum.Parse(typeof(T), names[index]);
            }

            Context.Problems.Add(ProblemFactory.UnknownValue(File, value.Line, PathOf(name), value.Text, range, description,
                Suggestion.Find(value.Text, choices)));
            return default;
        }

        private IReadOnlyList<float> ReadFloatList(string name, float min, float max, int minCount, int maxCount,
            IReadOnlyList<float> fallback, string description)
        {
            string itemRange = FieldRange.Of(min, max);
            string shown = FieldRange.WithUnit(name, description);
            string fallbackText = fallback == null ? null : FieldRange.Join(fallback);
            var result = new List<float>();
            foreach (FieldEntry entry in access.TakeList(name, JsonKind.Number, "Zahlen-Liste",
                FieldAccess.Count(minCount, maxCount) + " Zahlen, je " + itemRange, fallbackText, minCount, maxCount, shown))
            {
                result.Add(access.CheckFloat(entry.Value, min, max, entry.Path, itemRange, shown, null));
            }

            return fallback != null && !Has(name) ? fallback : result;
        }

        private IReadOnlyList<string> ReadTextList(string name, int minCount, int maxCount, IReadOnlyList<string> fallback,
            string description)
        {
            string fallbackText = fallback == null ? null : fallback.Count == 0 ? "leer" : string.Join(", ", fallback);
            var result = new List<string>();
            foreach (FieldEntry entry in access.TakeList(name, JsonKind.Text, "Text-Liste",
                FieldAccess.Count(minCount, maxCount) + " Texte", fallbackText, minCount, maxCount, description))
            {
                result.Add(access.CheckNotEmpty(entry.Value, entry.Path, description));
            }

            return fallback != null && !Has(name) ? fallback : result;
        }

        private IReadOnlyList<FieldReader> ReadObjectList(string name, int minCount, int maxCount, string fallbackText, string description)
        {
            var result = new List<FieldReader>();
            foreach (FieldEntry entry in access.TakeList(name, JsonKind.Object, "Objekt-Liste",
                FieldAccess.Count(minCount, maxCount) + " Objekte", fallbackText, minCount, maxCount, description))
            {
                result.Add(AddChild(entry.Value, name + "[" + entry.Index + "]", name + "[]", false));
            }

            return result;
        }

        internal FieldReader AddChild(JsonValue value, string pathPart, string catalogPart, bool childMuted)
        {
            var child = new FieldReader(value, new FieldAccess(value, File, access.ContentKind, Context,
                access.Path + pathPart + ".", access.CatalogPath + catalogPart + ".", childMuted));
            children.Add(child);
            return child;
        }

        private static string Quote(string fallback)
        {
            return string.IsNullOrEmpty(fallback) ? "leer" : "\"" + fallback + "\"";
        }
    }
}
