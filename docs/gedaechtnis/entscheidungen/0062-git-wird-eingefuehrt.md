# E-0062: Git wird eingeführt und trägt die Chronik

Status: angenommen

Datum: 2026-12-25

## Kontext
Bis zum 25.12. gab es kein Repository; Versionen lagen als Ordnerkopien vor (E-0023). Die Brüder wollen Git (W-34), aber keine Cloud-Anbindung (W-33).

## Optionen
Für den Weg zum zweiten Bruder: Ordnerkopie · git bundle · Bare-Repo im Heimnetz. Ein gehosteter Dienst wäre ein externes Konto.

## Entscheidung
Git einführen (Wunsch der Brüder). Commit und Push nur auf ausdrückliche Bitte (W-29). Gedächtnisänderungen gehören in denselben Commit wie der Code.

## Folgen
Die Zeilenenden der Python-Dateien sind uneinheitlich; .gitattributes darf keine Umwandlung erzwingen, sonst entstehen Scheindiffs. Die .gitignore steht vor dem ersten Commit (nichts Privates in die Historie). Stand 2026-12-25 abends: Der Projektordner ist noch kein Repository. Offen: Weg zum Bruder; Verbleib der stabilen Kopien, von `_next/`, Trailer und Musik. Nachtrag 2026-12-25 abends: Das Repository ist eingerichtet; Tags und Weitergabe regelt E-0069.
