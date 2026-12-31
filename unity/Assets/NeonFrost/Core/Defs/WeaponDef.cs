using System.Collections.Generic;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs.Blocks;

namespace NeonFrost.Core.Defs
{
    /// <summary>Unterscheidet Schuss- und Nahkampfwaffen.</summary>
    public enum WeaponKind
    {
        Gun,
        Melee
    }

    /// <summary>Beschreibt eine Waffe; wie sie trifft, sagt ihr Baustein Behavior.</summary>
    public sealed class WeaponDef : Def
    {
        public WeaponDef(DefReader reader) : base(reader.Id)
        {
            FieldReader r = reader.Fields;
            Name = r.Text("name", "Name im Spiel");
            Description = reader.Describe("description", "Beschreibung mit Platzhaltern");
            Kind = r.Enum<WeaponKind>("kind", "Schuss- oder Nahkampfwaffe");
            Tier = r.Int("tier", 0, 3, "Stufe der Beute; 0 hat man immer");
            DamageType = r.Enum<DamageType>("damageType", "Schadensart");
            Damage = r.Float("damage", 0f, 200f, "Schaden je Geschoss oder Schlag; 0 nur bei der Betäubungspistole");
            AttacksPerSecond = r.Float("attacksPerSecond", 0.3f, 40f, "wirkliche Schüsse oder Schläge je Sekunde");
            KnockbackPxPerSecond = r.Float("knockbackPxPerSecond", 0f, 1000f, "Rückstoß am Ziel");
            RecoilPxPerSecond = r.FloatOr("recoilPxPerSecond", 0f, 500f, 0f, "Rückstoß am Schützen beim Schuss");
            NoiseRadiusPx = r.Float("noiseRadiusPx", 0f, 1000f, "Hörweite");
            FeelsHeavy = r.BoolOr("feelsHeavy", false, "schwere Waffe: spürbarer Rückschlag und Wackeln");
            Color = r.Color("color", "Farbe von Geschoss und Leuchten");
            Icon = r.Key("icon", ContentKinds.Sprites, "Bild im HUD");
            HandSprite = r.KeyOr("handSprite", ContentKinds.Sprites, "", "Bild in der Hand");
            Sound = r.Key("sound", ContentKinds.Sounds, "Klang beim Angriff");
            ShopPriceCredits = r.IntOr("shopPriceCredits", 0, 1000, 0, "Grundpreis im Laden in Credits; 0 heißt unverkäuflich");
            Behavior = reader.Block("behavior", BlockFamily.Attack, "wie die Waffe trifft");
            OnHit = reader.Blocks("onHit", BlockFamily.HitEffect, 4, "zusätzliche Wirkung an getroffenen Figuren");
            OnImpact = reader.Blocks("onImpact", BlockFamily.HitEffect, 4, "Wirkung am Einschlagsort");
            if (Kind == WeaponKind.Gun)
            {
                MagazineSize = r.Int("magazineSize", 1, 300, "Schuss je Magazin");
                ReloadSeconds = r.Float("reloadSeconds", 0.1f, 6f, "Nachladezeit", "Die Waffe wäre im Kampf unbrauchbar.");
                HasEndlessAmmo = r.BoolOr("endlessAmmo", false, "die Reserve geht nie aus");
                MaxAmmo = HasEndlessAmmo ? 0 : r.Int("maxAmmo", 1, 1000, "Schuss einer neuen Waffe samt Magazin");
                EjectsCasings = r.BoolOr("ejectsCasings", false, "wirft Hülsen aus");
                ShotShake = r.FloatOr("shotShake", 0f, 20f, 0f,
                    "eigene Stärke des Kamerastoßes je Schuss; 0 heißt: die Stufe aus feedback.json");
            }

            UnawareDamageFactor = r.FloatOr("unawareDamageFactor", 1f, 5f, 1f,
                "Überraschungsfaktor dieser Waffe gegen Ahnungslose, wenn er höher ist als der allgemeine");
        }

        public string Name { get; }
        public string Description { get; }
        public WeaponKind Kind { get; }
        public int Tier { get; }
        public DamageType DamageType { get; }
        public float Damage { get; }
        public float AttacksPerSecond { get; }
        public float KnockbackPxPerSecond { get; }
        public float RecoilPxPerSecond { get; }
        public float NoiseRadiusPx { get; }
        public bool FeelsHeavy { get; }
        public ColorRgb Color { get; }
        public string Icon { get; }
        public string HandSprite { get; }
        public string Sound { get; }
        public int ShopPriceCredits { get; }
        public BlockSpec Behavior { get; }
        public IReadOnlyList<BlockSpec> OnHit { get; }
        public IReadOnlyList<BlockSpec> OnImpact { get; }
        public int MagazineSize { get; }
        public float ReloadSeconds { get; }
        public bool HasEndlessAmmo { get; }

        /// <summary>Schuss einer neuen Waffe samt Magazin; 0 bei endloser Munition. Mehr als das Doppelte trägt niemand.</summary>
        public int MaxAmmo { get; }

        /// <summary>Schuss einer neuen Waffe außerhalb des Magazins.</summary>
        public int FullReserve => System.Math.Max(0, MaxAmmo - MagazineSize);
        public bool EjectsCasings { get; }
        public float UnawareDamageFactor { get; }
        public float ShotShake { get; }

        /// <summary>Schaden je Angriff gegen ein einzelnes Ziel, alle Schrote zusammen, ohne Boni.</summary>
        public float DamagePerAttack => Damage * (Behavior == null ? 1f : Behavior.NumberOr("projectilesPerShot", 1f));

        /// <summary>Schaden je Sekunde samt Nachladen, ohne Boni und Schadensmatrix.</summary>
        public float SustainedDamagePerSecond
        {
            get
            {
                if (Kind == WeaponKind.Melee)
                {
                    return DamagePerAttack * AttacksPerSecond;
                }

                return DamagePerAttack * MagazineSize / (MagazineSize / AttacksPerSecond + ReloadSeconds);
            }
        }
    }
}
