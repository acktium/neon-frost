---
name: sitzung-abschliessen
description: Schließt eine Arbeitssitzung an NEON FROST ab - STAND.md neu schreiben, Journal-Eintrag anhängen, Wünsche, Entscheidungen und Lektionen nachtragen, Code-Karte erzeugen, Schnelltest und Doku-Test laufen lassen, Uncommittetes nennen. Verwenden am Ende jeder Sitzung, nach einem Meilenstein, vor einem manuellen /compact und wenn die Brüder "Sitzung abschließen", "Stand sichern" oder "wir hören auf" sagen.
---

# Sitzung abschließen

Ziel: Die nächste Sitzung (neuer Chat, anderer Agent, der zweite Bruder an seinem Rechner) arbeitet ohne diesen Chat weiter. Regeln, Kennungen und das Kürzel `PY` (Python des Projekts) erklärt `AGENTS.md`.

Ins Gedächtnis schreibt nur der Koordinator der Sitzung, kein Subagent. Nichts Privates festhalten (W-28, W-29).

1. **Sammeln.** Was wurde in dieser Sitzung getan, entschieden, gelernt, gewünscht? Chat durchgehen; in einem Git-Repository zusätzlich `git status --short` und `git diff --stat` lesen. Was schon während der Arbeit eingetragen wurde, nicht noch einmal eintragen.
2. **Wünsche.** Hat ein Bruder etwas Dauerhaftes geäußert, steht es wörtlich mit Datum, Anlass und der nächsten freien W-Kennung in `docs/gedaechtnis/WUENSCHE.md`. Nur was die tägliche Arbeit betrifft, kommt zusätzlich als Einzeiler nach `AGENTS.md` (höchstens 150 Zeilen; diesen Diff lesen die Brüder gegen).
3. **Entscheidungen.** Je Entscheidung eine neue Datei `docs/gedaechtnis/entscheidungen/NNNN-titel.md` mit der nächsten freien Nummer, aufgebaut wie die vorhandenen (Status, Datum, Kontext, Optionen, Entscheidung mit Grund, Folgen). Angenommene Dateien werden nicht umgeschrieben; wird eine abgelöst, ändert sich nur ihre Statuszeile zu `abgelöst durch NNNN`.
4. **Lektionen.** Jeder neue Fallstrick kommt mit Symptom, Ursache, Abhilfe und Prüfvermerk nach `docs/gedaechtnis/LEKTIONEN.md`, mit der nächsten freien L-Nummer im passenden Abschnitt. Geänderte Abläufe und Stellschrauben in ihrer Datei nachziehen (Wegweiser in `AGENTS.md`). Widerspricht ein alter Eintrag dem Code, wird der Eintrag korrigiert: Code gewinnt.
5. **STAND.md überschreiben**, nicht fortschreiben: `docs/gedaechtnis/STAND.md`, höchstens 60 Zeilen, Kopfzeile `Stand: JJJJ-MM-TT`. Inhalt: Zustand des Spiels und des Ordners; was geprüft ist und wie; was nicht geprüft ist; offene Probleme; nächste Schritte nach Vorrang; offene Fragen an die Brüder. Erledigtes fliegt raus. Läuft ein größeres Vorhaben, die Kästchen seines Plans unter `docs/gedaechtnis/plaene/` nachziehen.
6. **Journal.** In der Datei des laufenden Monats, `docs/gedaechtnis/journal/JJJJ-MM.md`, unten einen Eintrag anhängen: 5 bis 10 Zeilen nach der Vorlage im Dateikopf (getan, gelernt, offen). Frühere Einträge nie ändern.
7. **Code-Karte.** `PY tools_codekarte.py` ausführen; das erzeugt auch den Index der Entscheidungen.
8. **Tests.**
   - Wurde Code geändert und spielt gerade niemand (W-25): `PY -m py_compile` mit den geänderten Dateien, dann `PY tools_sim.py --quick`. Erfolg: letzte Zeile `SIM OK` und keine Zeile mit `failed`, `missing`, ` off` oder `unavailable`.
   - Immer: `PY tools_gedaechtnis_test.py`. Erfolg: letzte Zeile beginnt mit `GEDAECHTNIS OK`. Jeden FEHLER beheben, Warnungen ansehen.
   - Was fehlschlägt und sich jetzt nicht beheben lässt, steht danach in STAND.md unter den offenen Problemen. Ein ausgelassener Test wird dort ebenfalls genannt.
9. **Commit.**
   - Haben die Brüder in dieser Sitzung um Commits gebeten: Code und Gedächtnis zusammen in einem Commit mit beschreibender Nachricht. Vorher `git status --short` lesen und gezielt hinzufügen; nichts erzwingen, was `.gitignore` ausschließt. Kein Push ohne ausdrückliche Bitte.
   - Sonst nicht committen, sondern auflisten, was uncommittet ist (`git status --short`), und es im Bericht sagen.
   - Gibt es kein Git-Repository: keines anlegen, im Bericht erwähnen.
10. **Kurzbericht an die Brüder**, auf Deutsch, wenige Zeilen: was drin ist, was nicht, neue Tasten und Optionen; was geprüft wurde (und wie) und was nicht; was uncommittet ist; was als Nächstes ansteht.
