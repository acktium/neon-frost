using System;
using System.Collections.Generic;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Defs.Tuning;

namespace NeonFrost.Core.Content.Rules
{
    /// <summary>
    /// Prüft Fachregeln zwischen Inhalten. Dateien, die schon Fehler haben, bleiben außen vor, damit keine Folgefehler entstehen.
    /// </summary>
    internal sealed class ContentRules
    {
        private readonly LoadedContent content;
        private readonly IContentSource source;
        private readonly ProblemList problems;
        private readonly HashSet<string> brokenFiles = new HashSet<string>(StringComparer.Ordinal);

        public ContentRules(LoadedContent content, IContentSource source, ProblemList problems)
        {
            this.content = content;
            this.source = source;
            this.problems = problems;
            foreach (ContentProblem problem in problems)
            {
                brokenFiles.Add(problem.File);
            }
        }

        public void CheckAll()
        {
            foreach (FieldReader file in content.Files.Values)
            {
                if (IsSound(file))
                {
                    MinMaxRule.Check(file.Source, "", new RuleReport(file, problems));
                }
            }

            AssetRules.Check(content, source, problems);
            CheckCalm();
            ForEach(content.Weapons, CheckWeapon);
            ForEach(content.Enemies, CheckEnemy);
            ForEach(content.Classes, CheckClass);
            ForEach(content.Floors, CheckFloor);
            ForEach(content.Levels, CheckLevel);
            CheckFloorCount();
        }

        private void CheckCalm()
        {
            if (!IsSound(ContentKinds.Tuning, "calm"))
            {
                return;
            }

            var rules = new CalmRules(content.Tuning.Calm);
            ForEach(content.Enemies, rules.Check);
            ForEach(content.Bosses, rules.Check);
            ForEach(content.Props, rules.Check);
            if (IsSound(ContentKinds.Tuning, "psycho"))
            {
                rules.Check(content.Tuning.Psycho, ReportFor(ContentKinds.Tuning, "psycho"));
            }

            if (IsSound(ContentKinds.Tuning, "run"))
            {
                rules.CheckFloorLists(content.Tuning.Run.FloorCount, ReportFor(ContentKinds.Tuning, "calm"));
            }
        }

        private static void CheckWeapon(WeaponDef weapon, RuleReport report)
        {
            bool isMeleeBlock = weapon.Behavior.TypeName.StartsWith("melee", StringComparison.Ordinal);
            if (isMeleeBlock != (weapon.Kind == WeaponKind.Melee))
            {
                report.Broken("behavior.type", "Angriff passt nicht zur Waffenart", weapon.Behavior.TypeName,
                    weapon.Kind == WeaponKind.Melee ? "ein Nahkampf-Baustein (melee_...)" : "ein Schuss-Baustein",
                    "Die Waffe ließe sich nicht benutzen.", "Ändere kind oder behavior.type.");
            }

            if (weapon.Damage <= 0f && weapon.DamageType != DamageType.Tranq)
            {
                report.Broken("damage", "Waffe ohne Schaden", "0", "mehr als 0, außer bei damageType tranq",
                    "Kein Treffer käme an.", "Setze einen Schaden.");
            }

            if (weapon.Kind == WeaponKind.Gun && !weapon.HasEndlessAmmo && weapon.MaxAmmo < weapon.MagazineSize)
            {
                report.Broken("maxAmmo", "Magazin größer als die ganze Munition", weapon.MaxAmmo.ToString(),
                    "mindestens " + weapon.MagazineSize + " (magazineSize)", "Eine neue Waffe hätte mehr Schuss, als sie haben darf.",
                    "maxAmmo zählt das Magazin mit: Erhöhe maxAmmo.");
            }
        }

        private void CheckEnemy(EnemyDef enemy, RuleReport report)
        {
            string brain = enemy.Brain.TypeName;
            bool isFighter = brain == "brawler" || brain == "shooter";
            if (isFighter && enemy.Attack == null)
            {
                report.Broken("attack", "Kämpfer ohne Angriff", "fehlt", "ein Angriff für das Verhalten " + brain,
                    "Die Figur könnte nichts tun.", "Ergänze attack oder wähle ein friedliches Verhalten.");
            }
            else if (isFighter && (brain == "shooter") != (enemy.Attack.Shot != null))
            {
                report.Broken("attack.shot", "Verhalten und Angriff passen nicht zusammen", enemy.Attack.Shot == null ? "fehlt" : "da",
                    "shooter mit shot, brawler ohne", "Die Figur könnte nicht angreifen.", "Ändere brain.type oder attack.shot.");
            }

            if (enemy.Attack != null && content.Weapons.Contains(enemy.Attack.Weapon)
                && (content.Weapons[enemy.Attack.Weapon].Kind == WeaponKind.Gun) != (enemy.Attack.Shot != null))
            {
                report.Broken("attack.weapon", "Waffe passt nicht zum Angriff", enemy.Attack.Weapon,
                    enemy.Attack.Shot == null ? "eine Nahkampfwaffe" : "eine Schusswaffe", "Der Angriff hätte keinen Schaden.",
                    "Nenne eine passende Waffe oder ergänze attack.shot.");
            }
        }

        private void CheckClass(ClassDef hero, RuleReport report)
        {
            for (int i = 0; i < hero.Guns.Count; i++)
            {
                CheckWeaponKind(hero.Guns[i], WeaponKind.Gun, "guns[" + i + "]", report);
            }

            CheckWeaponKind(hero.Melee, WeaponKind.Melee, "melee", report);
        }

        private void CheckWeaponKind(string weapon, WeaponKind kind, string field, RuleReport report)
        {
            if (content.Weapons.Contains(weapon) && content.Weapons[weapon].Kind != kind)
            {
                report.Broken(field, "Waffe am falschen Platz", weapon, kind == WeaponKind.Gun ? "eine Schusswaffe" : "eine Nahkampfwaffe",
                    "Der Bruder hätte keine benutzbare Waffe.", "Tausche die Kennung.");
            }
        }

        private void CheckFloor(FloorDef floor, RuleReport report)
        {
            if (floor.Id != floor.Number.ToString("00", System.Globalization.CultureInfo.InvariantCulture))
            {
                report.Broken("number", "Nummer passt nicht zum Dateinamen", floor.Number.ToString(), floor.Id,
                    "Die Ebene wäre nicht zu finden.", "Benenne die Datei nach der Nummer, zweistellig.");
            }

            if (floor.Stages.Count == 0)
            {
                CheckLevels(floor, floor.Levels, "", report);
                return;
            }

            for (int i = 0; i < floor.Stages.Count; i++)
            {
                CheckLevels(floor, floor.Stages[i].Levels, "stages[" + i + "].", report);
            }
        }

        private void CheckLevels(FloorDef floor, IReadOnlyList<string> levels, string place, RuleReport report)
        {
            for (int i = 0; i < levels.Count; i++)
            {
                if (IsSound(ContentKinds.Levels, levels[i]))
                {
                    LevelFloorRule.Check(floor, content.Levels[levels[i]], place + "levels[" + i + "]", report);
                }
            }
        }

        private void CheckLevel(LevelDef level, RuleReport report)
        {
            LevelLinks.Check(level, content.FileOf(ContentKinds.Levels, level.Id));
            for (int i = 0; i < level.Props.Count; i++)
            {
                LevelProp prop = level.Props[i];
                int variants = content.Props.Contains(prop.Kind) ? content.Props[prop.Kind].Sprites.Count : int.MaxValue;
                if (prop.Variant >= variants)
                {
                    report.Broken("props[" + i + "].variant", "Bildvariante gibt es nicht", prop.Variant.ToString(),
                        "0 bis " + (variants - 1) + " bei " + prop.Kind, "Das Prop wäre unsichtbar.", "Wähle eine vorhandene Variante.");
                }
            }

            foreach (FloorDef floor in content.Floors.All)
            {
                if (floor.Number == level.Floor)
                {
                    CheckPlace(floor, level, report);
                }
            }
        }

        // Jede Karte steht genau einmal in ihrer Ebene; im Turm also auf genau einer Etage.
        private static void CheckPlace(FloorDef floor, LevelDef level, RuleReport report)
        {
            int places = 0;
            foreach (string id in floor.Levels)
            {
                places += id == level.Id ? 1 : 0;
            }

            if (places == 0)
            {
                report.Broken("floor", "Karte gehört zu keiner Ebene", level.Id, "eine Karte aus floors/" + floor.Id,
                    "Die Karte käme im Spiel nie vor.", "Trage die Karte in der Ebene oder bei ihrer Etage ein.");
            }
            else if (places > 1)
            {
                report.Broken("floor", "Karte doppelt eingetragen", level.Id + ": " + places + "-mal", "einmal in floors/" + floor.Id,
                    "Sie käme öfter vor als gedacht oder auf der falschen Etage.", "Streiche die übrigen Einträge.");
            }
        }

        private void CheckFloorCount()
        {
            if (IsSound(ContentKinds.Tuning, "run") && content.Floors.Count != content.Tuning.Run.FloorCount)
            {
                ReportFor(ContentKinds.Tuning, "run").Broken("floorCount", "Zahl der Ebenen stimmt nicht",
                    content.Tuning.Run.FloorCount.ToString(), content.Floors.Count + " (Dateien in floors/)",
                    "Der Lauf endete zu früh oder ins Leere.", "Gleiche floorCount und die Dateien in floors/ an.");
            }
        }

        private void ForEach<T>(DefTable<T> table, Action<T, RuleReport> check) where T : Def
        {
            foreach (T def in table.All)
            {
                if (IsSound(table.Kind, def.Id))
                {
                    check(def, ReportFor(table.Kind, def.Id));
                }
            }
        }

        private bool IsSound(string kind, string id)
        {
            return content.Files.TryGetValue(kind + "/" + id, out FieldReader file) && IsSound(file);
        }

        private bool IsSound(FieldReader file)
        {
            return !brokenFiles.Contains(file.File);
        }

        private RuleReport ReportFor(string kind, string id)
        {
            return new RuleReport(content.FileOf(kind, id), problems);
        }
    }
}
