using System;
using System.Collections;
using System.Collections.Generic;

namespace NeonFrost.Core.Content
{
    /// <summary>
    /// Liefert die Werte für Platzhalter in Texten aus den Zahlen der Datei selbst und aus tuning/*.
    /// {damage} ist ein Feld der Datei, {explode.radiusPx} ein Feld eines Bausteins, {combat.burnSeconds} eines aus tuning.
    /// Zusätze: {x:percent} 0,4 wird 40 · {x:bonus} 1,2 wird 20 · {x:reduction} 0,8 wird 20 · {x:meters} Pixel in Meter.
    /// </summary>
    public sealed class Placeholders : IReadOnlyDictionary<string, object>
    {
        private const float PercentPerOne = 100f;

        // Eine Kachel (48 px) gilt in allen Texten als ein Meter.
        private const float PxPerMeter = 48f;

        private readonly Dictionary<string, object> own = new Dictionary<string, object>(StringComparer.Ordinal);
        private readonly IReadOnlyDictionary<string, object> shared;

        public Placeholders(IReadOnlyDictionary<string, object> shared)
        {
            this.shared = shared;
        }

        /// <summary>Nur die eigenen Namen: Sie stehen als Vorschlag in Fehlermeldungen.</summary>
        public IEnumerable<string> Keys => own.Keys;

        public IEnumerable<object> Values => own.Values;
        public int Count => own.Count;

        public object this[string key] => TryGetValue(key, out object value) ? value : throw new KeyNotFoundException(key);

        /// <summary>Platzhalter, den erst das Spiel füllt, zum Beispiel {target}; er bleibt im Text stehen.</summary>
        public Placeholders WithRuntime(string name)
        {
            own[name] = "{" + name + "}";
            return this;
        }

        /// <summary>Nimmt alle Zahlen eines Objekts auf; Bausteine in Listen heißen nach ihrem Typ.</summary>
        internal Placeholders WithNumbersOf(JsonValue source)
        {
            Collect(source, "", own);
            return this;
        }

        internal static void Collect(JsonValue source, string prefix, IDictionary<string, object> target)
        {
            foreach (JsonMember member in source.Members)
            {
                switch (member.Value.Kind)
                {
                    case JsonKind.Number:
                        target[prefix + member.Name] = member.Value.Number;
                        break;
                    case JsonKind.Object:
                        Collect(member.Value, prefix + member.Name + ".", target);
                        break;
                    case JsonKind.List:
                        CollectBlocks(member.Value, prefix, target);
                        break;
                }
            }
        }

        public bool ContainsKey(string key)
        {
            return TryGetValue(key, out object _);
        }

        public bool TryGetValue(string key, out object value)
        {
            if (own.TryGetValue(key, out value) || shared.TryGetValue(key, out value))
            {
                return true;
            }

            int colon = key.IndexOf(':');
            return colon > 0 && TryGetValue(key.Substring(0, colon), out value) && value is double number
                && Convert(number, key.Substring(colon + 1), out value);
        }

        public IEnumerator<KeyValuePair<string, object>> GetEnumerator()
        {
            return own.GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }

        private static void CollectBlocks(JsonValue list, string prefix, IDictionary<string, object> target)
        {
            foreach (JsonValue item in list.Items)
            {
                JsonMember type = item.Kind == JsonKind.Object ? item.Find("type") : null;
                if (type != null && type.Value.Kind == JsonKind.Text)
                {
                    Collect(item, prefix + type.Value.Text + ".", target);
                }
            }
        }

        private static bool Convert(double number, string form, out object value)
        {
            switch (form)
            {
                case "percent":
                    value = System.Math.Round(number * PercentPerOne, 1);
                    return true;
                case "bonus":
                    value = System.Math.Round((number - 1d) * PercentPerOne, 1);
                    return true;
                case "reduction":
                    value = System.Math.Round((1d - number) * PercentPerOne, 1);
                    return true;
                case "meters":
                    value = System.Math.Round(number / PxPerMeter, 1);
                    return true;
                default:
                    value = null;
                    return false;
            }
        }
    }
}
