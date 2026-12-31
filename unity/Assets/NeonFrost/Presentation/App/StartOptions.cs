namespace NeonFrost.Presentation.App
{
    /// <summary>
    /// Trägt, womit das Programm gestartet wird: aus der Befehlszeile des Hosts, aus Tests oder aus der Vorschau.
    /// Leere Felder heißen: Vorgabe des Spiels.
    /// </summary>
    public sealed class StartOptions
    {
        /// <summary>Startzahl des Zufalls. Der Host nimmt eine neue je Programmstart, Tests eine feste.</summary>
        public ulong Seed { get; set; } = 1UL;

        /// <summary>Erste Ebene, gezählt ab 1.</summary>
        public int StartFloor { get; set; } = 1;

        /// <summary>Erste Etage, gezählt ab 1; 0: die der bestimmten Karte, sonst die unterste.</summary>
        public int StartStage { get; set; }

        /// <summary>Bestimmte Karte, zum Beispiel "e03_v02"; leer: ausgelost.</summary>
        public string Level { get; set; } = "";

        /// <summary>Klasse von Kai; leer: Bruder spielt nicht mit.</summary>
        public string BigClass { get; set; } = "runner";

        /// <summary>Klasse von Milo; leer: Bruder spielt nicht mit.</summary>
        public string SmallClass { get; set; } = "ghost";

        /// <summary>Wer Tastatur und Maus hat: 0 Kai, 1 Milo. Der andere bekommt das erste Gamepad.</summary>
        public int KeyboardBrother { get; set; }

        /// <summary>Wahr: ohne Menüs direkt in die Partie, für Tests und Vorschau. Falsch: Es beginnt mit dem Titel.</summary>
        public bool SkipsMenus { get; set; }

        /// <summary>Fassung des Spiels für den Titel, zum Beispiel "0.4"; leer: wird nicht gezeigt.</summary>
        public string Version { get; set; } = "";

        /// <summary>Falsch bei Probeläufen: Sie zählen nicht in die Statistik über alle Läufe.</summary>
        public bool CountsInProfile { get; set; } = true;
    }
}
