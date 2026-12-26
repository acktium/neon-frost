# NEON FROST im Browser

Dasselbe Spiel wie am PC: Der Python-Code läuft mit Pyodide (WebAssembly) im Browser, `web/` ersetzt nur die Plattform-Teile.

- Starten: `Web-Version starten.bat` im Projektordner. Von Hand: `PY web/build.py`, dann `PY web/serve.py`, dann http://localhost:8123
- `web/dist/` ist das fertige Ergebnis (rund 48 MB, nur statische Dateien, kein Server-Code, keine Anfragen an andere Dienste). Es wird nie eingecheckt.

| Datei | Aufgabe |
|---|---|
| `build.py` | baut `dist/`: lädt Pyodide (feste Version, Prüfsumme), packt die Spielmodule, erzeugt alle Klänge aus `audio.py`. Braucht numpy, pygame-ce und ffmpeg |
| `host.js` | Laden, WebGL2, WebAudio, Eingabe, Bildtakt |
| `touch.js` | Touch-Steuerung am Handy: meldet sich als zusätzliches Gamepad; Spiel- und Menü-Tasten wechseln automatisch. Am PC testen mit `?touch` |
| `py/web_boot.py` | verbindet pygame mit `host.js`; `Layer` lenkt große Blits auf `blit/` um; Spielstände in localStorage |
| `py/audio.py` | ersetzt `audio.py` (gleiche Funktionen) |
| `blit/` | schnelles Zeichnen mit Transparenz (SIMD). Baubefehl steht oben in `blit.ts` |
| `fonts/` | freie Schriften (OFL, Lizenzen liegen bei): Barlow und Share Tech Mono, umbenannt, Zeilenhöhe an die PC-Schriften angepasst |

Regeln:
- Spielcode nie für das Web kopieren oder ändern. `build.py` passt `main.py` an wenigen Stellen an (`MAIN_PATCH`) und bricht ab, wenn sie nicht mehr passen.
- Shader kommen aus `fx.py`; `host.js` übersetzt sie nach GLSL ES 3.00. Neue Uniforms in `web_boot.WebRenderer.render` und `host.js` nachziehen.
- Ein neues Spielmodul gehört in `MODULES` in `build.py`.
- Messen mit `?demo` (Ebene 5): `NF.stats` in der Browser-Konsole. `?mute` schaltet stumm.

Veröffentlichung: Jeder Push auf den Zweig `web` baut und veröffentlicht https://acktium.github.io/neon-frost/ (`.github/workflows/web.yml`).
