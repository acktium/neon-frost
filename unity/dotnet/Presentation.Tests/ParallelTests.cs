using NUnit.Framework;

// Testklassen laufen nebeneinander; sonst dauerte die Prüfung mehrere Minuten länger. Darum gilt für jeden Test: kein
// gemeinsamer veränderlicher Zustand, keine Umgebungsvariablen setzen, nichts in feste Dateien schreiben.
[assembly: Parallelizable(ParallelScope.Fixtures)]

// Mehr Läufer bringen nichts: Der Kern-Testlauf brauchte mit 8 etwa 1 bis 2, mit 20 über 2 Minuten.
[assembly: LevelOfParallelism(8)]
