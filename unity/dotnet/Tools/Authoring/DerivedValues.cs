using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;

namespace NeonFrost.Tools.Authoring
{
    /// <summary>
    /// Druckt, was aus den eingetragenen Zahlen folgt: Schaden je Sekunde samt Nachladen, Platz in der Stufe, Treffer bis zum
    /// Niedergang. Reine Rechnung aus den Inhalten, kein Balance-Urteil (W-20).
    /// </summary>
    internal sealed class DerivedValues
    {
        // Leben eines Bruders zum Vergleich; die Klassen liegen darum herum.
        private const float BrotherHealth = 100f;

        private readonly ContentDb db;
        private readonly TextWriter output;

        public DerivedValues(ContentDb db, TextWriter output)
        {
            this.db = db;
            this.output = output;
        }

        /// <summary>Druckt die Werte zu einer Kennung; ohne Rechnung für diese Art nur einen Satz.</summary>
        public void Write(ContentKind kind, string id)
        {
            switch (kind.Folder)
            {
                case ContentKinds.Weapons:
                    WriteWeapon(db.Weapons[id]);
                    break;
                case ContentKinds.Enemies:
                    WriteEnemy(db.Enemies[id]);
                    break;
                case ContentKinds.Bosses:
                    WriteBoss(db.Bosses[id]);
                    break;
                case ContentKinds.Classes:
                    WriteClass(db.Classes[id]);
                    break;
                case ContentKinds.Items:
                    WriteText(db.Items[id].Description);
                    break;
                case ContentKinds.Mods:
                    WriteText(db.Mods[id].Description);
                    break;
                case ContentKinds.Affixes:
                    WriteText(db.Affixes[id].Description);
                    break;
                default:
                    Line("nichts zu rechnen");
                    break;
            }
        }

        private void WriteWeapon(WeaponDef weapon)
        {
            WriteText(weapon.Description);
            Line("Schaden je Angriff: " + N(weapon.DamagePerAttack) + " (alle Geschosse zusammen)");
            Line("Schaden je Sekunde, solange sie schießt oder schlägt: " + N(weapon.DamagePerAttack * weapon.AttacksPerSecond));
            if (weapon.Kind == WeaponKind.Gun)
            {
                Line("Magazin leer nach " + N(weapon.MagazineSize / weapon.AttacksPerSecond) + " s, dann "
                    + N(weapon.ReloadSeconds) + " s Nachladen");
                Line("Schaden je Sekunde samt Nachladen: " + N(weapon.SustainedDamagePerSecond));
                Line(weapon.HasEndlessAmmo
                    ? "Munition: endlos"
                    : "Munition einer neuen Waffe samt Magazin: " + N((float)weapon.MaxAmmo / weapon.MagazineSize) + " Magazine, zusammen "
                        + N(weapon.MaxAmmo * weapon.DamagePerAttack) + " Schaden");
            }

            foreach (BodyKind body in (BodyKind[])Enum.GetValues(typeof(BodyKind)))
            {
                float factor = db.Tuning.Combat.DamageByBody.Factor(weapon.DamageType, body);
                Line("gegen " + BodyName(body) + ": × " + N(factor) + " = " + N(weapon.SustainedDamagePerSecond * factor) + " je Sekunde");
            }

            Line("Nicht eingerechnet: Brand, Explosion, Durchschlag, Aufladen, verfehlte Schüsse, Implantate.");
            WriteSources(weapon);
            Line("Stufe " + weapon.Tier + ", Vergleich nach Schaden je Sekunde samt Nachladen:");
            IEnumerable<string> rivals = db.Weapons.All.Where(other => other.Tier == weapon.Tier && other.Kind == weapon.Kind)
                .OrderByDescending(other => other.SustainedDamagePerSecond)
                .Select(other => (other == weapon ? "> " : "") + other.Id + " " + N(other.SustainedDamagePerSecond));
            Line("  " + string.Join(", ", rivals));
        }

        // Genannt werden Grundpreise; Viertel, Wetter und Ereignisse verschieben sie im Spiel noch.
        private void WriteSources(WeaponDef weapon)
        {
            EconomyTuning economy = db.Tuning.Economy;
            int maps = db.Levels.All.Count(level =>
                level.Pickups.Any(pickup => pickup.PriceCredits > 0 && pickup.Item == weapon.Id));
            Line(maps > 0
                ? "Laden: " + weapon.ShopPriceCredits + " Credits vor dem Aufschlag des Viertels, in der Auslage auf " + maps + " von "
                    + db.Levels.All.Count + " Karten"
                : "Laden: liegt auf keiner Karte in der Auslage");
            bool isSold = weapon.Kind == WeaponKind.Gun && (weapon.Tier == 2 || weapon.Tier == 3);
            int price = weapon.Tier == 2 ? economy.TierTwoGunPrice : economy.TierThreeGunPrice;
            int perFloor = weapon.Tier == 2 ? economy.TierTwoGunPricePerFloor : economy.TierThreeGunPricePerFloor;
            Line(isSold
                ? "Waffenhändler: eine von mehreren seiner Stufe"
                    + (weapon.Tier == 3 ? ", ab Ebene " + economy.DealerTierThreeFromFloor : "")
                    + ", " + price + " Credits + " + perFloor + " je Ebene"
                : "Waffenhändler: führt sie nicht (nur Schusswaffen der Stufen 2 und 3)");
            Line(weapon.Tier > 0 ? "Beute: kann fallen (Stufe " + weapon.Tier + ")" : "Beute: fällt nie (Stufe 0)");
        }

        private void WriteEnemy(EnemyDef enemy)
        {
            if (enemy.Attack == null)
            {
                Line("Unbewaffnet: macht keinen Schaden.");
                return;
            }

            CalmTuning calm = db.Tuning.Calm;
            WeaponDef weapon = db.Weapons[enemy.Attack.Weapon];
            int projectiles = enemy.Attack.Shot == null ? 1 : enemy.Attack.Shot.ProjectilesPerShot;
            int shots = (int)enemy.Brain.NumberOr("shotsPerAttack", 1f);
            float damage = weapon.Damage * enemy.Attack.DamageFactor;
            float cycle = enemy.Attack.WindupSeconds + (enemy.Attack.PauseMinSeconds + enemy.Attack.PauseMaxSeconds) / 2f;
            Line("Schaden je Treffer: " + N(weapon.Damage) + " (" + weapon.Id + ") × " + N(enemy.Attack.DamageFactor) + " = " + N(damage)
                + ", auf Ebene 1");
            Line("Treffer, bis ein Bruder mit " + N(BrotherHealth) + " Leben fällt: " + MathF.Ceiling(BrotherHealth / damage));
            Line("Ein Angriff etwa alle " + N(cycle) + " s: " + N(enemy.Attack.WindupSeconds) + " s Ansage, dann im Mittel "
                + N(cycle - enemy.Attack.WindupSeconds) + " s Pause");
            Line("Höchstens " + N(damage * projectiles * shots / cycle) + " Schaden je Sekunde, wenn alles trifft");
            Line("Kleinste erlaubte Ansage (tuning/calm): "
                + N(enemy.Attack.Shot == null ? calm.MinMeleeWindupSeconds : calm.MinRangedWindupSeconds) + " s, kleinste Pause: "
                + N(calm.MinAttackPauseSeconds) + " s");
            foreach (WeaponDef gun in db.Weapons.All.Where(gun => gun.Kind == WeaponKind.Gun && gun.Tier <= 1))
            {
                float factor = db.Tuning.Combat.DamageByBody.Factor(gun.DamageType, enemy.Body);
                float perAttack = gun.DamagePerAttack * factor;
                Line("Angriffe mit " + gun.Id + " bis er fällt: "
                    + (perAttack > 0f ? MathF.Ceiling(enemy.Health / perAttack).ToString("0") : "unmöglich"));
            }
        }

        private void WriteBoss(BossDef boss)
        {
            for (int i = 0; i < boss.Phases.Count; i++)
            {
                Line("Phase " + (i + 1) + " ab " + N(boss.Phases[i].FromHealthFraction * boss.Health) + " Leben: "
                    + string.Join(", ", boss.Phases[i].Attacks.Select(attack => attack.TypeName)));
            }
        }

        private void WriteClass(ClassDef hero)
        {
            foreach (string id in hero.Guns.Concat(new[] { hero.Melee }))
            {
                Line("Startwaffe " + id + ": " + N(db.Weapons[id].SustainedDamagePerSecond) + " Schaden je Sekunde samt Nachladen");
            }

            Line("Leben im Vergleich: " + string.Join(", ", db.Classes.All.OrderByDescending(other => other.Health)
                .Select(other => (other == hero ? "> " : "") + other.Id + " " + N(other.Health))));
        }

        private void WriteText(string description)
        {
            Line("So steht es im Spiel: " + description);
        }

        private void Line(string text)
        {
            output.WriteLine("  " + text);
        }

        private static string BodyName(BodyKind body)
        {
            return body == BodyKind.Flesh ? "Menschen ohne Panzer" : body == BodyKind.Armor ? "Gepanzerte" : "Roboter";
        }

        private static string N(float value)
        {
            return GermanNumber.Format(value, 2);
        }
    }
}
