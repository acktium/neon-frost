using System;
using System.Collections.Generic;
using System.Globalization;
using NeonFrost.Core.Math;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Hud;

namespace NeonFrost.Presentation.Menu.Screens
{
    /// <summary>
    /// Zeichnet die beiden Suchscheinwerfer über der Stadt im Titel. Ein Bild lässt sich nicht drehen; darum gibt es jeden
    /// Strahl in mehreren Stellungen, und zwischen zwei Stellungen wird übergeblendet.
    /// </summary>
    public sealed class SearchLights
    {
        private const int Poses = 13;
        private const float FootY = 690f;
        private const float Strength = 0.15f;

        // Die Bilder sind klein; im Bild stehen sie viermal so groß. Der Fuß liegt acht Bildpunkte vom Rand.
        private const float Zoom = 4f;
        private const float FootInImage = 8f;

        private readonly SpriteRef[] _right = new SpriteRef[Poses];
        private readonly SpriteRef[] _left = new SpriteRef[Poses];
        private readonly Vec2 _size;
        private readonly float _pace;

        /// <param name="sweepSeconds">Dauer eines Schwenks hin und zurück.</param>
        public SearchLights(SpriteCatalog sprites, float sweepSeconds)
        {
            for (int i = 0; i < Poses; i++)
            {
                string number = i.ToString("00", CultureInfo.InvariantCulture);
                _right[i] = sprites.Find("ui/beam_right_" + number);
                _left[i] = sprites.Find("ui/beam_left_" + number);
            }

            _size = sprites.SizeOf(_right[0]) * Zoom;
            _pace = MathUtil.TwoPi / sweepSeconds;
        }

        public void Paint(List<UiItem> ui, float seconds)
        {
            const float foot = FootInImage * Zoom;
            Sweep(ui, _right, 190f - foot, MathF.Sin(seconds * _pace), HudStyle.OfBrother(0));
            Sweep(ui, _left, 1090f - _size.X + foot, MathF.Sin(seconds * _pace + 2.1f), HudStyle.OfBrother(1));
        }

        private void Sweep(List<UiItem> ui, SpriteRef[] poses, float left, float swing, Rgba color)
        {
            float place = (0.5f + 0.5f * swing) * (Poses - 1);
            int first = Math.Min((int)place, Poses - 2);
            float share = place - first;
            var area = new RectF(left, FootY - _size.Y, _size.X, _size.Y);
            ui.Add(UiItem.Sprite(area, poses[first], color.Faded(Strength * (1f - share))));
            ui.Add(UiItem.Sprite(area, poses[first + 1], color.Faded(Strength * share)));
        }
    }
}
