"""NEON FROST - entry point and state machine. Start with start.bat (or: .venv\\Scripts\\python main.py [--window])"""
import os
import sys
import traceback

os.chdir(os.path.dirname(os.path.abspath(__file__)))
import pygame

try:
    import audio
except Exception as e:  # pragma: no cover
    print('audio unavailable:', e)
    audio = None

import const as C
import data as D


def snd(fn, *a):
    if audio is not None:
        try:
            getattr(audio, fn)(*a)
        except Exception:
            pass


def hush(game=None, wind=False):
    """Leaving the running game: fade out the district soundscape and the weather loops (wind may stay for snowy screens)."""
    try:
        ss = getattr(game, 'soundscape', None)
        if ss is not None:
            ss.stop()
    except Exception:
        pass
    for a in ('amb_rain', 'amb_storm') + (() if wind else ('amb_wind',)):
        snd('ambience', a, 0)


def main():
    windowed = '--window' in sys.argv
    snd('pre_init')
    pygame.init()
    pygame.font.init()
    import fx
    renderer = fx.create(fullscreen=not windowed, vsync="--vsync" in sys.argv)
    pygame.mouse.set_visible(True)   # Titel/Menues: Cursor sichtbar, im Spiel Fadenkreuz (s. Schleife)
    import gfx
    gfx.init()
    snd('init')
    import music
    import inputs
    import ui
    import music
    import present
    from game import Game
    try:                               # session log (logs/session_*.jsonl), can never break the game
        import telemetry, actors as _actors
        telemetry.attach(Game, _actors.Player)
    except Exception as _e:
        print('telemetry off:', _e)
    prof = None
    try:                               # profile.json (statistics, unlocks) + savegame.json; can never break the game
        import meta as prof, actors as _actors2
        prof.attach(Game, _actors2.Player, _actors2.NPC)
    except Exception as _e:
        print('profile off:', _e)
        prof = None

    def start_run(cfg_):
        """a new run; a savegame of an older run is deleted here (the title screen has asked)"""
        if prof is not None:
            try:
                return prof.new_game(Game, cfg_, mgr)
            except Exception:
                traceback.print_exc()
        return Game(cfg_, mgr)

    def end_summary(g_, res_):
        if prof is not None:
            try:
                return prof.end_run(g_, res_)
            except Exception:
                traceback.print_exc()
        return None

    try:
        ui.preload()
    except Exception:
        pass
    mgr = inputs.InputManager(renderer.to_internal)
    frame = pygame.Surface((C.W, C.H))
    glow = pygame.Surface((C.W, C.H))
    uis = pygame.Surface((C.W, C.H), pygame.SRCALPHA)
    occ = pygame.Surface((C.W // 4, C.H // 4))
    clock = pygame.time.Clock()

    try:
        import settings as _settings
        _settings.apply_audio()      # gespeicherte Lautstaerke ab dem ersten Ton
    except Exception:
        pass
    state = 'title'
    screen = ui.TitleScreen()
    game = None
    pause = None
    cfg = None
    t = 0.0
    music.play('menu')
    menu_fx = dict(lighting=False, snow=0.7, wind=0.25, fog=0.1, post=0.0)
    fps_show = False
    running = True
    grabbed = False
    cursor_shown = True
    import settings
    demo = '--demo' in sys.argv
    if demo:
        cfg = [{'dev': 'kb', 'brother': 'big', 'cls': 'tank'}, {'dev': 'pad9', 'brother': 'small', 'cls': 'hacker'}]
        game = Game(cfg, mgr, 5)
        state = 'play'
        fps_show = True
        acc = []
    while running:
        dt = min(0.05, clock.tick(settings.frame_cap()) / 1000.0)
        t += dt
        if demo:
            acc.append(clock.get_rawtime())
            if 4.0 < t < 4.0 + dt * 1.5:
                renderer.screenshot('_preview_run.png')
            if t > 5.5:
                acc.sort()
                print('frame ms median %.1f  p95 %.1f' % (acc[len(acc) // 2], acc[int(len(acc) * 0.95)]))
                running = False
        events = pygame.event.get()
        for e in events:
            if e.type == pygame.QUIT:
                # Fenster schliessen im Lauf ist kein stiller Verlust:
                # erst der Verlassen-Dialog mit den exakten Folgen
                # (Abbrechen vorausgewaehlt). Beide unten / Demo / Menues
                # schliessen wie bisher sofort.
                if (not demo and state == 'play' and game is not None
                        and not all(p.downed for p in game.players)):
                    if pause is None:
                        pause = ui.PauseMenu(game)
                    if not (pause.state == 'confirm_menu' and pause.leave_target == 'quit'):
                        pause.open_leave('quit')
                else:
                    running = False
            elif e.type == pygame.KEYDOWN:
                if e.key == pygame.K_F11 or (e.key == pygame.K_RETURN and e.mod & pygame.KMOD_ALT):
                    try:
                        renderer.toggle_fullscreen()
                    except Exception:
                        pass
                elif e.key == pygame.K_F3:
                    fps_show = not fps_show
                elif e.key == pygame.K_F12:
                    try:
                        renderer.screenshot('screenshot_%d.png' % int(t * 10))
                    except Exception:
                        pass
                elif state == 'play' and game is not None and pause is None:
                    zd = 0
                    if e.key in (pygame.K_PLUS, pygame.K_KP_PLUS, pygame.K_PAGEUP, pygame.K_EQUALS) or e.unicode == '+':
                        zd = 1
                    elif e.key in (pygame.K_MINUS, pygame.K_KP_MINUS, pygame.K_PAGEDOWN) or e.unicode == '-':
                        zd = -1
                    if zd:
                        try:
                            _zoom, _saved = settings.zoom_step_saved(game.zoom, zd)
                            game.zoom = _zoom
                            if not _saved:
                                game.toast('Zoom nicht gespeichert, bleibt wie vorher.',
                                           (255, 200, 120))
                        except Exception:
                            pass
            elif e.type in (pygame.VIDEORESIZE, getattr(pygame, 'WINDOWRESIZED', -1), getattr(pygame, 'WINDOWSIZECHANGED', -1)):
                try:
                    renderer.handle_resize(e)
                except Exception:
                    pass
        mgr.update(events, dt)
        if (not demo and game is not None and inputs.should_auto_pause(
                state, pause is not None, events, mgr.pad_disconnected,
                [p.dev for p in game.players])):
            # Alt-Tab/Minimieren/Controller-Abzug: ehrlich pausieren statt
            # die Brueder ohne Spieler sterben zu lassen.
            pause = ui.PauseMenu(game)
            try:
                game.toast('Automatisch pausiert.', (255, 220, 150))
            except Exception:
                pass
        snd('update', dt)
        want_cursor = inputs.cursor_visible(state, pause is not None)
        if want_cursor != cursor_shown:
            pygame.mouse.set_visible(want_cursor)
            cursor_shown = want_cursor
        # mouse stays inside the window while playing (two monitors!); free in menus, pause and without focus
        try:
            grab = (state == 'play' and pause is None and game is not None and not demo and pygame.key.get_focused()
                    and not any(e.type == getattr(pygame, 'WINDOWFOCUSLOST', -1) for e in events))
            if grab != grabbed:
                pygame.event.set_grab(grab)
                grabbed = grab
            if state == 'play' and game is not None:
                if pause is None and any(mgr.get(p.dev).zoom_p for p in game.players):
                    _zoom, _saved = settings.zoom_step_saved(game.zoom, 0)
                    game.zoom = _zoom
                    if not _saved:
                        game.toast('Zoom nicht gespeichert, bleibt wie vorher.',
                                   (255, 200, 120))
                elif pause is not None and game.zoom != settings.get('zoom'):
                    game.zoom = settings.get('zoom')          # changed in the pause menu 'Optionen'
        except Exception:
            pass
        frame.fill((0, 0, 0))
        glow.fill((0, 0, 0))
        uis.fill((0, 0, 0, 0))
        kw = menu_fx
        lights = []

        if state == 'play':
            if pause is not None:
                r = pause.update(dt, mgr)
                if r == 'resume':
                    pause = None; game.season_mode=settings.get('season','dynamic')  # Jahreszeit wirkt ab nächster Ebene
                elif r == 'restart':
                    pause = None
                    # Ehrlicher Neustart: Rollback auf den Anfangsstand der
                    # Ebene (Dialog hat die Folgen gezeigt). Beide unten =
                    # kein freier Ausweg, Chip/Setback-Regel entscheidet.
                    if not game.restart_floor():
                        try:
                            game.toast('Kein Neustart, solange niemand mehr steht.', (255, 200, 120))
                        except Exception:
                            pass
                elif r in ('menu', 'quit'):
                    pause = None
                    if all(p.downed for p in game.players):     # nobody standing: no free way out via the menu either
                        try:
                            game.toast('Kein Ausweg, solange niemand mehr steht.', (255, 200, 120))
                        except Exception:
                            pass
                        continue
                    hush(game)
                    note = None
                    if prof is not None:
                        try:
                            note = prof.quit_run(game)       # 'Stand von Ebene N bleibt gespeichert'
                        except Exception:
                            pass
                    game = None
                    if r == 'quit':
                        running = False
                        continue
                    state, screen = 'title', ui.TitleScreen(note)
                    music.play('menu')
                    continue
            else:
                res = game.update(dt)
                if res is None and (any(mgr.get(p.dev).pause_p for p in game.players) or mgr.get('kb').pause_p):
                    pause = ui.PauseMenu(game)
                if res == 'level_done':
                    done = game.floor
                    dlg = D.CAMPFIRE[(done - 1) % len(D.CAMPFIRE)]
                    pl = [{'dev': p.dev, 'brother': p.brother, 'cls': p.cls, 'name': p.name, 'hp': p.hp, 'maxhp': p.maxhp, 'shield': p.shield, 'mods': list(p.mods)}
                          for p in game.players]
                    lst = game.stats()
                    lst['Ebene'] = '%d / %d' % (done, C.TOTAL_FLOORS)
                    season_lines={'winter':[('big','Ein Winter mehr in dieser Stadt.'),('small','Und wir stehen noch.')],
                      'spring':[('small','Riechst du das? Regen und Neuanfang.'),('big','Neuanfang mit Neon.')],
                      'summer':[('big','Sommer. Die Stadt schwitzt und leuchtet.'),('small','Wir auch.')],
                      'autumn':[('small','Herbst. Alles fällt, nur wir nicht.'),('big','Noch nicht.')]}
                    dlg=list(season_lines.get(getattr(game,'season','winter'),[]))+list(getattr(game,'direktor_dialogue',[]))+list(dlg)
                    if getattr(game,'solo',False):
                        b=game.players[0].brother; other='Lian' if b=='big' else 'Lemar'
                        dlg=[(b,'%s würde jetzt sagen, ich soll langsamer machen.'%other),(b,'Er hätte recht. Aber die Stadt wartet nicht.'),(b,'Ein Feuer, ein Atemzug. Dann weiter.')]
                    pending_rest=(done,pl,dlg,game.offers(),lst,getattr(game,'direktor_entscheidung',None))
                    from game import Weather as _W
                    next_season=_W.journey_season(done+1) if getattr(game,'season_mode','dynamic')=='dynamic' else getattr(game,'season','winter')
                    state, screen = 'season', ui.SeasonCutscene(done,next_season,1,getattr(game,'solo',False))
                    music.play('campfire')
                    hush(game, wind=True)
                    snd('ambience', 'amb_fire', 0.6)
                elif res == 'gameover':
                    _summary = end_summary(game, 'gameover')   # bucht Lauf, loescht Spielstand+Backup
                    _preview = None
                    if prof is not None:
                        try:
                            _preview = prof.retry_preview(game, cfg)
                        except Exception:
                            traceback.print_exc()
                    state, screen = 'gameover', ui.GameOverScreen(game.stats(), _summary, _preview)
                    music.play('gameover')
                    hush(game, wind=True)
                elif res == 'victory':
                    state, screen = 'victory', ui.VictoryScreen(game.stats(), ([getattr(game, 'direktor_ending', ('', ''))[0] + ': ' + getattr(game, 'direktor_ending', ('', ''))[1]] if getattr(game, 'direktor_ending', None) else []) + list(D.OUTRO), end_summary(game, 'victory'))
                    music.play('xmas')
                    hush(game)
            if state == 'play' and game is not None:
                lights, kw = present.draw_game(game, frame, glow, uis, occ, t, True, pause is not None)
                if pause is not None:
                    pause.draw(frame, glow, uis, t)
                elif getattr(game, 'heat', 0):               # Heiligabend-Modus: small stars under the credits panel (top right)
                    try:
                        for hi in range(int(game.heat)):
                            ui._star(uis, C.W - 24 - hi * 18, 80, 7, (255, 214, 110))
                    except Exception:
                        pass
        if state != 'play':
            r = screen.update(dt, mgr)
            screen.draw(frame, glow, uis, t)
            if state in ('rest','season'):
                kw = dict(lighting=False, snow=0.6 if getattr(screen,'season','winter')=='winter' else 0.0, rain=0.5 if getattr(screen,'season','') in ('spring','autumn') else 0.0, fog=0.35 if getattr(screen,'season','')=='autumn' else 0.1, wind=0.15)
            elif state == 'victory':
                kw = dict(lighting=False, snow=0.3, wind=0.1, sun=min(1.0, getattr(screen, 't', t) / 20.0) if hasattr(screen, 't') else 0.6)
            elif state == 'gameover':
                kw = dict(lighting=False, snow=0.8, wind=0.3, desaturate=0.6)
            if r is not None:
                if state == 'title':
                    if r == 'play':
                        state, screen = 'intro', ui.IntroScreen(D.INTRO)
                    elif r == 'continue':
                        info = prof.save_info() if prof is not None else None
                        if info:
                            state, screen = 'continue', ui.ContinueScreen(mgr, info)
                        else:
                            screen = ui.TitleScreen('Der Spielstand ist nicht lesbar')
                    elif r == 'quit':
                        running = False
                elif state == 'continue':
                    if isinstance(r, dict) and r.get('devices'):
                        game = None
                        try:
                            game = prof.continue_game(Game, mgr, r['devices'])
                        except Exception:
                            traceback.print_exc()
                        if game is not None:
                            cfg = [{'dev': p.dev, 'brother': p.brother, 'cls': p.cls} for p in game.players]
                            state = 'play'
                            game.music_cur = None
                            music.play('explore')
                        else:
                            state, screen = 'title', ui.TitleScreen('Der Spielstand ist nicht lesbar')
                    else:
                        state, screen = 'title', ui.TitleScreen()
                elif state == 'intro':
                    state, screen = 'select', ui.SelectScreen(mgr)
                elif state == 'select':
                    if r == 'back':
                        state, screen = 'title', ui.TitleScreen()
                    elif isinstance(r, dict) and r.get('players'):
                        cfg = r['players']
                        game = start_run(cfg)
                        state = 'play'
                        music.play('explore')
                elif state == 'season':
                    done,pl,dlg,offers,lst,entscheidung=pending_rest
                    state, screen = 'rest', ui.RestScreen(done, pl, dlg, offers, lst, season=getattr(screen,'season','winter'), entscheidung=entscheidung)
                elif state == 'rest':
                    if isinstance(r, dict) and r.get('entscheidung') and getattr(game, 'direktor', None):
                        erg = game.direktor.apply_choice(r['entscheidung'], r.get('votes'))
                        if erg: game.toast('Folge: ' + erg['text'], (255, 220, 150))
                    for i, m in enumerate((r or {}).get('choices', []) if isinstance(r, dict) else []):
                        game.apply_choice(i, m)
                    snd('ambience', 'amb_fire', 0)
                    game.load_floor(game.floor + 1)
                    state = 'play'
                    game.music_cur = None
                elif state == 'gameover':
                    hush(game)
                    if r == 'retry' and cfg:
                        game = start_run(cfg)
                        state = 'play'
                        game.music_cur = None
                    else:
                        game = None
                        state, screen = 'title', ui.TitleScreen()
                        music.play('menu')
                elif state == 'victory':
                    hush(game)
                    game = None
                    state, screen = 'title', ui.TitleScreen()
                    music.play('menu')
        if fps_show:
            try:
                ui.text(uis, '%d fps' % clock.get_fps(), (C.W - 8, C.H - 6), 14, (120, 255, 160), anchor='bottomright')
            except Exception:
                pass
        kw = dict(kw)
        kw.setdefault('time', t)
        renderer.render(frame, glow, uis, occ, lights, **kw)
    if prof is not None and game is not None:     # window closed in the middle of a run: keep the lifetime statistics
        try:
            prof.commit(game)
        except Exception:
            pass
    try:
        pygame.event.set_grab(False)
    except Exception:
        pass
    pygame.quit()


if __name__ == '__main__':
    try:
        main()
    except Exception:
        traceback.print_exc()
        with open('crash.log', 'w', encoding='utf-8') as f:
            traceback.print_exc(file=f)
        try:
            pygame.quit()
        except Exception:
            pass
        input('Fehler - siehe crash.log. Enter zum Beenden.')
