using System;
using System.Collections.Generic;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.World;

namespace NeonFrost.Presentation.Hud
{
    /// <summary>
    /// Stellt einen gefährlichen Gegner vor: Name und darunter, was er ist oder kann. Das Spiel läuft dabei weiter. Das Schild
    /// sucht sich beim Erscheinen einen Platz, an dem niemand Wichtiges steht, und bleibt dann dort.
    /// </summary>
    internal sealed class EntrancePainter
    {
        private const float NameSize = 30f;
        private const float RoleSize = 15f;
        private const float NameHeight = 40f;
        private const float RoleHeight = 24f;
        private const float MinWidth = 260f;
        private const float MaxWidth = 620f;
        private const float SidePx = 28f;
        private const float FadeSeconds = 0.2f;

        // Oben unter den Meldungen; steht dort jemand, über den Kästen der Brüder.
        private static readonly IReadOnlyList<float> Tops = new[] { 150f, 500f };

        private readonly ContentDb _content;
        private readonly UiTexts _texts;
        private int _shownId;
        private float _top;

        public EntrancePainter(ContentDb content, UiTexts texts)
        {
            _content = content;
            _texts = texts;
        }

        public void Clear()
        {
            _shownId = 0;
        }

        /// <summary>Zeichnet das Schild; falsch, wenn gerade niemand auftritt.</summary>
        public bool Paint(List<UiItem> ui, FloorState floor, HudBlockers blockers)
        {
            EntranceState entrance = floor.Entrance;
            Npc npc = entrance.IsActive ? floor.FindNpc(entrance.ActorId) : null;
            if (npc == null)
            {
                _shownId = 0;
                return false;
            }

            string name = NameOf(entrance.Role, npc);
            string role = RoleOf(entrance.Role, npc);
            float text = Math.Max(TextFit.Width(name, NameSize, isBold: true), TextFit.Width(role, RoleSize));
            float width = MathUtil.Clamp(text + SidePx * 2f, MinWidth, MaxWidth);
            var area = new RectF((ViewPlan.LogicalWidth - width) * 0.5f, Tops[0], width, NameHeight + RoleHeight + 4f);
            if (_shownId != npc.Id)
            {
                _shownId = npc.Id;
                _top = Tops[0];
                for (int i = Tops.Count - 1; i >= 0; i--)
                {
                    _top = blockers.IsCovered(new RectF(area.X, Tops[i], area.Width, area.Height)) ? _top : Tops[i];
                }
            }

            area = new RectF(area.X, _top, area.Width, area.Height);
            Rgba color = EntranceRing.ColorOf(entrance.Role);
            int from = ui.Count;
            NeonFrame.Plate(ui, area, color);
            ui.Add(TextFit.Line(new RectF(area.X + 8f, area.Y + 2f, area.Width - 16f, NameHeight), name, NameSize, color, UiAlign.Center,
                isBold: true));
            ui.Add(TextFit.Line(new RectF(area.X + 8f, area.Y + NameHeight, area.Width - 16f, RoleHeight), role, RoleSize, HudStyle.Text,
                UiAlign.Center));
            float age = entrance.Total - entrance.Left;
            float strength = MathUtil.Clamp01(Math.Min(age, entrance.Left) / FadeSeconds);
            HudStyle.Fade(ui, from, blockers.IsCovered(area) ? strength * HudStyle.CoveredAlpha : strength);
            return true;
        }

        private string NameOf(EntranceRole role, Npc npc)
        {
            return role == EntranceRole.Boss ? npc.Boss.Name
                : role == EntranceRole.Psycho ? _texts.Get("hud.entrance_psycho")
                : _texts.Fill("hud.entrance_elite", "name", npc.Enemy.Name);
        }

        private string RoleOf(EntranceRole role, Npc npc)
        {
            if (role == EntranceRole.Boss)
            {
                return _texts.Get("hud.entrance_boss");
            }

            if (role == EntranceRole.Psycho)
            {
                string ability = npc.Origin.PsychoAbility;
                return ability.Length == 0 ? _texts.Get("hud.entrance_wild")
                    : _texts.Fill("hud.entrance_ability", "name", _content.Tuning.Psycho.Abilities[ability].Name);
            }

            string names = "";
            for (int i = 0; i < npc.Affixes.Count; i++)
            {
                names += (i == 0 ? "" : ", ") + _content.Affixes[npc.Affixes[i]].Name;
            }

            return _texts.Fill("hud.entrance_affixes", "name", names);
        }
    }
}
