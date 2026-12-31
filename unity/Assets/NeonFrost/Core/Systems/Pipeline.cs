namespace NeonFrost.Core.Systems
{
    /// <summary>
    /// Ruft alle Systeme in der einen festen Reihenfolge. Hier und nur hier; Pipeline selbst berechnet nichts.
    /// Gegner stehen nach den Brüdern, Geschosse nach allen Figuren, Tod nach allem Schaden, Aufräumen zuletzt.
    /// </summary>
    internal static class Pipeline
    {
        public static void Step(FloorContext c)
        {
            CommandSystem.Step(c);
            HitStopSystem.Step(c);
            TimerSystem.Step(c);
            PlayerSystem.Step(c);
            WeaponSystem.Step(c);
            AbilitySystem.Step(c);
            InteractionSystem.Step(c);
            PerceptionSystem.Step(c);
            AlarmSystem.Step(c);
            EntranceSystem.Step(c);
            BrainSystem.Step(c);
            MovementSystem.Step(c);
            ProjectileSystem.Step(c);
            ZoneSystem.Step(c);
            DoorSystem.Step(c);
            DeathSystem.Step(c);
            ObjectiveSystem.Step(c);
            ReviveSystem.Step(c);
            ElevatorSystem.Step(c);
            WorldEventSystem.Step(c);
            WeatherSystem.Step(c);
            CleanupSystem.Step(c);
        }
    }
}
