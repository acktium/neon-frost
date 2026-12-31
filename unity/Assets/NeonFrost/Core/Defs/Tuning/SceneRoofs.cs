using System.Collections.Generic;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs.Levels;

namespace NeonFrost.Core.Defs.Tuning
{
    /// <summary>Hält, wie Dächer aussehen und wann sie aufgehen.</summary>
    public sealed class SceneRoofs
    {
        private static readonly IReadOnlyList<string> Kinds = new[]
        {
            "home", "bar", "shop", "office", "factory", "hideout", "police", "bank"
        };

        private readonly Dictionary<string, IReadOnlyList<ColorRgb>> _colors = new Dictionary<string, IReadOnlyList<ColorRgb>>();

        internal SceneRoofs(FieldReader r)
        {
            FadeSeconds = r.Float("fadeSeconds", 0.01f, 5f, "so lange blendet ein Dach aus oder ein");
            AlarmAlpha = r.Float("alarmAlpha", 0f, 1f, "Deckkraft, solange darunter ein Gegner kämpft; so sieht man, woher er schießt");
            AlarmHoldSeconds = r.Float("alarmHoldSeconds", 0f, 20f, "so lange bleibt es nach dem Kampf noch durchscheinend");
            ToneSpread = r.Float("toneSpread", 0f, 0.5f,
                "so viel dunkler darf ein Haus höchstens sein als seine Art; jedes hat seinen festen Ton");
            FieldReader colors = r.Object("colors", "Farben je Hausart: Deckung und Vordach");
            foreach (string kind in Kinds)
            {
                _colors[kind] = colors.ColorList(kind, 2, 2, "Deckung und Vordach");
            }
        }

        public float FadeSeconds { get; }
        public float AlarmAlpha { get; }
        public float AlarmHoldSeconds { get; }
        public float ToneSpread { get; }

        /// <summary>Farbe der Deckung (0) und des Vordachs (1); Arten ohne eigene Farbe sehen aus wie ein Büro.</summary>
        public ColorRgb ColorOf(RoomKind kind, int part)
        {
            string key = kind.ToString().ToLowerInvariant();
            return _colors[_colors.ContainsKey(key) ? key : "office"][part];
        }
    }
}
