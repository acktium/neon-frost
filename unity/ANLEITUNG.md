# Anleitung für die Brüder

Diese Seite ist für euch, nicht für den Agenten. Sie erklärt, wie ihr mit einem KI-Agenten am Unity-Spiel weiterbaut, ohne dass es wieder unübersichtlich wird. Programmieren müsst ihr dafür nicht können.

## Das Wichtigste in einer Minute
- Das Spiel besteht aus drei Teilen: **Inhalte** (Waffen, Gegner, Texte als einfache Textdateien im Ordner `Content`), **Spielregeln** (Programmcode) und **Unity** (zeichnet und spielt Ton).
- Die meisten Wünsche ("Schrotflinte stärker", "neuer Gegner", "Text ändern") betreffen nur die Inhalte. Das ist ungefährlich und schnell.
- Es gibt **einen** Prüfbefehl: Doppelklick auf `PRUEFEN.bat`. Die letzte Zeile sagt, ob alles in Ordnung ist.
- Der Agent hat feste Regeln (`AGENTS.md`). Er liest sie von selbst, wenn ihr den Ordner `unity` mit ihm öffnet.

## Einmal einrichten
1. **.NET SDK** installieren (Version 7 oder neuer, kostenlos von Microsoft). Damit läuft `PRUEFEN.bat`.
2. **Unity Hub** installieren, mit einem Unity-Konto anmelden und die kostenlose Personal-Lizenz aktivieren. Im Hub den Editor **6000.7 LTS** installieren.
3. Im Hub "Add" wählen und den Ordner `unity` dieses Projekts öffnen. Beim ersten Öffnen richtet Unity alles ein; das dauert einige Minuten.

## Der übliche Weg in vier Schritten
1. **Öffnen:** Startet euren Agenten im Ordner `unity`. Das Spiel selbst braucht dafür nicht offen zu sein.
2. **Sagen, was ihr wollt:** ein Wunsch je Auftrag, mit einer der Vorlagen unten.
3. **Prüfen:** Der Agent startet `PRUEFEN.bat` selbst und nennt euch die letzte Zeile. Ihr könnt es jederzeit nachprüfen.
4. **Bauen und spielen:** Doppelklick auf `BAUEN.bat` (einige Minuten, beim ersten Mal rund eine Stunde). Endet es mit `BAU BESTANDEN`, startet `SPIELEN.bat` die neue Fassung. Habt ihr nur Inhalte geändert, genügt zum Ausprobieren `AUSPROBIEREN.bat` ohne Bau.

**Ehrlich gesagt:** Bis zum 31.12.2026 hat kein Mensch dieses Spiel gespielt. Rechenprüfungen, ein Bot und Standbilder sagen, dass es läuft, nicht dass es Spaß macht. Ob Schwierigkeit, Ton und Gamepad stimmen, erfahrt ihr als Erste. Was offen ist, steht in `STAND.md`.

## Prüfen
`PRUEFEN.bat` doppelklicken. Am Ende steht eine von drei Zeilen:

| Zeile | Bedeutung |
|---|---|
| `ALLES GUT` | Alles geprüft, auch der Unity-Teil. |
| `TEILWEISE GEPRÜFT ...` | Die Spielregeln stimmen. Bild, Ton und Steuerung wurden nicht geprüft (Unity fehlt oder ist gerade offen). |
| `FEHLER (3) ...` | Etwas ist kaputt. Darüber steht, in welcher Datei und was zu tun ist. |

Die Prüfung dauert ein paar Minuten, auf einem beschäftigten Rechner auch länger. Steht in der letzten Zeile `ZEITLIMIT`, ist nichts kaputt: Schließt andere Programme und startet sie noch einmal.

Bei `FEHLER`: Kopiert die Meldung und gebt sie dem Agenten. Jede Meldung endet mit einem Satz, den ihr ihm wörtlich sagen könnt.

## Dem Agenten etwas auftragen
Kleine, klare Aufträge führen zu guten Ergebnissen. Diese vier Vorlagen reichen fast immer.

**Etwas Neues**
```
Ich möchte: ...
Das merkt man im Spiel daran, dass: ...
Es soll sich anfühlen wie: ...
Nicht ändern: ...
Nenne mir vor dem Bauen in 5 Sätzen deinen Plan und was dadurch komplizierter wird.
```

**Ein Fehler**
```
Was passiert: ...
Was sollte passieren: ...
Ebene, Held, Waffe: ...
Baue zuerst einen Test, der den Fehler zeigt. Behebe ihn dann.
```

**Balance**
```
Zu schwer / zu leicht war: ...   (Ebene, Gegner, Waffe)
Ändere höchstens zwei Zahlen und nenne mir alt -> neu.
```

**Aufräumen** (etwa jede fünfte Aufgabe)
```
Kein neues Feature. Das Verhalten bleibt gleich. Mache den Code kleiner und klarer.
Zeige mir vorher, was du zusammenlegen willst.
```

**Damit nichts geraten werden muss**, beantwortet im Auftrag, was dazu passt. Was fehlt, entscheidet der Agent selbst und nennt es im Bericht.
- Neue Waffe: Wo bekommt man sie (Beute, Waffenhändler, Startwaffe)? Was kann sie schlecht?
- Neuer Gegner: In welchen Karten der Ebene, in einer oder in allen? Je Lauf kommt nur eine der fünf Karten dran.
- Neue Wirkung: Gilt sie auch für Bosse? Was passiert beim zweiten Treffer?
- Neue Karte: Kopie einer vorhandenen zum Umbauen oder ganz neuer Grundriss? Wie viele Gegner? Lasst euch ein Vorschaubild zeigen.

Der Agent antwortet am Ende immer mit vier Punkten: was drin ist, was geprüft ist, was nicht geprüft ist, und was ihr jetzt fünf Minuten ausprobieren sollt.

## Woran ihr merkt, dass etwas schiefläuft
- Der Agent sagt "fertig", aber `PRUEFEN.bat` zeigt `FEHLER`. Dann ist es nicht fertig.
- Der Agent hört auf, ohne etwas gebaut zu haben. Fragt, welche Regel ihn hindert. Nennt er keine, sagt: "Triff eine sinnvolle Annahme und baue es."
- Der Agent will eine Regel abschalten, einen Test löschen oder eine Grenze hochsetzen. Sagt nein und fragt, was das eigentliche Problem ist.
- Ein Auftrag ändert mehr als etwa zehn Dateien. Bittet ihn, in kleinere Schritte zu teilen.
- Der Agent baut etwas, das ihr nicht bestellt habt. Sagt: "Nimm das zurück, ich wollte nur ..."
- Ihr sagt "mach es besser" und bekommt zwanzig neue Systeme. Besser: einen konkreten Wunsch nennen. Jedes neue System muss erst gespielt sein, bevor das nächste kommt.

## Ausprobieren und spielen
- `AUSPROBIEREN.bat` startet das Spiel mit den aktuellen Inhalten, zum schnellen Testen einer Änderung.
- `SPIELEN.bat` startet den letzten Stand, der alle Prüfungen bestanden hat. Für Spielabende immer diesen nehmen.
- Gebaut und gespielt wird nie gleichzeitig im selben Ordner.
- Nach einem Spielabend: Das Spiel schreibt mit, was geschah (Waffen, Treffer, Aufträge, Angebote am Feuer, wo ihr umgefallen seid), nichts Persönliches. Die Dateien heißen `protokoll_1.txt` bis `protokoll_20.txt`; gebt dem Agenten die neueste. Ihr findet sie, wenn ihr das hier in die Adresszeile des Explorers kopiert: `%USERPROFILE%\AppData\LocalLow\NeonFrost\NEON FROST`. Dort liegen auch Spielstand (`lauf.txt`) und Statistik (`profil.txt`).
- Beim Ausprobieren mit `AUSPROBIEREN.bat` heißen dieselben Dateien `probe_…`; eure echte Partie bleibt unberührt.

## Zurückgehen
Geht nur, wenn ein Zwischenstand in Git liegt. Der erste ist vom 31.12.2026 (Zweig `unity-remake`). Vor größeren Änderungen: "Lege einen Zwischenstand an (Commit)." Geht etwas schief: "Geh zurück auf den letzten Zwischenstand." Verloren geht nur, was nach dem letzten Zwischenstand kam.

## Was nie ins Projekt gehört
Eure echten Namen, E-Mail-Adressen, Pfade mit eurem Benutzernamen, Mitschnitte von Spielabenden. Das Repository ist öffentlich. Die Helden heißen Kai und Milo.

## Wenn ihr mehr wissen wollt
- `STAND.md`: was es gibt und was als Nächstes ansteht.
- `rezepte/`: Schritt-für-Schritt-Anleitungen, die auch der Agent benutzt.
- `docs/felder.md`: alle Zahlen und Einstellungen, die es je Waffe, Gegner usw. gibt.
- `docs/ARCHITEKTUR.md`: der Bauplan.
