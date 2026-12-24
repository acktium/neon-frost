"""NEON FROST - the ONE place that turns a Game into the layers for fx (used by the main loop and by tools_look.py).
If the render pipeline changes (zoom, extra layers ...), change it here so every caller keeps working."""
import traceback
import ui


def draw_game(game, frame, glow, uis, occ, t, hud=True, paused=False):
    """draws world + HUD into the layers; returns (lights, kwargs) for renderer.render(frame, glow, uis, occ, lights, **kwargs)"""
    kw = dict(game.draw(frame, glow, uis, occ))
    lights = kw.pop('lights')
    if paused:                      # shake / flash only decay in Game.update
        kw['shake'] = (0.0, 0.0)
        kw['flash'] = 0.0
    if hud:
        try:
            ui.draw_hud(uis, game.hud(), t)
        except Exception:
            traceback.print_exc()
    return lights, kw
