using System.Collections.Generic;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.Hud
{
    /// <summary>
    /// Hängt über Doc, Waffenhändler und Panzerschmiedin ein kleines Neonschild, damit man quer übers Bild sieht, wo sich
    /// Credits ausgeben lassen. Welche Stationen ein Schild haben, entscheidet der Text stations.sign_...
    /// </summary>
    public sealed class ServiceSigns
    {
        private const float RisePx = 108f;
        private const float Height = 20f;

        private readonly UiTexts _texts;
        private readonly List<RectF> _placed = new List<RectF>(4);

        public ServiceSigns(UiTexts texts)
        {
            _texts = texts;
        }

        /// <summary>Farbe des Schilds und des Punkts auf der Karte; falsch für Stationen ohne Schild.</summary>
        internal static bool TryColor(StationKind kind, out string key, out Rgba color)
        {
            switch (kind)
            {
                case StationKind.Doc:
                    key = "stations.sign_doc";
                    color = new Rgba(110, 255, 170);
                    return true;
                case StationKind.WeaponDealer:
                    key = "stations.sign_weapon_dealer";
                    color = new Rgba(255, 200, 80);
                    return true;
                case StationKind.Armorer:
                    key = "stations.sign_armorer";
                    color = new Rgba(150, 200, 255);
                    return true;
                default:
                    key = "";
                    color = default;
                    return false;
            }
        }

        /// <summary>Ort der Person an dieser Station; falsch, wenn dort niemand mehr steht oder sie geschlossen ist.</summary>
        internal static bool TryLocate(FloorState floor, Station station, out Vec2 pos)
        {
            var npc = floor.FindActor(station.NpcId) as Npc;
            pos = npc == null ? Vec2.Zero : npc.Pos;
            return npc != null && npc.IsStanding && !npc.IsAlly && !station.IsClosed;
        }

        public void Paint(List<UiItem> ui, ViewPlan view, FloorState floor, HudBlockers blockers)
        {
            _placed.Clear();
            foreach (Station station in floor.Stations.All)
            {
                if (!TryColor(station.Level.Kind, out string key, out Rgba color) || !TryLocate(floor, station, out Vec2 pos)
                    || !HudLayout.IsVisible(view, pos))
                {
                    continue;
                }

                string text = _texts.Get(key);
                float width = TextFit.Width(text, HudStyle.SmallFont) + 18f;
                Vec2 at = view.WorldToLogical(new Vec2(pos.X, pos.Y - RisePx));
                RectF area = Free(new RectF(at.X - width * 0.5f, at.Y, width, Height));
                _placed.Add(area);
                WorldOverlay.Add(ui, blockers, view.LogicalRect, UiItem.Panel(area, HudStyle.Panel));
                WorldOverlay.Add(ui, blockers, view.LogicalRect,
                    UiItem.Panel(new RectF(area.X + 6f, area.Bottom - 3f, area.Width - 12f, 2f), color));
                WorldOverlay.Add(ui, blockers, view.LogicalRect, UiItem.Text(area, text, HudStyle.SmallFont, color, UiAlign.Center));
            }
        }

        // Stehen zwei Händler nebeneinander, rückt das zweite Schild über das erste.
        private RectF Free(RectF area)
        {
            for (int i = 0; i < _placed.Count; i++)
            {
                if (_placed[i].Overlaps(area))
                {
                    area = new RectF(area.X, _placed[i].Top - Height - 4f, area.Width, Height);
                }
            }

            return area;
        }
    }
}
