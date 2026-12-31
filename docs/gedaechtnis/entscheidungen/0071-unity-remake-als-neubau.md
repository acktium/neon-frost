# E-0071: Das Unity-Remake ist ein Neubau im Ordner `unity/`, keine Übersetzung

Status: angenommen

Datum: 2026-12-30

## Kontext
Die Brüder wollen das Spiel in Unity (W-48). Ein Bruder hat die Python-Fassung mit seinem KI-Agenten in fünf Tagen von rund 20.000 auf 65.600 Zeilen erweitert ("Polishing 15"). Sie läuft (`SIM OK`, Menüs `ALL OK`), ist aber kaum noch änderbar: `game.py` 12.530 Zeilen, eine Klasse mit 172 Methoden, 422 abgefangene Fehler, 141 nachträglich überschriebene Zahlen, ein Ladenpreis aus 55 Faktoren. Ein erster Unity-Versuch (Zweig `unity-port`) baut wieder alles in wenige Riesendateien.

## Optionen
Python-Code Zeile für Zeile nach C# übertragen · den Unity-Versuch weiterführen · Neubau mit der Python-Fassung als Vorlage für Regeln, Zahlen, Bilder und Klänge.

## Entscheidung
Neubau im Ordner `unity/` desselben Repositorys, auf dem Zweig `unity-remake`. Die Vorlage liefert Spielregeln, Endwerte, Texte, Bilder und Klänge (einmaliger Export); der Aufbau entsteht neu. Was übernommen wird, steht als Triage in `unity/docs/vorlage/`. Die Python-Fassung bleibt unverändert spielbar. Für das Remake gelten W-03, E-0005 (Python) und E-0006 (keine Bilddateien) nicht; für die Python-Fassung gelten sie weiter.

## Folgen
Die Ablösung von W-03, E-0005 und E-0006 für das Remake ist von den Brüdern ausgesprochen (Auftrag vom 30.12.), aber nicht einzeln bestätigt: als Frage in STAND.md. Die Vorlage "Polishing 15" liegt nicht im Repository (sie enthält Klarnamen); das Remake hängt deshalb nur von den exportierten Daten und der Spezifikation ab. Plan: `plaene/unity-remake.md`.
