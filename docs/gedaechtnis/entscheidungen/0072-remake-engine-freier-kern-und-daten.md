# E-0072: Im Remake liegen die Spielregeln in engine-freiem C#, Inhalte in geprüften JSON-Dateien

Status: angenommen

Datum: 2026-12-30

## Kontext
Das Remake soll hohen Qualitätsansprüchen genügen und von schwächeren Agenten sowie einem Bruder ohne Programmiererfahrung weitergebaut werden können (W-49). Agenten können Unity hier nicht zuverlässig starten; die Personal-Lizenz braucht einen Menschen. Drei Entwürfe wurden unabhängig erstellt und von drei Gutachtern bewertet.

## Optionen
Übliches Unity-Projekt mit MonoBehaviours, Prefabs und ScriptableObjects · engine-freier Kern mit eigenem Zeichenweg (Netze, eigene Shader) · engine-freier Kern, engine-freie Darstellungsschicht, dünner Unity-Host mit Standardmitteln.

## Entscheidung
Die dritte Option, im Einzelnen in `unity/docs/ARCHITEKTUR.md`:
- Kern (`Core`) ohne UnityEngine, deterministisch mit festem 60-Hz-Schritt, mit `dotnet test` prüfbar. Zustand ist von außen nur lesbar; Schaden, Bewegung und Angriffsfreigabe laufen je über genau einen Dienst.
- Darstellung (`Presentation`) ebenfalls engine-frei: Bildplan, Splitscreen, HUD, Menüs, Ton-Plan. Unity (`Host`) zeichnet mit SpriteRenderer, URP-2D-Licht und uGUI aus Code; keine Prefabs, kein Szenen-YAML von Hand.
- Inhalte liegen als JSON unter `unity/Content/`, eine Datei je Ding, Kennung = Dateiname. Jedes Feld hat Grenzen; Fehler erscheinen auf Deutsch mit Lösungsweg. Verhalten sind Bausteine: eine Datei je Baustein, eine Zeile in einer Registry.
- Ein Prüfbefehl (`PRUEFEN.bat`) mit nummerierten Regeln. Ohne Unity meldet er nie "ALLES GUT", sondern "TEILWEISE GEPRÜFT".

## Folgen
Eine Waffe mit bekanntem Verhalten braucht keine Zeile C#. Bild, Ton und Eingabegeräte bleiben ungeprüft, bis Unity mit Lizenz läuft. Verworfen wurden: eigener Netz- und Shader-Zeichenweg (ohne Editor nicht prüfbar), eine JSON-Datei je Kategorie (Konflikte, Riesendateien), `record`/`init` (in Unity nicht ohne Zusatz), bitgleiche Ergebnisse zwischen .NET und Unity.
