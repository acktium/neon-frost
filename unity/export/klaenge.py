"""Erzeugt fünf Schrittgeräusche, drei weiche Menütöne und den Sprechblasenton nach Content/sounds.

Aufruf im Ordner unity: python -I export/klaenge.py Content
Rein rechnerisch, mit festem Startwert je Datei: Jeder Lauf schreibt dieselben Bytes. Schreibt nur die unten genannten
WAV-Dateien; Lautstärke, Länge und Sperren stehen in Content/sounds/sounds.json. Es erklingt nichts, am Ende stehen Messwerte.
"""
import os
import sys
import wave

import numpy as np

sys.dont_write_bytecode = True
sys.stdout.reconfigure(encoding='utf-8')

RATE = 44100
SEED = 20261231
VARIANTS = 3
FADE_IN, FADE_OUT = 0.003, 0.02
PEAK_MAX = 0.35


# ---------------------------------------------------------------- Bausteine

def times(seconds):
    return np.arange(int(round(seconds * RATE))) / RATE


def band(rng, seconds, low, high):
    """Rauschen zwischen zwei Frequenzen mit weichen Flanken (halbe Oktave), auf Effektivwert 1."""
    count = len(times(seconds))
    spectrum = np.fft.rfft(rng.standard_normal(count * 2))
    octave = np.log2(np.maximum(np.fft.rfftfreq(count * 2, 1 / RATE), 1.0))
    below = np.clip(np.log2(low) - octave, 0, None)
    above = np.clip(octave - np.log2(high), 0, None)
    noise = np.fft.irfft(spectrum * np.exp(-((below + above) / 0.5) ** 2))[:count]
    return noise / np.sqrt(np.mean(noise ** 2))


def pulse(seconds, start, rise, fall):
    """Hüllkurve: weicher Anstieg ab start, danach Abklingen."""
    t = times(seconds) - start
    ramp = np.clip(t / rise, 0, 1)
    return (0.5 - 0.5 * np.cos(np.pi * ramp)) * np.exp(-np.clip(t - rise, 0, None) / fall)


def ring(seconds, start, partials):
    """Abklingende Sinustöne: (Frequenz, Stärke, Abklingzeit)."""
    t = times(seconds)
    return sum(level * np.sin(2 * np.pi * freq * (t - start)) * pulse(seconds, start, 0.004, fall)
               for freq, level, fall in partials)


# ---------------------------------------------------------------- Schritte: Ferse, dann Ballen

def step_asphalt(rng, tone):
    d = 0.12
    heel = band(rng, d, 380 * tone, 1500 * tone) * pulse(d, 0.002, 0.005, 0.014)
    ball = band(rng, d, 700 * tone, 2600 * tone) * pulse(d, 0.038, 0.008, 0.016)
    return heel + 0.5 * ball + ring(d, 0.002, [(125 * tone, 0.8, 0.018)])


def step_wet(rng, tone):
    d = 0.17
    heel = band(rng, d, 350 * tone, 1300 * tone) * pulse(d, 0.002, 0.007, 0.016)
    splash = band(rng, d, 900 * tone, 3200 * tone) * pulse(d, 0.022, 0.022, 0.03)
    drops = sum(ring(d, rng.uniform(0.05, 0.12), [(rng.uniform(1100, 2100), 0.3, 0.006)]) for _ in range(4))
    return heel + 0.6 * splash + drops


def step_wood(rng, tone):
    d = 0.14
    tap = band(rng, d, 250 * tone, 1100 * tone) * pulse(d, 0.002, 0.004, 0.012)
    board = [(178 * tone, 1.0, 0.026), (322 * tone, 0.7, 0.02), (545 * tone, 0.4, 0.013)]
    return 0.6 * tap + ring(d, 0.002, board) + 0.35 * ring(d, 0.045, board)


def step_metal(rng, tone):
    d = 0.17
    tap = band(rng, d, 500 * tone, 2200 * tone) * pulse(d, 0.002, 0.004, 0.01)
    plate = [(240 * tone, 0.7, 0.02), (640 * tone, 0.6, 0.032), (1130 * tone, 0.4, 0.028), (1870 * tone, 0.2, 0.02)]
    return 0.6 * tap + ring(d, 0.002, plate) + 0.3 * ring(d, 0.048, plate)


def step_indoor(rng, tone):
    d = 0.11
    heel = band(rng, d, 200 * tone, 850 * tone) * pulse(d, 0.002, 0.006, 0.014)
    ball = band(rng, d, 300 * tone, 1300 * tone) * pulse(d, 0.036, 0.008, 0.014)
    return heel + 0.45 * ball + ring(d, 0.002, [(110 * tone, 0.6, 0.016)])


# ---------------------------------------------------------------- Oberfläche und Stimme

def ui_move(rng, tone):
    d = 0.07
    return ring(d, 0.0, [(560, 1.0, 0.012), (1120, 0.12, 0.007)]) + 0.1 * band(rng, d, 400, 1500) * pulse(d, 0.0, 0.004, 0.008)


def notes(first, second):
    d = 0.18
    return ring(d, 0.0, [(first, 0.8, 0.025), (2 * first, 0.1, 0.012)]) + ring(d, 0.055, [(second, 1.0, 0.03), (2 * second, 0.1, 0.014)])


def ui_select(rng, tone):
    return notes(523.25, 783.99)


def ui_back(rng, tone):
    return notes(523.25, 392.0)


def speech_blip(rng, tone):
    """Ein gemurmelter Laut: Grundton mit wenigen Obertönen, weich an- und abschwellend."""
    d = 0.075
    t = times(d)
    voice = sum(level * np.sin(2 * np.pi * 205 * tone * part * t) for part, level in ((1, 1.0), (2, 0.6), (3, 0.25), (4, 0.08)))
    return (voice + 0.12 * band(rng, d, 300, 900)) * np.sin(np.pi * t / d) ** 2


# Kennung: Bauweise, Zahl der Varianten, Effektivwert der ganzen Datei
SOUNDS = {
    'step_asphalt': (step_asphalt, VARIANTS, 0.026),
    'step_wet': (step_wet, VARIANTS, 0.026),
    'step_wood': (step_wood, VARIANTS, 0.028),
    'step_metal': (step_metal, VARIANTS, 0.024),
    'step_indoor': (step_indoor, VARIANTS, 0.026),
    'ui_move': (ui_move, 1, 0.036),
    'ui_select': (ui_select, 1, 0.044),
    'ui_back': (ui_back, 1, 0.038),
    'speech_blip': (speech_blip, VARIANTS, 0.045),
}
TONES = (0.94, 1.0, 1.06)


def finish(samples, level):
    """Ränder auf null, dann auf den Effektivwert bringen; nichts wird abgeschnitten."""
    fade_in, fade_out = int(FADE_IN * RATE), int(FADE_OUT * RATE)
    samples = samples - np.mean(samples)
    samples[:fade_in] *= 0.5 - 0.5 * np.cos(np.pi * np.arange(fade_in) / fade_in)
    samples[-fade_out:] *= 0.5 + 0.5 * np.cos(np.pi * np.arange(1, fade_out + 1) / fade_out)
    samples = samples * level / np.sqrt(np.mean(samples ** 2))
    peak = np.max(np.abs(samples))
    if peak > PEAK_MAX:
        sys.exit('FEHLER: Spitze %.2f, erlaubt sind %.2f' % (peak, PEAK_MAX))
    return samples


def save(path, samples):
    with wave.open(path, 'wb') as file:
        file.setnchannels(1)
        file.setsampwidth(2)
        file.setframerate(RATE)
        file.writeframes(np.round(samples * 32767).astype('<i2').tobytes())


def measure(path):
    with wave.open(path) as file:
        samples = np.frombuffer(file.readframes(-1), '<i2') / 32768
        rate = file.getframerate()
    power = np.abs(np.fft.rfft(samples, 1 << 16)) ** 2
    center = np.sum(power * np.fft.rfftfreq(1 << 16, 1 / rate)) / np.sum(power)
    print('%-20s Spitze %.3f  Effektivwert %.4f  Länge %.3f s  Schwerpunkt %4.0f Hz  Ränder %.4f %.4f' % (
        os.path.basename(path), np.max(np.abs(samples)), np.sqrt(np.mean(samples ** 2)), len(samples) / rate, center,
        abs(samples[0]), abs(samples[-1])))


def main():
    if len(sys.argv) != 2 or not os.path.isdir(os.path.join(sys.argv[1], 'sounds')):
        sys.exit(__doc__)
    folder = os.path.join(sys.argv[1], 'sounds')
    for number, (name, (build, count, level)) in enumerate(SOUNDS.items()):
        for i in range(count):
            rng = np.random.default_rng([SEED, number, i])
            path = os.path.join(folder, name + ('_%d' % i if count > 1 else '') + '.wav')
            save(path, finish(build(rng, TONES[i] if count > 1 else 1.0), level))
            measure(path)
    print('Zum Vergleich:')
    for i in range(3):
        measure(os.path.join(folder, 'step_snow_%d.wav' % i))


if __name__ == '__main__':
    main()
