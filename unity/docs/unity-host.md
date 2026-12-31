# Der Unity-Teil (Host und Editor)

Stand: 2026-12-31. **Übersetzt, eingerichtet, gebaut, selbstgetestet und in Bildern angesehen mit Unity 6000.7.1f1.** Angesehen heißt: 23 Standbilder aus dem Bildtest, vom Agenten mit den Vorschaubildern verglichen. Gespielt, gehört oder mit einem Gamepad bedient hat es niemand; im echten Fenster hat es auch niemand gesehen.

## Aufbau
`Host/Boot.cs` startet aus jeder Szene, lädt `Content/`, baut alles aus Code und übergibt an `Host/GameHost.cs`. Dort steht das einzige `Update`:

```
InputReader  ->  GameApp.Update  ->  FrameRenderer  ->  AudioPlayer  ->  Vibration
```

| Aufgabe | Dateien in `Assets/NeonFrost/Host/` |
|---|---|
| Start, Fehler | `Boot`, `GameHost`, `HostArguments`, `ErrorScreen`, `DisplaySettings` |
| Dateien | `ContentFolder`, `SaveFiles` |
| Welt | `FrameRenderer`, `CameraRig`, `ScreenFrame`, `WorldUnits`, `SpriteStore`, `AtlasPacker`, `SpritePool`, `SpriteSlot`, `HostMaterials`, `Resources/NeonFrostLit.shader` (alle Bilder der Welt: beleuchtet, unbeleuchtet, Leuchten, Trefferblitz), `Resources/NeonFrostLight.hlsl` (Licht an einer Stelle, weich begrenzt) |
| Licht, Wirkung, Wetter | `LightPool` (auch Umgebungslicht), `PostFx` (Farben aus `Presentation/Frame/PictureGrade`), `WeatherView` mit `Resources/NeonFrostWeather.shader` (Schnee, Regen, Nebel, Sturm), `HostTextures`. Wolken malt der Bildplan (`SkyPainter`) |
| Oberfläche | `UiCanvas`, `UiRenderer`, `ScreenOverlays` |
| Bildtest | `Diagnose/`: `PictureTest`, `PictureStage`, `FrameMeter`. Szenenliste, Bedienung und gestellte Inhalte liegen in `Presentation/Diagnose` (`PictureScene`, `PicturePilot`, `StartPlaces`, `PictureEdits`) |
| Ton | `AudioPlayer`, `MusicPlayer`, `WavFile` |
| Eingabe | `InputReader`, `KeyMap` |

- Der Boden hat einen eigenen Vorrat (`SpritePool` mit `isFloor`).
- Beide Ansichten liegen in derselben Szene, 1000 Einheiten auseinander. So sieht keine Kamera Bilder oder Lichter der anderen.
- Wirft das Spiel einen Fehler, hält es an und zeigt ihn. Der ganze Text steht in `Player.log`.

## Befehle
| Datei | Wirkung |
|---|---|
| `BAUEN.bat` | richtet das Projekt ein, baut nach `Builds/pruefung`, startet dort den Selbsttest, kopiert nur bei Erfolg nach `Builds/spielen`. Ergebnis: `Builds/bauprotokoll.txt` |
| `SPIELEN.bat` | letzter bestandener Stand |
| `AUSPROBIEREN.bat` | letzter Bau mit den Inhalten, wie sie jetzt in `Content/` liegen; eigener Spielstand |

Die beiden letzten reichen Startparameter durch:

| Parameter | Wirkung |
|---|---|
| `-ebene 3` | beginnt auf dieser Ebene, ohne Menüs |
| `-ebene 10 -etage 2` | beginnt auf dieser Etage des End Towers |
| `-raum e03_v02` | beginnt auf dieser Karte (Dateiname in `Content/levels`) |
| `-seed 42` | fester Zufall |
| `-content ordner` | anderer Inhaltsordner |
| `-fenster` | Fenster statt Vollbild; das Spiel merkt es sich wie die Wahl in den Einstellungen |
| `-vsync` | schaltet VSync zum Vergleichen ein |
| `-bildtest ordner` | siehe Bildtest |
| `-selbsttest` | 300 Bilder ohne Ton, dann Ende; benutzt vom Bau. Jede Fehlerzeile im Protokoll lässt ihn scheitern |

### Bildtest: ansehen, ohne zu stören
Ohne Fenster und Ton, aus dem Ordner `unity`; der Ausgabeordner liegt außerhalb des Projekts:

```
"Builds/spielen/NEON FROST.exe" -batchmode -bildtest <ordner> -logFile <ordner>/lauf.log
```

Er spielt 23 feste Szenen und legt je ein PNG ab (1280 x 720, die beiden Messungen 1920 x 1080). Mit `-szene geteilt` nur diese eine. Am Ende des Protokolls steht `BILDTEST OK` oder `BILDTEST GESCHEITERT`; ein leeres Bild zählt als Fehler. Danach die PNGs selbst ansehen: Der Test prüft nicht, ob das Bild richtig ist. Dauer 1 bis 3 Minuten. Nicht mit `-nographics`: Dann zeichnet niemand.

Eine neue Szene ist ein Eintrag in `Presentation/Diagnose/PictureScene.cs`. Seltene Lagen (Wetter, Strom, Streife) stellt sie über `PictureEdits` her; an den Dateien in `Content/` ändert das nichts. Zum Vergleich: `dotnet run --project dotnet/Tools -- preview ...`. Die Vorschau zeichnet Licht schwächer (`(1 - d)²`) und kennt keine anderen Startpunkte; am Boss vergleicht man darum nur Aufbau und HUD.

**Bedienung im Editor:** Menü **NEON FROST > Prüfen** startet `PRUEFEN.bat` ohne Fenster und schreibt den Bericht in die Console, die Schlusszeile als letzte Meldung. Fehlt dotnet, steht das dort auf Deutsch. **NEON FROST > Bauen und prüfen** macht dasselbe wie `BAUEN.bat` außer dem Einrichten; ist das Projekt nicht eingerichtet, sagt es das.

Mit `-ebene`, `-raum`, `-content` oder `-selbsttest` bleiben Lauf, Statistik und Protokolle der Brüder unberührt: Alles davon liegt daneben als `probe_….txt`. Nur die Einstellungen gelten für beides.

**Im Spiel** wechseln F11 und Alt+Enter zwischen Vollbild und Fenster; die Wahl wird gespeichert. Auflösungen, die der Monitor nicht kann, stehen nicht in der Liste.

**Beschädigter Spielstand:** Lässt sich eine Datei nicht lesen, versucht das Spiel die Sicherung davor und sagt es im Menü. Die kaputte Datei bleibt als `.bad` (beim zweiten Mal `.bad2`) daneben liegen.

`BAUEN.bat` und `PRUEFEN.bat` suchen Unity in dieser Reihenfolge: Umgebungsvariable `NF_UNITY` (`Unity.exe` oder ihr Ordner), `Programme/Unity/Hub/Editor/6000.7.*`, `Programme/Unity 6000.7*` (so legt es das einzelne Installationsprogramm ab), Liste der Installationen in der Windows-Registrierung. Die Liste des Hub 4 selbst steht in einer Datenbank und wird nicht gelesen.

## Erstes Öffnen in Unity
So ging es am 30. und 31.12.2026, ganz ohne Fenster:
1. Unity 6000.7.1f1 installieren und im Unity Hub anmelden (Lizenz "Personal"). Hier liegt es unter `Programme/Unity 6000.7.1f1`. Windows-Unterstützung ist dabei.
2. `BAUEN.bat`. Es lädt die Pakete, richtet das Projekt ein (`EINRICHTEN OK`), baut, macht den Selbsttest und endet mit `BAU BESTANDEN`.
3. `PRUEFEN.bat`.

Dauer auf dem ausgelasteten Rechner: erster vollständiger `BAUEN.bat` 63 Minuten (Einrichten rund 25, der Rest Bau, davon das meiste Shader), der nächste 14 Minuten. Der erste Lauf braucht Internet.

Wer das Projekt im Editor öffnen will: Hub, *Add project from disk*, Ordner `unity`. Einrichten steht im Menü **NEON FROST > Projekt einrichten**. Play startet das Spiel aus jeder Szene (`Host/Boot.cs`). Geprüft ohne Fenster: `Unity.exe -batchmode -projectPath <unity> -executeMethod UnityEditor.EditorApplication.EnterPlaymode -selbsttest` lädt, rechnet 300 Bilder und beendet Play von selbst. Den Play-Knopf im sichtbaren Editor hat noch niemand gedrückt.

Unity erzeugt `.meta`-Dateien, `ProjectSettings/`, `Packages/packages-lock.json`, `Assets/Settings/`, `Assets/Start.unity`, `Assets/DefaultVolumeProfile.asset` und `Assets/UniversalRenderPipelineGlobalSettings.asset`. Sie gehören ins Repository; `Library/`, `Temp/`, `Logs/`, `UserSettings/` und `Builds/` nicht.

### Pakete
Direkt verlangt `Packages/manifest.json` nur Input System 6.7.0, Universal RP 17.7.0, uGUI 2.7.0 und fünf Unity-Module (Ton, Bilder laden, Oberfläche, zweimal WebRequest für mp3). Kennt Unity die Fassung des Projekts nicht (`ProjectVersion.txt` fehlt), trägt es beim Öffnen rund 40 weitere ein, darunter Statistik und Käufe. Die gehören nicht ins Spiel: Eintrag und `packages-lock.json` löschen, noch einmal einrichten.

### Warnungen UAL0010 und UAL0013
Unity 6000.7 kann Code neu laden, ohne das Programm neu zu starten. Ein `static`-Feld behält dabei seinen alten Wert; darum verlangt Unity an jeder Klasse mit `static`-Feldern eine Angabe, ob es sie aufräumen soll. Bei uns gibt es nichts aufzuräumen: Regel A4 verbietet veränderliche `static`-Felder in Core, Presentation und Host und wird von `PRUEFEN.bat` geprüft. Core und Presentation dürfen Unitys Attribute auch nicht tragen (A1). Darum schaltet je eine Datei `csc.rsp` neben der `asmdef` genau diese beiden Meldungen ab. Alle anderen bleiben an.

## Was zu prüfen ist
Von oben nach unten; jede Zeile setzt die vorigen voraus.

| Ansehen | Wenn es nicht stimmt |
|---|---|
| Menü sichtbar, Umlaute richtig | `UiCanvas.LoadFont`, `UiRenderer` |
| Boden, Wände, Figuren sichtbar und beleuchtet, nicht rosa | rosa = Shader fehlt: `HostMaterials`, Einrichten wiederholen |
| Neon leuchtet, getroffene Gegner blitzen weiß | `NeonFrostLit.shader`, `HostMaterials` |
| Keine Striche zwischen den Kacheln, kein Flimmern beim Laufen | `SpriteStore` (Rand), `CameraRig.Aim` (Rundung) |
| Taschenlampe zeigt dorthin, wohin gezielt wird | `LightPool.Apply` (Drehung) |
| Schnee neben Lampen behält seine Zeichnung | `NeonFrostLit.shader` (Kurve am Ende) |
| Helligkeit wie die Python-Fassung, dunkel und doch lesbar | `LightPool.Falloff`, `PostFx`, Farbraum in `Setup` |
| Geteiltes Bild: beide Hälften mit eigener Grundhelligkeit | `AmbientLight` |
| Schnee fällt nach unten und mit dem Wind, bleibt beim Laufen an der Welt | `WeatherView`, `NeonFrostWeather.shader` |
| Z und Y wie auf der Tastatur beschriftet, Mausrad ein Schritt je Raste | `KeyMap`, `InputReader.ReadMouse` |
| Gamepad: Stick nach oben läuft nach oben, Vibration endet auch bei Pause und Fensterwechsel | `InputReader` |
| Klänge ohne Knacken, Schleifen enden, Musik blendet über | `AudioPlayer`, `MusicPlayer` |
| Auflösung und Vollbild aus den Optionen wirken, F11 und Alt+Enter schalten genau einmal um | `DisplaySettings`, `AppSettings`, `Setup` (`allowFullscreenSwitch`) |
| Gleichmäßig 60 Bilder je Sekunde (Profiler, viele Gegner, geteiltes Bild) | zuerst Lichter, dann Wetter |

## Unsicher
| Stelle | Annahme | Folge, wenn falsch |
|---|---|---|
| Schatten | Der Bildplan nennt keine Hindernisse; Licht scheint durch Wände | fehlt bewusst, braucht eine Erweiterung von `FramePlan` |
| Wetter in Bewegung | Schnee, Regen und Schneesturm sind nur als Standbild angesehen | flimmert, zu schnell |
| Lautstärke | Viele Klänge zugleich werden gedämpft (`VoicePool.DampingFor`); gerechnet, nicht gehört | zu leise oder verzerrt |
| `MusicPlayer` | Windows spielt mp3 über `UnityWebRequestMultimedia`. Dass alle Stücke da sind, prüft der Selbsttest; gehört hat es niemand | Musik bleibt still, Fehler im Protokoll |
| `InputReader` | Mausrad 1 je Raste und unverarbeitete Sticks laut Quelle des Input Systems; kein echtes Gerät probiert | Steuerung reagiert falsch |

## Bewiesen
| Stelle | Befund |
|---|---|
| Übersetzen | alle vier Assemblies ohne Fehler und ohne Warnung. Ein Fehler war echt: Unity lehnt `IReadOnlyList<Key> x = { ... }` ohne `new[]` ab |
| `Setup` | Feldnamen `activeInputHandler`, `submitAnalytics`, `m_PostProcessData` stimmen; URP mit 2D-Renderer, Material und Szene entstehen |
| Shader | alle eigenen Shader zeichnen im Bild; nichts ist rosa. Unity baut auch mit kaputtem Shader zu Ende; `Editor/Build` prüft darum nach dem Bau und lässt ihn scheitern |
| Weiße Bodenflächen | gewöhnliche Schneekacheln, in der Vorlage ebenso eckig. Grell waren sie, weil die weiche Lichtgrenze fehlte; jetzt behalten sie ihre Zeichnung |
| Farbraum | **Gamma**, nicht linear: Lampen, Tönungen und Halbtransparentes der Vorlage sind in Gamma gemischt. Linear waren Lampen und Feuerschein fast weg, das Bild flach und grau. `Setup` stellt es ein; ein Wechsel übersetzt alle Shader neu (rund 20 Minuten) |
| Werte am Bild | Leuchtebene ohne Verstärkung (1,4 machte Neon blass), Ansagen, Namen und Wirkungen unbeleuchtet (im Dunkeln lesbar), Tonemapping aus (es wusch das Bild aus) |
| Geteiltes Bild | beide Hälften gefüllt, eigene Kamera, eigenes Umgebungslicht, eigener Trefferrand, Trennlinie |
| Ausrichtung | nichts steht kopf oder ist gespiegelt; Verdeckung, Schatten, Leben, Marker, Minikarte und Umlaute stimmen |
| Play | siehe "Erstes Öffnen" |
| `HostCompile` | die DLLs liegen unter `Editor/Data/Managed/UnityEngine`, die Pakete unter `Library/ScriptAssemblies` |
| Selbsttest | läuft mit `-batchmode -nographics` und auch mit echter Grafikkarte (`-batchmode` allein), beide ohne Fehlerzeile |
| Umzug | eine Kopie von `Builds/spielen` in einem fremden Ordner besteht den Selbsttest; Inhalte und Musik liegen im Build |
| Selbsttest scheitert richtig | fehlt ein Musikstück oder eine Waffe, meldet er es |

Der Selbsttest zeigt nichts und spielt nichts hörbar ab. Er beweist, dass das gebaute Spiel startet, seine Inhalte lädt und 300 Bilder ohne Fehlerzeile rechnet, sonst nichts. Seine Probe-Partie liegt danach als `probe_….txt` beim Spielstand; die Dateien der Brüder bleiben unberührt.

## Bildrate
Gemessen im Bildtest am 31.12.2026 auf der Intel Arc A350M, 1920 x 1080, je 660 Bilder nach einer Sekunde Einlaufen. Ziel: 16,7 ms (60 Bilder je Sekunde).

| Szene | Mittel | Median | schlechtestes 1 % | davon Spiel und Bildaufbau (Mittel / 1 %) |
|---|---|---|---|---|
| eine Ansicht, Ebene 5, Kampf | 12,7 ms | 12,0 ms | 24,5 ms | 2,7 / 7,5 ms |
| geteiltes Bild, Ebene 8, Kampf auf beiden Seiten | 14,5 ms | 13,8 ms | 26,7 ms | 3,7 / 9,8 ms |

- **Beide erreichen das Ziel im Mittel, das schlechteste Hundertstel nicht.** Drei weitere Läufe: 12,4 bis 12,9 und 14,4 bis 15,5 ms. Die Grundlast des Rechners lag zwischen den Läufen bei 0 bis 39 %. Unter voller Last (andere Bau- und Testläufe) kann es deutlich langsamer sein.
- **Am meisten brachte der Schnee:** Der Shader fragte je Bildpunkt neun Zellen je Schicht ab, zwei genügen. Gegen den Bau davor gemessen, dreimal abwechselnd: rund 20 auf 13 ms und 23 auf 15 ms. Die Bilder sind bis auf wenige Hundert Bildpunkte im geteilten Bild gleich.
- **Im Prozessor am teuersten sind die stehenden Bilder und Wirkungen** (Figuren, Möbel, Leuchtebenen, Ansagen): Ohne sie fiel das Zeichnen der Welt im geteilten Bild von rund 12 auf 5 bis 6 ms. Grund sind die vielen Wechsel von Material und Bildfläche.
- Darum liegen alle Bilder samt Leuchtebenen jetzt auf einer großen Fläche. Das spart rund ein Fünftel der Wechsel (229 auf 179); ein Zeitgewinn war im Rauschen der Last nicht nachweisbar. Der nächste Schritt wäre, Leuchtebene und Bild in einem Zug zu zeichnen.
- Das Wegenetz (`NavCache`) entsteht beim Laden der Ebene (`GameSession.Prepare`, 0,1 bis 0,3 s) statt beim ersten längeren Weg. Einzelne Ausreißer im Anteil von Spiel und Bildaufbau gab es unter Last weiter (einmal 62 ms im schlechtesten 1 %); ihre Ursache ist nicht geklärt.
- Ladezeit vom Programmstart bis zum fertigen Aufbau: meist 3 bis 5,5 s, zweimal 15 und 27 s (vermutlich kalter Dateispeicher oder Last). Sie steht als `LADEZEIT` in jedem Protokoll.
- **Mit Dächern, neuem Licht und Wetter (31.12. abends, je zwei Läufe im Wechsel, sonst ruhiger Rechner):** eine Ansicht hoch 20,1 / 22,9, mittel 18,9 / 21,0, niedrig 17,1 / 21,1 ms; geteilt hoch 25,8 / 28,8, mittel 28,3 / 30,3, niedrig 27,9 / 27,9 ms. Schlechtestes 1 %: 36 bis 133 ms. Auch der Bau von mittags war abends langsamer (12,7 statt rund 20 ms); warum, ist offen.
- **Die Grafikstufe (`options/detail.json`, `renderScale`) hilft hier kaum,** weil der Prozessor bremst, nicht die Grafikkarte. Auf dem Laptop der Brüder ist das Ziel 30 Bilder je Sekunde (W-52); das ist die Vorgabe in `options/frame_rate.json` (Wert = Rechenschritte je Bild).
- **Was die Messung nicht beweist:** Sie wartet nach jedem Bild auf die Grafikkarte (im Spiel arbeiten beide nebeneinander) und zeichnet die Oberfläche über ein Zwischenbild; beides macht sie eher zu schlecht. Dafür fehlen Fenster, Ton, Gamepads und die Ausgabe auf dem Bildschirm. Ob es sich flüssig anfühlt, zeigt nur das Spiel im Fenster.

## VSync (L-01)
In der Python-Fassung hielt VSync das Spiel auf 24 Bildern je Sekunde. Das lag vermutlich an OpenGL im Fenster und muss für Unity (Direct3D) nicht gelten. Ohne VSync kann das Bild waagrecht reißen. Bis zur Messung bleibt es aus und die Bildrate auf 60 begrenzt. Vergleich: `SPIELEN.bat -vsync`. Läuft das auf dem Bildschirm der Brüder gleichmäßig, darf VSync an; die Stelle ist `DisplaySettings`.
