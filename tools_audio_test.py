"""Audio self-test for NEON FROST: renders every SFX + music/ambience loop, checks levels,
loop seams and the public API, and writes the loops as WAV into .cache/audio."""
import os
import sys
import time
import wave

import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import pygame  # noqa: E402
import audio  # noqa: E402


def test_env(errors, api=True):
    """Soundscape additions only: district beds, positional loops, environment one-shots."""
    os.makedirs(audio._DIR, exist_ok=True)
    print("--- soundscape loops")
    for name in audio.AMB_ENV:
        t1 = time.perf_counter()
        x = audio._render_track(name)
        dt = time.perf_counter() - t1
        pk = float(np.max(np.abs(x)))
        rms = float(np.sqrt(np.mean(x * x)))
        if not np.all(np.isfinite(x)):
            errors.append("%s: NaN/inf" % name)
        if x.ndim != 2 or x.shape[1] != 2:
            errors.append("%s: not stereo" % name)
        if pk > 0.8:
            errors.append("%s: peak %.3f too hot" % (name, pk))
        if rms < 0.02 or rms > 0.06:
            errors.append("%s: rms %.4f outside the quiet-bed range 0.02-0.06" % (name, rms))
        ref = float(np.percentile(np.abs(np.diff(x, axis=0)), 99.9))
        seam = float(np.max(np.abs(x[0] - x[-1])))
        if seam > max(ref * 1.5, 0.01):
            errors.append("%s: loop seam jump %.4f (ref %.4f)" % (name, seam, ref))
        k = len(x) // 8
        parts = [float(np.sqrt(np.mean(x[i * k:(i + 1) * k] ** 2))) for i in range(8)]
        if min(parts) < 0.25 * rms:
            errors.append("%s: hole in the bed (%.4f)" % (name, min(parts)))
        print("  %-13s %5.1fs render %.2fs peak %.3f rms %.4f seam %.4f (ref %.4f) rms min/max per 1/8 %.3f/%.3f LR-diff %.3f" % (
            name, len(x) / audio.SR, dt, pk, rms, seam, ref, min(parts), max(parts),
            float(np.mean(np.abs(x[:, 0] - x[:, 1])))))
        with wave.open(os.path.join(audio._DIR, "%s.wav" % name), "wb") as w:
            w.setnchannels(2)
            w.setsampwidth(2)
            w.setframerate(audio.SR)
            w.writeframes(audio._to_i16(x).tobytes())
        del x
    print("--- environment one-shots")
    t1 = time.perf_counter()
    sfx = audio._build_env_sfx()
    print("  render %.2fs (%d sounds)" % (time.perf_counter() - t1, len(sfx)))
    missing = [n for n in audio.ENV_SFX_NAMES if n not in sfx]
    if missing:
        errors.append("missing env sfx: %s" % missing)
    for name in audio.ENV_SFX_NAMES:
        for v in sfx.get(name, []):
            pk = float(np.max(np.abs(v)))
            if not np.all(np.isfinite(v)):
                errors.append("%s: NaN/inf" % name)
            if pk > 0.8 or pk < 0.1:
                errors.append("%s: peak %.3f out of range" % (name, pk))
            if len(v) > 9.0 * audio.SR or len(v) < 0.2 * audio.SR:
                errors.append("%s: odd length %.2fs" % (name, len(v) / audio.SR))
            if abs(v[0]) > 0.02 or abs(v[-1]) > 0.02:
                errors.append("%s: click at edge" % name)
        if name in sfx:
            v = sfx[name][0]
            print("  %-12s %5.2fs peak %.2f rms %.3f var %d" % (
                name, len(v) / audio.SR, np.max(np.abs(v)), np.sqrt(np.mean(v * v)), len(sfx[name])))
    if not api or not audio._ok:
        return
    print("--- lazy loading through the public API")
    for name in audio.AMB_ENV:
        audio.ambience(name, 0.5)
    t1 = time.perf_counter()
    while time.perf_counter() - t1 < 80 and not all(audio._amb[n]["on"] for n in audio.AMB_ENV):
        audio.update(1 / 30)
        time.sleep(0.03)
    for _ in range(60):
        audio.update(1 / 30)
    late = [n for n in audio.AMB_ENV if not audio._amb[n]["on"]]
    if late:
        errors.append("lazy loops never started: %s" % late)
    print("  all on after %.1fs; gen times %s" % (time.perf_counter() - t1, {
        k: round(v, 2) for k, v in audio._gen_times.items() if k in audio.AMB_ENV or k == "env_sfx"}))
    nocache = [n for n in audio.AMB_ENV if not os.path.isfile(audio._track_path(n))]
    if nocache:
        errors.append("not cached: %s" % nocache)
    notready = [n for n in audio.ENV_SFX_NAMES if n not in audio._sfx]
    if notready:
        errors.append("env sfx not installed: %s" % notready)
    for name in audio.ENV_SFX_NAMES:
        audio.play(name, 0.4, -0.5)
    for name in audio.AMB_ENV:
        audio.ambience(name, 0)
    for _ in range(60):
        audio.update(1 / 30)
    if any(audio._amb[n]["on"] for n in audio.AMB_ENV):
        errors.append("soundscape loops did not stop")
    if any(n in audio._sounds for n in audio.AMB_BEDS):
        errors.append("beds not released after stopping")


def main_env():
    os.environ["SDL_AUDIODRIVER"] = "dummy"
    os.environ.setdefault("SDL_VIDEODRIVER", "dummy")
    t0 = time.perf_counter()
    errors = []
    audio.pre_init()
    pygame.init()
    audio.init()
    print("init %.2fs ok=%s" % (time.perf_counter() - t0, audio._ok))
    if audio._thread is not None:
        audio._thread.join(60)
    test_env(errors)
    if errors:
        print("\nFAILED:")
        for e in errors:
            print("  -", e)
        return 1
    print("\nENV OK  (total %.1fs)" % (time.perf_counter() - t0))
    return 0


def main():
    t0 = time.perf_counter()
    audio.pre_init()
    pygame.init()
    audio.init()
    if not audio._ok:
        print("no audio device -> falling back to SDL_AUDIODRIVER=dummy")
        os.environ["SDL_AUDIODRIVER"] = "dummy"
        try:
            pygame.mixer.quit()
        except Exception:
            pass
        audio.init()
    t_init = time.perf_counter() - t0
    print("pre_init+pygame.init+init(): %.2fs  ok=%s  mixer=%s" % (t_init, audio._ok, pygame.mixer.get_init()))
    errors = []

    # ---- background generation (wait first so timings below are not disturbed)
    if audio._thread is not None:
        audio._thread.join(90)
        print("background thread finished %.2fs after start; per loop: %s" % (
            time.perf_counter() - t0, {k: round(v, 2) for k, v in audio._gen_times.items()}))

    # ---- SFX
    t1 = time.perf_counter()
    sfx = audio._build_sfx()
    t_sfx = time.perf_counter() - t1
    print("SFX render: %.2fs (%d sounds)" % (t_sfx, len(sfx)))
    missing = [n for n in audio.SFX_NAMES if n not in sfx]
    if missing:
        errors.append("missing sfx: %s" % missing)
    loud = []
    for name in audio.SFX_NAMES:
        for v in sfx.get(name, []):
            pk = float(np.max(np.abs(v)))
            rms = float(np.sqrt(np.mean(v * v)))
            if not np.all(np.isfinite(v)):
                errors.append("%s: NaN/inf" % name)
            if pk > 0.9 or pk < 0.15:
                errors.append("%s: peak %.3f out of range" % (name, pk))
            if rms < 0.01 or rms > 0.5:
                errors.append("%s: rms %.4f out of range" % (name, rms))
            if len(v) > 4.3 * audio.SR or len(v) < 0.015 * audio.SR:
                errors.append("%s: odd length %.2fs" % (name, len(v) / audio.SR))
            if abs(v[0]) > 0.02 or abs(v[-1]) > 0.02:
                errors.append("%s: click at edge" % name)
            loud.append(rms)
        if name in sfx:
            v = sfx[name][0]
            print("  %-16s %5.2fs peak %.2f rms %.3f var %d" % (
                name, len(v) / audio.SR, np.max(np.abs(v)), np.sqrt(np.mean(v * v)), len(sfx[name])))
    if t_sfx > 1.5:
        errors.append("sfx generation too slow: %.2fs" % t_sfx)

    # ---- loops (direct render)
    os.makedirs(audio._DIR, exist_ok=True)
    total = 0.0
    for name in audio.TRACKS + audio.AMB_CORE:
        t1 = time.perf_counter()
        x = audio._render_track(name)
        dt = time.perf_counter() - t1
        total += dt
        pk = float(np.max(np.abs(x)))
        rms = float(np.sqrt(np.mean(x * x)))
        if not np.all(np.isfinite(x)):
            errors.append("%s: NaN/inf" % name)
        if x.ndim != 2 or x.shape[1] != 2:
            errors.append("%s: not stereo" % name)
        if pk > 0.7:
            errors.append("%s: peak %.3f too hot" % (name, pk))
        if rms < 0.035 or rms > 0.13:
            errors.append("%s: rms %.4f out of range" % (name, rms))
        d = np.abs(np.diff(x, axis=0))
        ref = float(np.percentile(d, 99.9))
        seam = float(np.max(np.abs(x[0] - x[-1])))
        if seam > max(ref * 1.5, 0.01):
            errors.append("%s: loop seam jump %.4f (ref %.4f)" % (name, seam, ref))
        k = int(0.25 * audio.SR)
        e_end = float(np.sqrt(np.mean(x[-k:] ** 2)))
        e_start = float(np.sqrt(np.mean(x[:k] ** 2)))
        sdiff = float(np.mean(np.abs(x[:, 0] - x[:, 1])))
        print("  %-9s %5.1fs render %.2fs peak %.3f rms %.3f seam %.4f (ref %.4f) rms end/start %.3f/%.3f LR-diff %.3f" % (
            name, len(x) / audio.SR, dt, pk, rms, seam, ref, e_end, e_start, sdiff))
        i16 = audio._to_i16(x)
        with wave.open(os.path.join(audio._DIR, "%s.wav" % name), "wb") as w:
            w.setnchannels(2)
            w.setsampwidth(2)
            w.setframerate(audio.SR)
            w.writeframes(i16.tobytes())
    print("loops total render: %.2fs" % total)
    if total > 15.0:
        print("WARNING: loop generation above the 15 s target (%.2fs) - machine busy?" % total)
    if total > 40.0:
        errors.append("loop generation too slow: %.2fs" % total)
    print("mean SFX rms %.3f; music rms <=0.11 (x music gain %.2f x default vol %.2f)" % (
        float(np.mean(loud)), audio._MUSIC_GAIN, audio._vol_music))

    # ---- public API smoke test
    for name in audio.SFX_NAMES:
        audio.play(name, 0.5, 0.3)
    audio.play("shoot_pistol")
    audio.play("shoot_pistol")  # retrigger-limited
    audio.play("does_not_exist")
    audio.play("pickup", volume=2.0, pan=-5)
    audio.set_volume(sfx=0.8, music=0.5)
    audio.set_volume()
    audio.music("nope")
    audio.ambience("nope", 1)
    audio.ambience("amb_wind", 0.6)
    audio.ambience("amb_fire", 1.0)
    for nm in ("menu", "menu", "combat", "boss", None, "xmas", "campfire"):
        audio.music(nm)
        for _ in range(40):
            audio.update(1 / 30)
        print("  music(%r): cur=%r slots=%s amb=%s" % (
            nm, audio._cur, [(s["name"], round(s["gain"], 2)) for s in audio._slots],
            [(k, round(a["gain"], 2)) for k, a in audio._amb.items() if a["on"]]))
        if audio._ok and audio._cur != nm:
            errors.append("music(%r) did not start" % (nm,))
    if audio._ok and not (audio._amb["amb_wind"]["on"] and abs(audio._amb["amb_wind"]["gain"] - 0.6) < 1e-6):
        errors.append("ambience did not reach its target")
    audio.ambience("amb_wind", 0)
    audio.ambience("amb_fire", 0)
    audio.music(None)
    for _ in range(90):  # 3 s > _AMB_FADE 2.2 s glide from full gain
        audio.update(1 / 30)
    if audio._ok and any(a["on"] for a in audio._amb.values()):
        errors.append("ambience did not stop")
    audio.update("garbage")
    eager = [n for n in audio._GEN_ORDER if n not in audio._LAZY]
    cached = [n for n in eager if os.path.isfile(audio._track_path(n))]
    print("cached loops:", cached)
    if audio._ok and len(cached) != len(eager):
        errors.append("cache incomplete")
    test_env(errors)

    if errors:
        print("\nFAILED:")
        for e in errors:
            print("  -", e)
        return 1
    print("\nALL OK  (total %.1fs)" % (time.perf_counter() - t0))
    return 0


if __name__ == "__main__":
    sys.exit(main_env() if "--env" in sys.argv else main())
