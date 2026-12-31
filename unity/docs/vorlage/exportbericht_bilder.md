# Exportbericht Bilder

Stand: 2026-12-30. Quelle: `<VORLAGE>` (Python-Fassung "Polishing 15"). Erzeugt mit `unity/export/export_bilder.py`.

```
.venv/Scripts/python.exe -I unity/export/export_bilder.py <VORLAGE> unity/Content/sprites
```

Erfolg: letzte Zeile `BILDER OK`. Kein Fenster, kein Ton. Laufzeit gemessen 17 bis 72 s (der erste Lauf war der langsamste).
Der Lauf ist wiederholbar: Zwei Läufe ergaben Byte für Byte dieselben Dateien.

## Umfang

| Gruppe | Bilder | Leuchtebenen | Größe | Inhalt |
|---|---|---|---|---|
| chars | 874 | 512 | 1,04 MB | 52 Figuren zu 16 Bildern, 42 Bilder am Boden |
| tiles | 685 | 0 | 1,05 MB | Böden, Wände, Türen, Kanten, Schatten, Leere |
| props | 157 | 62 | 0,44 MB | 87 Props, 25 eigene Wracks, 27 Trümmerhaufen, 4 Fahrzeuge, 8 Fahnen, 6 Zusatzteile |
| ui | 34 | 9 | 0,34 MB | 14 Porträts, Logo, 8 Fadenkreuze, 11 Ebenen der Titel-Skyline |
| fx | 36 | 5 | 0,04 MB | Decals, Geschosse, Schwungbögen, Lichtformen, Partikel |
| icons | 72 | 0 | 0,03 MB | 35 Symbole, 20 Cyber-Mods, 8 Marker, 6 Figurenzeichen, 3 Sterne |
| weapons | 21 | 10 | 0,01 MB | Waffen in der Hand |
| **Summe** | **1.879** | **598** | **2,94 MB** | 2.477 PNG; `sprites.json` zusätzlich 0,23 MB |

221 Dateien sind bytegleiche Doppel (zum Beispiel ähnliche Laufbilder). Bei 2,94 MB lohnt kein Zusammenlegen.

## Aufbau von sprites.json

- `sprites`: je Bild `id` (Pfad ohne Endung), `width`, `height`, `anchorX`, `anchorY` in Pixeln von oben links, `glow`.
  Bei `glow: true` gibt es `<id>_glow.png` in gleicher Größe; es hat keinen eigenen Eintrag. `additive: true` heißt: additiv zeichnen.
  Der Anker kann außerhalb des Bildes liegen (Skyline-Ebenen).
- `characters`: Richtungen, Bilderzahl, Kopfpunkt (`headX/Y`, für Mützen), Drehpunkt der Hand (`handX/Y`), Bild am Boden (`corpse`), `flying`.
- `props`: Art, Variante, `flat`, `destroyed` (Kennung des Wracks oder `null`), bei Viertel-Fassungen `district`.
- `tiles`: Kachelmaß, Wandversatz, Bits der Wandoberseiten, Viertelnamen in der Reihenfolge der Vorlage (0 bis 4).

## Kennungen

- Helden: `chars/hero_<big|small>_<klasse>/<richtung>_<0-3>`; `big` ist Kai, `small` ist Milo. Klassen: runner, hacker, tank, medic, ghost, pyro, santa.
- Übrige Figuren: `chars/<art>/...`; Zivilisten `civilian` (Variante 0) und `civilian_1` bis `civilian_7`. Am Boden: `chars/<art>/corpse`.
- Böden: `tiles/common/<boden>_<v>`, Viertel-Fassung `tiles/<viertel>/<boden>_<v>`. Gibt es eine Viertel-Fassung, gilt nur sie.
- Wände: `tiles/<viertel>/wall_top_<00-15>_c<farbe>` und `wall_face_<v>_c<farbe>`; die Seiten der Unterstadt haben keine Farbe (`wall_face_<v>`).
  Stahlwand, Fenster und Türen liegen in `common` (`wall_steel`, `window`, `door`, `door_locked`), die offene Tür ist ein Boden (`door_open_<v>`).
- Bodenkanten: `tiles/overlay/<name>_<n|e|s|w>`: wall_base, threshold, street_curb, sidewalk_edge, snow_edge, ice_edge, `inlay_<raumart>`, `ao`; dazu `ao_nw`, `door_sill`.
- Props: `props/<art>_<v>`, Viertel-Fassung `props/<art>_<viertel>_<v>`, Wrack mit `_destroyed`.

## Maßstab und Anker

- 48 px = 1 Kachel = 1 Unity-Einheit. Wandhöhe 30 px. y zeigt nach unten.
- Figuren: Standard 56x64, Krampus 112x128, Nikolaus 128x144. Anker: Mitte, 4 px über der Unterkante.
- Props: unten Mitte. Der Fußpunkt ist die Grundlinie, sie liegt 19,2 px unter dem Prop-Punkt der Level. Der Aufzug liegt flach, Anker Mitte.
- Waffen: links Mitte, Bild zeigt nach rechts; bei Blick nach links vertikal spiegeln.
- Kacheln: oben links. Wandoberseiten 30 px nach oben versetzen, Wandseiten (48x30) 18 px nach unten.
- Geschosse: Anker ist die Spitze. Schwungbögen: Anker ist der Drehpunkt, 18 px über dem Fußpunkt; Schwungbögen sind in y auf 0,9 gestaucht,
  gedreht stimmt das nur ungefähr. Reichweite und Winkel sind in das Bild eingebrannt: Ändert sich die Waffe, passt der Bogen nicht mehr.

## So setzt die Vorlage Figuren zusammen

- Jede Figur ist ein fertiges Bild je Richtung und Schritt: 4 Richtungen (`down`, `up`, `left`, `right`) mal 4 Bilder. `left` ist bei allen 52 Figuren
  exakt das gespiegelte `right` (Pixelvergleich). Bild 0 ist die Ruhepose. Beine, Körper, Kopf und Klassenausrüstung sind schon eingebrannt.
- Darüber kommen zur Laufzeit: Leuchtebene, Waffe, Weihnachtsmütze (`props/hat_santa` auf den Kopfpunkt, nicht bei Blick nach oben), Eisblock bei Frost.
- Die Waffe sitzt am Handpunkt plus (cos·9, sin·6) px in Zielrichtung, bei Blick nach oben hinter dem Körper, sonst davor.
- Laufbild = floor(anim) mod 4; anim wächst um 10 je Sekunde (Spieler), 20 beim Ausweichen, meist 9 bei Gegnern.
- Trefferweiß ist eine Silhouette mit Alpha 150; nicht exportiert, der Host bildet sie aus dem Farbbild.

## Zeichenreihenfolge

1. Boden, Raumecken-Schatten (`ao_*`), Kanten (`overlay`), Decals; Aufzug.
2. Nach y sortiert: Wandzeile (Südkante), Props (Grundlinie), Aufhebbares (y + 6), Leichen (y - 1), Figuren (y), Spieler (y + 0,1).
   Kontaktschatten (`fx/shadow`, auf Größe gezogen) direkt unter dem jeweiligen Objekt.
3. Geschosse, Strahlen, Partikel, Ringe; danach Dampf, Marker und Oberfläche.

## Licht-Hinweise für den Host

- Leuchtebenen sind unbeleuchtet und additiv und gehen voll in den Bloom. Nie mit Licht multiplizieren. Teile sind deckend schwarz
  (Skyline: verdeckte Fenster); bei normaler Überblendung würden sie die Farbebene schwärzen. Mehrere Skyline-Ebenen erst untereinander normal überblenden, dann addieren.
- Schild-Leuchten (`neon_sign`) zeichnet die Vorlage absichtlich nicht, weil der Text sonst doppelt wirkt. Aufzug-Leuchten nur bei offenem Ausgang.
- `fx/light_radial` ist die Lichtkurve (1-d²)² der Vorlage als Cookie; die Abfallkurve von `Light2D` ist eine andere.
- `fx/light_pool` (Bodenlicht) und `fx/light_reflection` (nasser Boden) sind weiß und werden eingefärbt. Geschosse, Ring, Funken und Gang-Zeichen ebenso.
- Farben, Radien und Flackern der Lampen: `bereich_grafik.md`, Abschnitte REGELN und DATEN.

## Was das Skript selbst nachzeichnet

Die Vorlage zeichnet diese Formen mitten in der Spielschleife, nicht in einer aufrufbaren Routine. Das Skript bildet sie mit denselben Maßen nach:
Raumecken-Schatten, Geschosse, Flammenwolke, Ring, Funken, Dampf, Eisblock, Schwungbögen, Geschützrohr, Lichtkegel.
Die übrigen Bodenkanten zeichnet die Originalroutine auf eine leere Fläche.

## Abweichungen von der Vorlage

- `maxtac` und `terminator` haben hier eine Leuchtebene (getönt aus `swat`); die Vorlage vergisst sie. Die Tönung macht das Visier bei `maxtac` matt violett statt rot:
  bei Bedarf heller einfärben.
- Spielzeugwagen des Nordpol-Towers haben ein eigenes Wrack statt des normalen Autowracks.
- Die Kacheln der Leere hängen in der Vorlage am Programmstart (`hash()` auf Text); hier haben sie einen festen Zufallsstart.

## Was fehlt und warum

- OpenGL-Teile (Schnee, Regen, Nebel, Bloom, Horizont, Sterne): Shader, keine Bilder. Keine der benutzten Routinen brauchte einen OpenGL-Kontext.
- Mündungsfeuer: Die Vorlage hat kein Bild dafür, nur einen Lichtblitz und Funken (`fx/light_radial`, `fx/spark_2`, `fx/spark_3`).
- Klassensymbole: gibt es in der Vorlage nicht; sie benutzt Porträt und Klassenfarbe.
- Basisfassung von Straße, Gehweg und Oberseite der Normalwand: im Spiel nie sichtbar, jedes Viertel ersetzt sie.
- Marker `key_e` und `btn_a`: eingebrannte Tasten wären nach einer Umbelegung falsch (W-19).
- Waffenbild der Faust: in der Vorlage leer. Das Symbol `icons/fist` ist da.
- Dächer, Fassaden, Lichterketten, Fensterlicht, Straßenbänder, Teppiche, Bodenfugen und Eckenschmuck: hängen an Gebäude- oder Kartenform, kein festes Bild.
- Strahlen und Angriffsansagen: werden in jeder Länge neu gezeichnet; der Host zieht `fx/spark_2` oder zeichnet Linien.
- Panels, Balken, Texte und Namensschilder: Fläche und Text im `FramePlan`.
- Bodenschatten der Fahrzeuge: Rechteck (Fahrzeug plus 8 px, Radius 12, schwarz mit Alpha 90).

## Schriften

Nicht kopiert. Die Vorlage benutzt `ui.ttf` (Barlow, Copyright 2017 The Barlow Project Authors) und `mono.ttf` (Share Tech Mono, Copyright 2012 Carrois Type Design,
geschützter Name "Share"). Beide stehen unter der SIL Open Font License 1.1; die Lizenztexte liegen neben den Schriften. In den Skyline-Bildern sind einige Wörter damit gerendert.

## Angesehen

Übersichtsbögen von Figuren, Figuren-Leuchtebenen, Props, Symbolen, Waffen, Kacheln, Kanten, Effekten und Oberfläche; bei den Figuren `down_0`, `right_1` und
das Bild am Boden, bei den Wandoberseiten drei der 16 Formen. Einzeln geöffnet wurden diese Dateien:

| Datei | Zu sehen |
|---|---|
| `chars/hero_big_runner/down_0` | Kai mit dunklen Locken, hochgeschobener Brille, blauer Jacke, orangem Schal |
| `chars/hero_small_ghost/right_1` | Milo dunkel gekleidet im Schritt nach rechts, cyanfarbene Lichtkanten |
| `chars/thug/down_0` | Schläger mit grünem Irokesen, dunkler Jacke, blauer Hose |
| `chars/krampus/down_0` und `_glow` | gehörnter Boss mit Krallen und Reaktor; in der Leuchtebene nur Augen, Risse und Reaktor |
| `tiles/undercity/wall_top_05_c0` | rostiges Wellblech mit Schneefleck |
| `tiles/undercity/wall_face_4` | Ziegelwand mit Plakat, Eiszapfen und Schneerand |
| `tiles/overlay/door_sill` | Messingrahmen mit Mittelstrich |
| `props/vending_0` | roter Getränkeautomat mit Schneehaube |
| `props/crate_0_destroyed` | dunkler, gezackter Kistenrest |
| `icons/medkit` | weißer Koffer mit rotem Kreuz |
| `weapons/railgun` | dunkles Gewehr mit blauen Spulen, zeigt nach rechts |

Dazu zwei Probeszenen, nur aus den PNG und `sprites.json` gebaut: eine Straße im Neon-Basar (Wand, Props, Figuren, Waffe in der Hand) und das Titelbild.
Anker, Wandversatz und Skyline passten zusammen. Aufgefallen: Auf der Spielkiste (`dumpster_north_tower`) steht "TO S", weil der Pixelschrift der Vorlage das Y fehlt.

## Geprüft und nicht geprüft

- Geprüft: Skript bis `BILDER OK` gelaufen; Index und Platte in einem zweiten, unabhängigen Vergleich gleich (jedes PNG genau einmal); alle Verweise auf Wracks und Bilder
  am Boden vorhanden; leeres Bild und Magenta führen zum Abbruch (Gegenprobe); keine echten Vornamen in Kennungen, Skript und JSON; Vorlage unverändert (Prüfsummen).
- Nicht geprüft: Aussehen in Unity (Licht, Bloom, Filter), Laden und Packen von 2.477 Dateien im Host, direkter Bildvergleich mit dem laufenden Python-Spiel.
  Nicht jedes einzelne Bild wurde angesehen.
