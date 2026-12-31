using System;
using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Presentation.Hud;

namespace NeonFrost.Presentation.Menu.Screens
{
    /// <summary>
    /// Schreibt die Folgen einer Antwort am Lagerfeuer aus denselben Zahlen, mit denen der Kern rechnet: Jede Wirkung hat eine
    /// Zeile, auch die unangenehme (W-19). Die letzte nennt, was sich die Stadt für den Rest des Laufs merkt.
    /// </summary>
    internal static class CampfireEffectText
    {
        private const float Percent = 100f;

        // Etwas schmaler als eine Karte; hier bricht der Satz auf der Spitze um.
        private const float LineWidth = 480f;

        public static List<string> Of(UiTexts texts, GameSession session, CampfireQuestionDef question, int answer)
        {
            var lines = new List<string>();
            if (session.Phase == SessionPhase.Summit)
            {
                // Es folgt keine Ebene mehr, auf der etwas wirken könnte; was die Wahl bedeutet, sagt ein Satz.
                string note = texts.Get("campfire." + question.Id + (answer == 0 ? "_first_note" : "_second_note"));
                lines.AddRange(TextFit.Wrap(note, LineWidth, HudStyle.NormalFont));
                lines.AddRange(TextFit.Wrap(texts.Fill("campfire.traces", "text", TracesOf(texts, question.Answers[answer])), LineWidth,
                    HudStyle.NormalFont));
                return lines;
            }

            CampfireOutlook outlook = CampfirePreview.OutlookOf(session, question, answer);
            CampfireAnswerDef def = question.Answers[answer];
            if (def.Credits != 0)
            {
                lines.Add(texts.Fill(def.Credits > 0 ? "campfire.credits_more" : "campfire.credits_less", Math.Abs(outlook.Credits)));
            }

            if (outlook.StartHealthFraction > 0f)
            {
                lines.Add(texts.Fill("campfire.health", InPercent(outlook.StartHealthFraction)));
            }

            if (outlook.HasGangTruce)
            {
                lines.Add(texts.Get("campfire.truce"));
            }

            AddFactor(lines, texts, "campfire.price", outlook.PriceFactor);
            AddFactor(lines, texts, "campfire.heat", outlook.CrimeHeatFactor);
            AddFactor(lines, texts, "campfire.strength", outlook.GangHealthFactor);
            lines.Add(texts.Fill("campfire.traces", "text", TracesOf(texts, def)));
            return lines;
        }

        private static string TracesOf(UiTexts texts, CampfireAnswerDef answer)
        {
            var parts = new List<string>();
            AddTrace(parts, texts, "campfire.trace_trust", answer.Trust);
            AddTrace(parts, texts, "campfire.trace_resistance", answer.Resistance);
            AddTrace(parts, texts, "campfire.trace_festival", answer.Festival);
            AddTrace(parts, texts, "campfire.trace_fear", answer.Fear);
            AddTrace(parts, texts, "campfire.trace_ruin", answer.Ruin);
            AddTrace(parts, texts, "campfire.trace_gang", answer.Gang);
            AddTrace(parts, texts, "campfire.trace_police", answer.Police);
            return string.Join(", ", parts);
        }

        private static void AddTrace(List<string> parts, UiTexts texts, string key, int change)
        {
            if (change != 0)
            {
                parts.Add(texts.Get(key) + (change > 0 ? " +" : " -") + texts.Number(Math.Abs(change)));
            }
        }

        private static void AddFactor(List<string> lines, UiTexts texts, string key, float factor)
        {
            if (factor != 1f)
            {
                lines.Add(texts.Fill(key + (factor > 1f ? "_more" : "_less"), InPercent(MathF.Abs(factor - 1f))));
            }
        }

        private static int InPercent(float share)
        {
            return (int)MathF.Round(share * Percent);
        }
    }
}
