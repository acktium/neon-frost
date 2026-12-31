using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.App;
using NeonFrost.Presentation.Input;

namespace NeonFrost.Presentation.Diagnose
{
    /// <summary>Bedient das Spiel im Bildtest über dieselben Geräte wie die Brüder: Tastatur und Maus für Kai, Gamepad für Milo.</summary>
    public static class PicturePilot
    {
        private const float ShootingRangePx = 400f;
        private const int TapFrames = 4;

        /// <summary>Nichts gedrückt, das Gamepad steckt.</summary>
        public static void Release(RawInput raw)
        {
            raw.Clear();
            raw.Pad(0).Connected = true;
            raw.Pad(0).DeviceId = 1;
        }

        /// <summary>Drückt eine Taste ab dem Bild at kurz; None steht für A auf dem Gamepad.</summary>
        public static void Tap(RawInput raw, int frame, int at, GameKey key)
        {
            if (frame >= at && frame < at + TapFrames)
            {
                raw.Keys.Set(key, true);
                raw.Pad(0).Buttons |= key == GameKey.None ? PadButtons.A : PadButtons.None;
            }
        }

        /// <summary>Kai schießt auf einen festen Ort der Welt.</summary>
        public static void Shoot(GameApp app, RawInput raw, Vec2 place)
        {
            raw.MouseLogical = app.Frame.ViewOf(0).WorldToLogical(place);
            raw.Mouse = MouseButtons.Left;
        }

        /// <summary>Kai bleibt stehen und schießt auf den nächsten Gegner.</summary>
        public static void Fight(GameApp app, RawInput raw)
        {
            if (app.Session == null)
            {
                return;
            }

            Vec2 place = app.Session.Floor.PlayerOf(BrotherId.Big).Pos;
            float nearest = ShootingRangePx;
            foreach (Npc npc in app.Session.Floor.Npcs)
            {
                bool isEnemy = npc.Faction == Faction.Gang || npc.Faction == Faction.Psycho || npc.IsBoss;
                if (isEnemy && npc.IsStanding && Vec2.Distance(npc.Pos, place) < nearest)
                {
                    nearest = Vec2.Distance(npc.Pos, place);
                    Shoot(app, raw, npc.Pos);
                }
            }
        }
    }
}
