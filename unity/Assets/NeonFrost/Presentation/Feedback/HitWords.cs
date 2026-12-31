using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Hud;
using NeonFrost.Presentation.World;

namespace NeonFrost.Presentation.Feedback
{
    /// <summary>
    /// Sagt in einem Wort, warum ein Treffer nichts oder wenig brachte: Der Gegner ist immun, der Boss ist abgeschirmt oder
    /// die Tür ist verriegelt.
    /// </summary>
    internal sealed class HitWords
    {
        private const float AboveDoorPx = 30f;
        private const float AboveFootPx = 50f;
        private const float AboveBossPx = 84f;
        private const float WordSize = 15f;
        private const float ImmuneSize = 12f;

        private static readonly Rgba HeldColor = new Rgba(255, 120, 120);
        private static readonly Rgba GuardedColor = new Rgba(110, 170, 255);
        private static readonly Rgba ImmuneColor = new Rgba(175, 175, 180);

        private readonly UiTexts _texts;
        private readonly FloatingWords _words;

        public HitWords(ContentDb content, FloatingWords words)
        {
            _texts = new UiTexts(content);
            _words = words;
        }

        public void DoorHeld(Vec2 door)
        {
            _words.Show(0, door - new Vec2(0f, AboveDoorPx), _texts.Get("hud.held"), WordSize, HeldColor);
        }

        /// <summary>Bewertet einen Treffer auf eine Figur, die kein Bruder ist.</summary>
        public void Comment(in SimEvent e, FloorState floor)
        {
            if ((e.Flags & HitFlags.OverTime) != 0)
            {
                return;
            }

            if ((e.Flags & HitFlags.Immune) != 0)
            {
                _words.Show(e.TargetId, e.Pos - new Vec2(0f, AboveFootPx), _texts.Get("hud.immune"), ImmuneSize, ImmuneColor);
            }
            else if ((e.Flags & HitFlags.Boss) != 0 && GuardLinks.IsGuarded(floor, e.TargetId))
            {
                _words.Show(e.TargetId, e.Pos - new Vec2(0f, AboveBossPx), _texts.Get("hud.guarded"), WordSize, GuardedColor);
            }
        }
    }
}
