using NeonFrost.Core.Content;

namespace NeonFrost.Core.Defs.Tuning
{
    /// <summary>
    /// Hält die Werte der Funktionen, zwischen denen ein Bruder am Terminal wählt. Datei: tuning/terminal.json. Credits stehen in
    /// props/terminal.json, das Abschalten der Sensoren in tuning/economy.json.
    /// </summary>
    public sealed class TerminalTuning
    {
        internal TerminalTuning(FieldReader r)
        {
            DoorRadiusPx = r.Float("doorRadiusPx", 0f, 5000f, "so weit öffnet das Terminal verriegelte Türen");
            TurretRadiusPx = r.Float("turretRadiusPx", 0f, 5000f, "so weit übernimmt das Terminal Geschütze");
            TurretSeconds = r.Float("turretSeconds", 0f, 300f, "so lange schießen übernommene Geschütze für die Brüder");
            TurretRestSeconds = r.Float("turretRestSeconds", 0f, 60f, "so lange ruhen sie danach");
            DecoySeconds = r.Float("decoySeconds", 0f, 300f, "so lange sucht die Polizei eng um das falsche Signal, danach breiter");
        }

        public float DoorRadiusPx { get; }
        public float TurretRadiusPx { get; }
        public float TurretSeconds { get; }
        public float TurretRestSeconds { get; }
        public float DecoySeconds { get; }
    }
}
