# NEON FROST in Unity - Einstieg für Agenten

Harte Grenze 100 Zeilen. Diese Datei gilt für alles unter `unity/`. Für das ganze Projekt gilt zusätzlich `../AGENTS.md` (Wünsche der Brüder, Privatsphäre, Sitzungsprotokoll); bei Widerspruch gewinnt die strengere Regel.

NEON FROST ist ein Top-Down-Koop-Spiel für genau zwei Spieler an einem PC. Dieser Ordner ist das Unity-Remake: Die Spielregeln sind reines C# ohne Unity, Inhalte sind JSON-Dateien, Unity zeichnet nur.

## Die drei Sätze, die immer gelten
1. **Erst prüfen, dann berichten.** `PRUEFEN.bat` muss ohne `FEHLER` enden, bevor du "fertig" sagst.
2. **Erst suchen, dann bauen.** Für fast alles gibt es ein Rezept in `rezepte/`. Folge ihm Schritt für Schritt.
3. **Im Zweifel die kleinere Änderung.** Eine Zahl ändern ist besser als ein neues System.

## Prüfen
**Zwischendurch das Schnelle** (Sekunden; `T` steht für `dotnet run --project dotnet/Tools --`):
| Geändert | Befehl |
|---|---|
| Code oder Doku | `T rules` (Regeln A1 bis A16) |
| Code | `dotnet test dotnet/Core.Tests --filter HitEffectTests` (Name der Testklasse) |
| Inhalt | `T explain weapon smg` (lädt alles, meldet Fehler dieser Datei, nennt Folgen und Kaufweg) |
| Karte | `T levels e03_v01`, dann `T bot --karte e03_v01` |
| Klang, Musik | `T sounds`, `T music` |
| Bild ohne Unity | `T preview --ebene 3 --karte e03_v01 --out <datei>.png`, Datei außerhalb des Projekts, danach selbst ansehen |
| Balance | `T calm` (Ruhe im Kampf), `T speed` (Rechenzeit je Schritt), `T ttk` (Zeit bis zum Sieg je Waffe), `T campaign` (ganze Läufe) |
| Felder im Code | `T fields` schreibt `docs/felder.md` neu |
| etwas Neues | `T new weapon ice_rifle`, `T new level e02_v06 e02_v01`, `T new block hit_effect Poison` |

**Am Ende immer `PRUEFEN.bat`** (Git Bash: `bash pruefen.sh`): alles davon samt Tests und Bot auf Ebene 1, zwei bis fünf Minuten, auf einem beschäftigten Rechner zehn und mehr. Im Hintergrund starten, auf die letzte Zeile warten, solange nichts ändern und keine zweite starten. `PRUEFEN.bat voll`: der Bot spielt alle Ebenen. Unity baut nur `BAUEN.bat`. Die letzte Zeile ist eine von dreien:
- `ALLES GUT`
- `TEILWEISE GEPRÜFT: ...` - ohne Fehler, aber der genannte Teil wurde nicht geprüft. Sag das im Bericht.
- `FEHLER (n) - zuerst: ...` - lies die erste Meldung. Jede nennt Datei, Grund und was zu tun ist.

`ZEITLIMIT` heißt: Der Rechner war zu langsam, nichts ist kaputt. Setze `NF_ZEITLIMIT_MINUTEN=60` (Vorgabe 20 Minuten je Schritt) und starte neu.
Eine Regel abschalten, einen Test löschen oder eine Grenze hochsetzen, damit es grün wird, ist verboten. Wenn du nicht weiterkommst: aufhören und dem Menschen die Meldung zeigen.

## Wo was liegt
| Ich will ... | Ort |
|---|---|
| eine Zahl ändern (Schaden, Leben, Tempo, Preis) | `Content/<art>/<kennung>.json` oder `Content/tuning/<thema>.json` |
| einen Text ändern | beim Gegenstand (`description`) oder `Content/texts/` |
| wissen, welche Felder es gibt | `docs/felder.md` (erzeugt, nie von Hand ändern) |
| eine Waffe, einen Gegner, ein Item, einen Mod, eine Option, eine Karte anlegen | `rezepte/` |
| `FEHLER` beheben | `rezepte/fehler-beheben.md` |
| ein neues Verhalten programmieren (Baustein) | `rezepte/baustein.md`; hält es an (Gift, Markierung), zuerst `rezepte/zustand.md` |
| verstehen, wie alles zusammenhängt | `docs/ARCHITEKTUR.md` |
| wissen, was gebaut, geprüft, gespielt ist | `STAND.md`, `docs/systeme.md` |
| wissen, wie die Python-Vorlage etwas gemacht hat | `docs/vorlage/` |
| sehen, wo wir absichtlich abweichen | `ABWEICHUNGEN.md` |

Code: `Assets/NeonFrost/Core` (Spielregeln), `Presentation` (was man sieht und hört, ohne Unity), `Host` (Unity). Tests und Werkzeuge: `dotnet/`.

## Regeln (die Nummer steht in der Fehlermeldung)
- **A1** Abhängigkeiten nur nach unten: Core kennt niemanden, Presentation kennt Core, Host kennt beide.
- **A2** Datei höchstens 400 Zeilen, Zeile höchstens 140 Zeichen. Zu groß? In zwei Dateien mit klarem Namen zerlegen. Kein `partial`, kein `#region`.
- **A3** Spielzustand (`Core/Model`) hat keine öffentlichen Setter. Presentation und Host lesen nur.
- **A4** Keine veränderlichen `static`-Felder.
- **A5** Leben und Schild ändert nur `DamageService`/`HealService`. Positionen ändert nur `MotionService`.
- **A6** Im Kern verboten: `DateTime`, `System.Random`, `Guid`, `Stopwatch`, Dateien, Threads, `Console`, `catch`. Zufall kommt aus den Strömen des `FloorContext` (`c.Combat` ...), nie aus `new Rng`.
- **A7** Balance-Zahlen stehen in JSON, nicht im Code. Auch als `const` nicht: Namen auf Sekunden, Chance, Reichweite oder Tempo meldet die Prüfung (`A7-WERT`).
- **A8** `catch` nur in den dafür benannten Dateien und nie leer. Fehler sind laut.
- **A9** Ein Baustein je Datei, eingetragen in der Registry seiner Familie, ohne veränderlichen Zustand.
- **A10** Bausteine kennen einander nicht.
- **A11** Kein `foreach` über `Dictionary` oder `HashSet` im Kern (außer `Content/`).
- **A12** Im Host: genau ein `Update()`, kein `GameObject.Find`, kein `SendMessage`, kein `Time.timeScale`, keine Spielregel.
- **A13** Ein neues System (Datei in `Core/Systems`, läuft in jedem Schritt) braucht eine Wunsch-Nummer der Brüder. Erst fragen. Inhalte, Bausteine und Zustände sind keine Systeme: Dafür genügt der Auftrag.
- **A14** Jeder Inhalt lädt fehlerfrei, jeder Verweis zeigt auf Vorhandenes.
- **A15** Keine Klarnamen, keine Benutzerpfade, keine E-Mail-Adressen. Die Helden heißen Kai (`big`) und Milo (`small`).
- **A16** Keine Rundennamen, Paketnamen und Besitzer im Code. Der Verlauf steht in Git.

Sprache: höchstens C# 9. Verboten: `record`, `init`, `namespace X;`, `global using`, `required`, `System.Text.Json`, im Spielcode `System.Linq`. Bezeichner englisch; Kommentare, Dokumentation und Spieltexte deutsch.

## Was das Spiel sein soll (aus `../docs/gedaechtnis/WUENSCHE.md`)
- **Ruhig und lesbar (W-10).** Schwerer wird es über Leben, Panzerung, Stellung und Entscheidungen, nie über Tempo, Kugelhagel oder Gleichzeitigkeit. Die Grenzen stehen in `Content/tuning/calm.json` und werden geprüft. Im Zweifel gewinnt die ruhigere Variante.
- **Jeder Text ist ein Versprechen (W-19).** Zahlen in Beschreibungen sind Platzhalter (`{damage}`), nie getippte Ziffern.
- **Zu starke Waffen entschärfen, nie langweilig machen (W-12).**
- **Was den Brüdern gefallen hat, bleibt (W-36):** nähere Kamera, Ansagen vor Angriffen, langsame Gegnerkugeln, Deckung, ruhiger Splitscreen, automatisches Nachladen.
- **Balance folgt echten Partien (W-20),** nicht Bot-Zahlen.

## So arbeitest du
1. Lies `STAND.md`. Starte `PRUEFEN.bat`: Der Ausgangszustand muss ohne Fehler sein (ein Zeitlimit zählt nicht als Fehler). Wenn nicht, zuerst das melden. Warte das Ende ab, bevor du etwas änderst.
2. Sag vor dem Bauen in höchstens fünf Sätzen, was du vorhast und was dadurch komplizierter wird. Fehlt eine Angabe und niemand antwortet: Nimm die kleinste sinnvolle Annahme, baue und nenne sie im Bericht. Aufhören musst du nur, wenn eine Regel es verlangt.
3. Suche das Rezept. Gibt es keines, lies den passenden Abschnitt in `docs/ARCHITEKTUR.md`.
4. Ändere wenig. Schreibe zu jeder neuen Regel einen Test, der ohne deine Änderung scheitert.
5. `PRUEFEN.bat`. Dann `STAND.md` nachziehen (eine Zeile genügt). Ist etwas neu oder anders als in der Vorlage, dazu eine Zeile in `ABWEICHUNGEN.md`.
6. Berichte in vier Punkten: was drin ist, was geprüft ist (und wie), was nicht geprüft ist, was der Mensch jetzt fünf Minuten ausprobieren soll (höchstens drei Dinge).

Bei "mach es besser" oder "noch mehr": drei kleine Vorschläge zur Wahl anbieten, nicht alles bauen.

## Nie
- Nie Unity-Dateien von Hand schreiben oder ändern: `.meta`, `.unity`, `.prefab`, `.asset`, `ProjectSettings/`. Die erzeugt Unity.
- Nie Spielregeln in `Host/` oder `Presentation/`. Nie UnityEngine in `Core/` oder `Presentation/`.
- Nie eine zweite Quelle für dieselbe Zahl anlegen und nie einen Ersatzwert einbauen, der einen Fehler versteckt.
- Nie mehrere Dinge in einem Schritt: ein Auftrag, eine Änderung, eine Prüfung.
- Nie committen oder pushen, wenn der Mensch nicht ausdrücklich darum bittet.
- Nie "fertig" sagen, bevor ein Bruder es gespielt hat. Davor heißt es: gebaut, geprüft, in Unity gesehen.

## Vier Stufen von fertig
gebaut (Prüfbefehl ohne Fehler) → geprüft (eigener Test) → in Unity gesehen → **gespielt** (ein Bruder, mit Datum in `docs/systeme.md`).
