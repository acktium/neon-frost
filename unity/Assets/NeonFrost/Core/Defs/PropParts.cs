using System.Collections.Generic;
using NeonFrost.Core.Content;

namespace NeonFrost.Core.Defs
{
    /// <summary>Hält das Rechteck, an dem Figuren und Kugeln hängen bleiben, relativ zum Fußpunkt des Props.</summary>
    public sealed class PropBodyDef
    {
        internal PropBodyDef(FieldReader r)
        {
            XPx = r.Float("xPx", -200f, 200f, "linke Kante");
            YPx = r.Float("yPx", -200f, 200f, "obere Kante");
            WidthPx = r.Float("widthPx", 1f, 400f, "Breite");
            HeightPx = r.Float("heightPx", 1f, 400f, "Tiefe");
        }

        public float XPx { get; }
        public float YPx { get; }
        public float WidthPx { get; }
        public float HeightPx { get; }
    }

    /// <summary>Beschreibt die Explosion eines zerstörten Props.</summary>
    public sealed class PropExplosionDef
    {
        internal PropExplosionDef(FieldReader r)
        {
            RadiusPx = r.Float("radiusPx", 10f, 300f, "Radius");
            Damage = r.Float("damage", 1f, 300f, "Explosivschaden");
        }

        public float RadiusPx { get; }
        public float Damage { get; }
    }

    /// <summary>Beschreibt das Licht eines Props.</summary>
    public sealed class PropLightDef
    {
        internal PropLightDef(FieldReader r)
        {
            XPx = r.Float("xPx", -200f, 200f, "Versatz nach rechts");
            YPx = r.Float("yPx", -200f, 200f, "Versatz nach unten");
            RadiusPx = r.Float("radiusPx", 10f, 1000f, "Radius");
            Intensity = r.Float("intensity", 0f, 3f, "Stärke");
            OpenIntensity = r.FloatOr("openIntensity", 0f, 3f, 0f, "Stärke, sobald der Aufzug offen ist");
            Colors = r.ColorList("colors", 1, 12, "Farbe je Variante; eine Farbe gilt für alle");
        }

        public float XPx { get; }
        public float YPx { get; }
        public float RadiusPx { get; }
        public float Intensity { get; }
        public float OpenIntensity { get; }
        public IReadOnlyList<ColorRgb> Colors { get; }
    }

    /// <summary>Beschreibt einen möglichen Fund bei Zerstörung.</summary>
    public sealed class PropLootDef
    {
        internal PropLootDef(FieldReader r)
        {
            Chance = r.Float("chance", 0f, 1f, "Anteil der Zerstörungen mit diesem Fund");
            Items = r.KeyList("items", ContentKinds.Pickups, 1, 20, "mögliche Funde, gleich wahrscheinlich");
            AmountMin = r.IntOr("amountMin", 1, 500, 1, "kleinste Menge");
            AmountMax = r.IntOr("amountMax", 1, 500, 1, "größte Menge");
            OnlyIfUnused = r.BoolOr("onlyIfUnused", false, "nur, wenn vorher niemand das Prop benutzt hat");
        }

        public float Chance { get; }
        public IReadOnlyList<string> Items { get; }
        public int AmountMin { get; }
        public int AmountMax { get; }
        public bool OnlyIfUnused { get; }
    }

    /// <summary>Hält die Werte eines Geschützes; feindliche Kugeln unterliegen den Ruhegrenzen.</summary>
    public sealed class TurretDef
    {
        internal TurretDef(FieldReader r)
        {
            RangePx = r.Float("rangePx", 50f, 1000f, "Reichweite mit Sichtlinie");
            TurnDegreesPerSecond = r.Float("turnDegreesPerSecond", 10f, 720f, "Drehtempo in Grad je Sekunde");
            LockArcDegrees = r.Float("lockArcDegrees", 1f, 90f, "Winkel, ab dem das Anvisieren beginnt");
            LockSeconds = r.Float("lockSeconds", 0.1f, 5f, "Anvisieren mit sichtbarer Ziellinie");
            CooldownSeconds = r.Float("cooldownSeconds", 0.1f, 5f, "Abstand der Schüsse");
            ProjectileSpeedPxPerSecond = r.Float("projectileSpeedPxPerSecond", 50f, 1000f, "Tempo feindlicher Kugeln");
            ProjectileRangePx = r.Float("projectileRangePx", 50f, 2000f, "Flugweite feindlicher Kugeln");
            Damage = r.Float("damage", 0.5f, 100f, "Schaden");
            DamagePerFloor = r.Float("damagePerFloor", 0f, 20f, "zusätzlicher Schaden je Ebene");
            HostileDamageFactor = r.Float("hostileDamageFactor", 0.1f, 5f, "Schadensfaktor gegen die Brüder");
            AimFreezeSeconds = r.Float("aimFreezeSeconds", 0f, 5f, "so lange vor dem Schuss steht die Ziellinie still");
            AllyCooldownSeconds = r.Float("allyCooldownSeconds", 0.1f, 5f, "Abstand der Schüsse für die Brüder");
            AllyProjectileSpeedPxPerSecond = r.Float("allyProjectileSpeedPxPerSecond", 50f, 1000f, "Tempo der Kugeln für die Brüder");
        }

        public float RangePx { get; }
        public float TurnDegreesPerSecond { get; }
        public float LockArcDegrees { get; }
        public float LockSeconds { get; }
        public float CooldownSeconds { get; }
        public float ProjectileSpeedPxPerSecond { get; }
        public float ProjectileRangePx { get; }
        public float Damage { get; }
        public float DamagePerFloor { get; }
        public float HostileDamageFactor { get; }

        /// <summary>Wer in dieser Zeit ausweicht, dem folgt die Ziellinie nicht mehr.</summary>
        public float AimFreezeSeconds { get; }

        public float AllyCooldownSeconds { get; }
        public float AllyProjectileSpeedPxPerSecond { get; }
    }

    /// <summary>Hält die Werte einer Überwachungskamera.</summary>
    public sealed class SecurityCameraDef
    {
        internal SecurityCameraDef(FieldReader r)
        {
            RangePx = r.Float("rangePx", 50f, 1000f, "Reichweite mit Sichtlinie");
            DetectSeconds = r.Float("detectSeconds", 0.1f, 10f, "Zeit bis zum Alarm");
            ForgetSeconds = r.Float("forgetSeconds", 0.1f, 20f, "Zeit, bis ein halber Verdacht vergessen ist");
        }

        public float RangePx { get; }
        public float DetectSeconds { get; }
        public float ForgetSeconds { get; }
    }
}
