# Exportbericht Ton

Stand: 2026-12-30. Erzeugt mit `unity/export/export_ton.py <VORLAGE> unity/Content`. Regeln und Herkunft im Detail: `bereich_ton.md`.
**Niemand hat die Klänge angehört.** Geprüft sind nur messbare Eigenschaften (Abschnitt 5).

## 1. Ergebnis

90 Klänge in 144 WAV-Dateien, 38,92 MB (Grenze 40 MB); alle 16 Bit. Rund 36 s Laufzeit, wiederholte Läufe liefern bitgleiche WAV.

| Gruppe (`category` / `group`) | Klänge | Dateien | MB |
|---|---|---|---|
| weapon (Waffen, Fähigkeiten) | 24 | 45 | 1,24 |
| hit (Treffer) | 6 | 17 | 0,27 |
| ui (Menü, Belohnung, Rückmeldung) | 17 | 21 | 1,26 |
| world (Welt, Ferne) | 24 | 39 | 7,05 |
| voice (Stimme) | 5 | 8 | 0,54 |
| loop / weather | 3 | 3 | 4,32 |
| loop / bed (Distrikt-Betten) | 5 | 5 | 12,80 |
| loop / emitter (Feuer, Neon, Maschine) | 3 | 3 | 3,84 |
| loop / indoor | 1 | 1 | 1,28 |
| loop / music (`xmas`, `gameover`) | 2 | 2 | 6,33 |

Effekte sind mono mit 44,1 kHz wie in der Vorlage, Schleifen stereo.

**Abweichung bei der Abtastrate.** Mit 44,1 kHz wären es rund 50 MB und damit über der Grenze. Deshalb liegen die Schleifen
mit 32 kHz vor (`gameover` 22,05 kHz, `amb_rain` weiter 44,1 kHz). Es fehlt nur der Anteil über 16 kHz (`gameover`: über 11 kHz),
19 bis 52 dB unter dem Gesamtpegel. Umgerechnet wird zirkulär, die Naht bleibt also erhalten. Der Host muss die Abtastrate aus
dem WAV-Kopf lesen. `--volle-rate` schreibt alles mit 44,1 kHz.

**Nicht exportiert:** die Synth-Stücke `menu`, `explore`, `combat`, `boss`, `campfire` (Triage WEG, durch mp3 ersetzt).
In der Vorlage nie direkt abgespielt: `death`, `bell` (nur Ersatz für `church_bell`). Beide sind exportiert, können aber entfallen.

## 2. Felder in `Content/sounds/sounds.json`

`{ "sounds": { "<kennung>": { ... } } }`

| Feld | Bedeutung |
|---|---|
| `files` | Varianten; je Abspielen eine zufällig wählen |
| `volume` | üblicher Pegel, **Vorgabe, wenn das Ereignis keinen eigenen nennt** |
| `volumeMin`, `volumeMax` | Spanne aller festen Aufrufe der Vorlage |
| `pitchJitter` | zusätzliche Tonhöhenstreuung; überall 0 (siehe Abschnitt 3) |
| `variantRates` | in die Dateien eingerechnete Abspieltempi; leere Liste = eigenständige Varianten |
| `minGapSeconds` | Mindestabstand zweier Starts am selben Ort (Raster 96 px) |
| `priority` | 3 bis 9; entscheidet, wer bei vollen Stimmen weicht |
| `mandatory`, `minGain` | Pflichtklang und sein Mindestpegel nach Entfernung und Wänden |
| `radiusPx`, `wallKeep` | Hörweite; Anteil, der je Wand übrig bleibt |
| `group`, `district`, `propKinds`, `glidePerSecond` | nur Schleifen: Mischgruppe, Viertel 0 bis 4, Prop-Arten, Pegeländerung je Sekunde |
| `lengthSeconds` | gemessene Länge der längsten Variante |

- `volume` ist der Median der Aufrufstellen. Bei acht Klängen führt der Median in die Irre; dort steht der Hauptaufruf (`MAIN_VOLUME`
  im Skript). Schusspegel folgen dem Lärmwert der Waffe wie in der Vorlage: bis 60: 0,38; bis 200: 0,52; ab 500: 0,85; sonst 0,70.
  Für Gegner gelten 0,32 / 0,42 / 0,68 / 0,50.
- Bei Wetterschleifen ist `volume` der Pegel draußen bei vollem Wetterwert; die Formeln stehen in `bereich_ton.md`.
- `category` hat die Vorlage nicht, sie ist hier festgelegt. Einen Schalter "wird nie verdrängt" kennt die Vorlage ebenfalls nicht:
  `mandatory` tragen die vier Klänge, die laut `bereich_ton.md` nie unhörbar sein dürfen (`boss_roar`, `alarm`, `siren_far`, `thunder`).
  In der Vorlage hat `siren_far` nur Priorität 5 und kann verdrängt werden.
- `minGain` ist der höchste Wert der Aufrufe (Alarm 0,40 bis 0,50, Sirene 0,30 bis 0,35, Donner 0,30, Boss-Brüllen 0,55). Drei weitere
  Aufrufe haben einen Mindestpegel nur für diesen einen Ruf und stehen deshalb nicht in der Datei: Tür beim Eintreffen von
  Verstärkung 0,15, zugehöriges `alert` 0,20, Windböe 0,25. (`bereich_ton.md` nennt für Donner 0,25 bis 0,30; der Code hat nur 0,30.)

## 3. Was die Vorlage zur Laufzeit verändert

| Veränderung | Vorlage | Nachbildung im Host |
|---|---|---|
| Tonhöhe | keine zur Laufzeit; 31 Klänge haben fertige Tempovarianten (0,94 / 1 / 1,07 oder 0,96 / 1,05) | Datei zufällig wählen, `AudioSource.pitch = 1` |
| Eigene Varianten | `siren_far`, `dog_far`, `wind_gust` | ebenso |
| Dumpfheit | vorgerenderter Tiefpass 2. Ordnung: 2200 Hz ab 0,25, 1300 Hz ab 0,45, 750 Hz ab 0,75 | `AudioLowPassFilter` je Quelle, unter 0,25 abgeschaltet |
| Panorama Effekte | links `v*(1-0,85*max(0,pan))`, rechts `v*(1+0,85*min(0,pan))` | `panStereo` hat eine andere Kurve: messen und umrechnen |
| Panorama Schleifen | je Seite `min(1,15; Wurzel(2)*cos/sin((pan+1)*45 Grad))`, höchstens 3,0 je Sekunde | wie oben |
| Schleifenpegel | gleitet linear mit `glidePerSecond` | in `AudioDirector` rechnen, Host setzt nur Werte |

Klangzufall kommt nie aus dem Zufallsstrom des Spielkerns.

## 4. Regeln der Mischung

- **Quellen:** alle 2D (`spatialBlend = 0`), Raumrechnung in `AudioDirector`.
- **Hörer:** der nächste nicht niedergeschlagene Bruder zur Quelle; liegen beide, der nächste überhaupt. Auch im Splitscreen erklingt
  jeder Klang genau einmal.
- **Entfernung:** ab `radiusPx` still, sonst `1/(1+(d/(0,22*Radius))^1,6)`; ab 70 % des Radius zusätzlich `((Radius-d)/(0,3*Radius))^0,7`.
- **Wände:** `wallKeep^min(Wände,4) * 0,82^min(Fenster,3)`, bei Raumwechsel zusätzlich 0,72.
  Dumpfheit = `min(1; 0,38*Wände + 0,15*Fenster + 0,25 bei Raumwechsel)`. Offene Türen und die Kacheln von Hörer und Quelle zählen nicht.
- **Panorama:** `0,85*dx/(|dx|+220) / (1+|dy|/700) * (1-0,45*Dumpfheit)`.
- **Pflichtklänge:** danach `max(Pegel, minGain)`. Alle anderen unter 0,003 gar nicht starten.
- **Endpegel:** Effekte `* 0,88 * Effekteregler`, Umgebungsschleifen `* 0,8 * Effekteregler`. Bei `xmas` und `gameover` ist `volume`
  schon der Endpegel bei vollen Reglern, nur Gesamt- und Musikregler kommen dazu.
- **Stimmen:** höchstens 24 Effekte. Sind alle belegt, weicht die kleinste Priorität, bei Gleichstand die älteste; ein unwichtigerer
  neuer Klang entfällt. Im Remake zusätzlich: Pflichtklänge werden nie verdrängt.
- **Mindestabstand:** `minGapSeconds` je Klang und Ortsraster, gezählt erst ab einem wirklich gestarteten Klang. Die Vorlage drosselt doppelt
  (Spiel und Tonmodul), im Remake genügt eine Stelle. Kugeleinschläge zusammen höchstens alle 0,07 s.
- **Musik im Kampf:** `max(0,66; 0,90 - 0,045*min(4,Angreifer) - 0,03*min(3,Ansagen))`, Boss 0,84; Angleichung 0,09 s nach unten,
  0,85 s nach oben, mit ungeskalter Zeit.
- **Umgebung im Kampf:** D = 0,62, Boss 0,50. Wetter `D`, Emitter `0,35+0,65*D`, Betten `0,8+0,2*D`, Innenraumton unverändert.
  Die Vorlage senkt das Bett zusätzlich schon in `soundscape.py`; im Remake nur einmal ducken.
- **Summe:** ein Limiter auf dem Master statt der Energieformel der Vorlage. Seitenkette bei lauten Effekten: Triage SPÄTER.

Diese Mischwerte stehen noch in keiner JSON-Datei; vorgesehen wäre `Content/tuning/audio.json`. Dasselbe gilt für die Tabellen der
seltenen Fernklänge je Viertel (Zahlen in `bereich_ton.md`, Abschnitt DATEN).

## 5. Prüfungen im Skript

Jede WAV wird nach dem Schreiben wieder eingelesen. Das Skript bricht ab bei: Spitze unter 0,1 oder Effektivwert unter 0,005 (still);
Spitze über 0,93, über 0,1 % der Werte über 0,9 oder mehr als 8 gleichen Spitzenwerten in Folge (übersteuert); unplausibler Länge;
Randwert eines Effekts über 0,02 (Knacken); Sprung oder Knick an der Schleifennaht über dem 1,5-Fachen des in der Schleife Üblichen;
Loch in einer Umgebungsschleife; WAV ohne Eintrag; Gesamtgröße über 40 MB; `levels.json` passt nicht zur mp3.

Gegenprobe mit absichtlich beschädigten Wellen: still, zu leise, zwei Arten Übersteuerung, zu lang, Randklick und Loch wurden alle
erkannt. **Grenze:** In Rauschschleifen findet die Nahtprüfung nicht jede falsche Schnittstelle (`amb_harbor`: 8 von 20), weil dort
große Sprünge normal sind. Die Nahtlosigkeit beruht vor allem auf der zirkulären Erzeugung. Nach dem Laden in Unity anhören.

## 6. Musik (`Content/music/music.json`)

Die mp3 sind nicht kopiert. Alle Dateien der Vorlage liegen bereits im Projektordner `music/`, mit gleicher Größe und gleicher
Prüfsumme (SHA-1), ebenso `levels.json`.

| Datei | Bytes | im Projekt | Verwendung | Länge s | gain | Pegel |
|---|---|---|---|---|---|---|
| menu.mp3 | 4215789 | ja, gleich | Titel, Rast | 175,37 | 0,721 | 0,397 |
| unterstadt.mp3 | 2301837 | ja, gleich | Ebene 1 und 2 | 97,07 | 0,961 | 0,529 |
| neonbasar.mp3 | 2722461 | ja, gleich | Ebene 3 und 4 | 111,86 | 1,000 | 0,550 |
| frosthafen.mp3 | 4391469 | ja, gleich | Ebene 5 und 6 | 182,96 | 0,810 | 0,446 |
| konzern.mp3 | 3369837 | ja, gleich | Ebene 7 und 8 | 139,78 | 0,714 | 0,393 |
| nordpol.mp3 | 3545037 | ja, gleich | Ebene 9 und 10 | 139,42 | 0,800 | 0,440 |
| boss.mp3 | 4248669 | ja, gleich | Boss auf Ebene 6 und 10 | 181,76 | 0,991 | 0,545 |
| trailer.mp3 | 1224813 | ja, gleich | nicht im Spiel, nicht in `music.json` | - | - | - |

Nur im Projektordner: `menu.wav` und `trailer_analysis.json`; das Remake braucht beide nicht.

- `states`: `source` = `track` (Kennung aus `tracks`), `district` (Stück des Viertels) oder `sound` (Schleife aus `sounds.json`).
- Vorrang im Spiel: Boss, dann Kampf, dann Weihnachtsbaum (ab 230 px, hält bis 320 px), sonst Erkunden. Kampf und Erkunden spielen
  dasselbe Stück ohne Neustart weiter.
- Pegel = `min(maxVolume; volume * Gesamtregler * Musikregler * Duck * Blende)`; `volume` = `baseVolume * gain`, nicht nochmals malnehmen.
- Überblenden mit zwei Quellen nach sin²/cos²; Zeiten je Zielzustand in `fadeOutSeconds` und `fadeInSeconds`. Für `xmas` und `gameover` sind
  es die in `bereich_ton.md` festgelegten Dateizeiten; die Vorlage selbst blendet dort 0,9 s aus und 1,8 s ein.
- `resumePosition`: Jedes Stück läuft nach einer Unterbrechung an der alten Stelle weiter.
