using System.Collections.Generic;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Presentation.Camera;

namespace NeonFrost.Presentation.World
{
    /// <summary>
    /// Füllt die Regeln von Kamera, Teilung und Wackeln aus tuning/camera.json, split.json und feedback.json;
    /// Zoomstufen und Übergangszeiten stehen bei ihren Optionen. Andere Quellen gibt es im Spiel nicht: Die Zahlen in den
    /// Regelklassen gelten nur für Tests ohne Inhalte.
    /// </summary>
    public static class TunedRules
    {
        private const string ZoomOption = "zoom";
        private const string BlendOption = "blend";

        public static CameraRules Camera(ContentDb content)
        {
            CameraTuning t = content.Tuning.Camera;
            OptionDef zoom = content.Options[ZoomOption];
            return new CameraRules
            {
                ZoomSteps = ZoomSteps(zoom), DefaultZoom = ValueOf(zoom, zoom.DefaultChoice),
                ZoomRateAfterKey = t.ZoomRateAfterKey, ZoomRate = t.ZoomRate, ZoomOpenRate = t.ZoomOpenRate,
                ZoomKeySeconds = t.ZoomKeySeconds, FitWidth = t.FitWidth, FitHeight = t.FitHeight, Lift = t.LiftPx,
                LeadSecondsX = t.LeadSecondsX, LeadSecondsY = t.LeadSecondsY, LeadMaxX = t.LeadMaxXPx, LeadMaxY = t.LeadMaxYPx,
                AimLead = t.AimLeadPx, SharedKeep = t.SharedKeep, CalmDistance = t.CalmDistancePx, CalmMinFactor = t.CalmMinFactor,
                OwnKeepFast = t.OwnKeepFast, OwnKeepNormal = t.OwnKeepNormal, OwnKeepSlow = t.OwnKeepSlow,
                MarginSide = t.MarginSidePx, MarginTop = t.MarginTopPx, MarginBottom = t.MarginBottomPx,
                MaxDeltaSeconds = t.MaxFrameSeconds
            };
        }

        public static SplitRules Split(ContentDb content)
        {
            SplitTuning t = content.Tuning.Split;
            OptionDef blend = content.Options[BlendOption];
            return new SplitRules
            {
                SplitWidth = t.SplitWidth, SplitHeight = t.SplitHeight, InstantWidth = t.InstantWidth,
                InstantHeight = t.InstantHeight, MergeWidth = t.MergeWidth, MergeHeight = t.MergeHeight, MinSeconds = t.MinSeconds,
                BossMergeSeconds = t.BossMergeSeconds, SideMinShare = t.SideMinShare, SideMinRatio = t.SideMinRatio,
                FastBlendSeconds = ValueOf(blend, "fast"), NormalBlendSeconds = ValueOf(blend, "normal"),
                SlowBlendSeconds = ValueOf(blend, "soft")
            };
        }

        /// <summary>Setzt Deckel, Faktoren und Abklingen des Bildwackelns.</summary>
        public static void Apply(ContentDb content, CameraShake shake)
        {
            FeedbackTuning t = content.Tuning.Feedback;
            shake.MaxTremor = t.ShakeMaxPx;
            shake.TremorPerStrength = t.ShakeFactor;
            shake.TremorDecay = t.ShakeDecayPerSecond;
            shake.MaxKick = t.KickMaxPx;
            shake.KickPerStrength = t.KickFactor;
            shake.KickDecay = t.KickDecayPerSecond;
        }

        private static float[] ZoomSteps(OptionDef zoom)
        {
            var steps = new List<float>();
            foreach (OptionChoiceDef choice in zoom.Choices)
            {
                steps.Add(choice.Value);
            }

            steps.Sort();
            return steps.ToArray();
        }

        private static float ValueOf(OptionDef option, string choiceId)
        {
            foreach (OptionChoiceDef choice in option.Choices)
            {
                if (choice.Id == choiceId)
                {
                    return choice.Value;
                }
            }

            throw new KeyNotFoundException("Die Option " + option.Id + " hat keine Stufe " + choiceId + ".");
        }
    }
}
