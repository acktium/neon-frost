using System;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.App;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Input;

namespace NeonFrost.Tools.Preview
{
    /// <summary>
    /// Bedient das Spiel für die Vorschau über Tastatur und Maus wie ein Mensch: läuft zum nächsten Gegner und schießt.
    /// Er sucht keine Wege; wer hängen bleibt, weicht seitlich aus.
    /// </summary>
    internal sealed class PreviewPilot
    {
        private const float KeepAwayPx = 170f;
        private const float DeadZonePx = 14f;
        private const int StuckFrames = 20;

        private readonly Rng _random = new Rng(5UL, 9UL);
        private Vec2 _last;
        private int _stuck;
        private int _detourLeft;
        private Vec2 _detour;

        /// <summary>Füllt die Eingabe für das nächste Bild.</summary>
        public void Drive(GameApp app, RawInput raw, bool fights)
        {
            raw.Clear();
            FloorState floor = app.Session?.Floor;
            Player player = floor?.PlayerOf(BrotherId.Big);
            Npc target = player == null ? null : Nearest(floor, player.Pos);
            if (target == null || !fights)
            {
                return;
            }

            Vec2 way = target.Pos - player.Pos;
            _stuck = Vec2.Distance(player.Pos, _last) < 1f && way.Length > KeepAwayPx ? _stuck + 1 : 0;
            _last = player.Pos;
            if (_stuck > StuckFrames)
            {
                _stuck = 0;
                _detourLeft = 45;
                _detour = Vec2.FromAngle(_random.Range(0f, MathUtil.TwoPi), 100f);
            }

            _detourLeft--;
            Walk(app.Settings.Bindings, raw, _detourLeft > 0 ? _detour : way.Length > KeepAwayPx ? way : Vec2.Zero);
            raw.MouseLogical = app.Frame.ViewOf(0).WorldToLogical(target.Pos);
            if (way.Length < KeepAwayPx * 2f)
            {
                Press(app.Settings.Bindings, raw, GameAction.Fire);
            }
        }

        private static Npc Nearest(FloorState floor, Vec2 pos)
        {
            Npc best = null;
            foreach (Npc npc in floor.Npcs)
            {
                bool isEnemy = npc.Faction == Faction.Gang || npc.Faction == Faction.Psycho || npc.IsBoss;
                if (isEnemy && npc.IsStanding
                    && (best == null || Vec2.Distance(npc.Pos, pos) < Vec2.Distance(best.Pos, pos)))
                {
                    best = npc;
                }
            }

            return best;
        }

        private static void Walk(Bindings keys, RawInput raw, Vec2 way)
        {
            if (MathF.Abs(way.X) > DeadZonePx)
            {
                Press(keys, raw, way.X > 0f ? GameAction.MoveRight : GameAction.MoveLeft);
            }

            if (MathF.Abs(way.Y) > DeadZonePx)
            {
                Press(keys, raw, way.Y > 0f ? GameAction.MoveDown : GameAction.MoveUp);
            }
        }

        private static void Press(Bindings keys, RawInput raw, GameAction action)
        {
            InputSource source = keys.Primary(DeviceKind.KeyboardMouse, action);
            if (source.Kind == SourceKind.Key)
            {
                raw.Keys.Set(source.Key, true);
            }
            else
            {
                raw.Mouse |= source.MouseButton;
            }
        }
    }
}
