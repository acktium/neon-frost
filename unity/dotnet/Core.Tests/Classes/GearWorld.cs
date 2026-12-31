using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Blocks;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Classes
{
    /// <summary>
    /// Baut Testebenen, in denen beide Brüder eine echte Klasse spielen, und stellt Dinge und Items dazu. Jede Klasse wird
    /// einmal je Testlauf geladen.
    /// </summary>
    internal static class GearWorld
    {
        private static readonly ConcurrentDictionary<string, Lazy<ContentDb>> Loaded = new ConcurrentDictionary<string, Lazy<ContentDb>>();

        /// <summary>Ebene, in der A und B die echte Klasse dieser Kennung spielen.</summary>
        public static TestWorld Of(string classId, params string[] rows)
        {
            return new TestWorld(new TestMap(rows), content: ContentOf(classId));
        }

        /// <summary>Wie Of, aber die Sitze der Zufallsströme beginnen mit einem anderen Startwert.</summary>
        public static TestWorld Seeded(string classId, ulong seed, params string[] rows)
        {
            return new TestWorld(new TestMap(rows), seed, content: ContentOf(classId));
        }

        public static PlayerCommand Ability(Vec2 aim)
        {
            return Inputs.AimAt(aim, pressed: Buttons.Ability);
        }

        public static PlayerCommand UseItem(Vec2 aim)
        {
            return Inputs.AimAt(aim, pressed: Buttons.UseItem);
        }

        /// <summary>Zahl aus der Fähigkeit dieser Klasse; eine aus einer Gruppe heißt "gruppe.feld".</summary>
        public static float AbilityValue(string classId, string field)
        {
            int dot = field.IndexOf('.');
            if (dot > 0)
            {
                return TestContent.Real.Classes[classId].Ability.OpenReader().Object(field.Substring(0, dot), "Gruppe")
                    .Float(field.Substring(dot + 1), float.MinValue, float.MaxValue, "Zahl");
            }

            return TestContent.Real.Classes[classId].Ability.NumberOr(field, float.NaN);
        }

        /// <summary>Zahl aus der Wirkung dieses Items.</summary>
        public static float ItemValue(string item, string field)
        {
            return TestContent.Real.Items[item].Use.NumberOr(field, float.NaN);
        }

        /// <summary>Zahl aus einer Dauerwirkung eines Implantats.</summary>
        public static float ModValue(string mod, string field)
        {
            foreach (BlockSpec spec in TestContent.Real.Mods[mod].Passives.Where(spec => spec.Has(field)))
            {
                return spec.NumberOr(field, float.NaN);
            }

            throw new ArgumentException(mod + " hat kein Feld " + field);
        }

        /// <summary>Lässt einem Bruder genau dieses eine Item.</summary>
        public static void OnlyItem(Player player, string item, int count = 1)
        {
            player.Inventory.ItemList.Clear();
            player.Inventory.ItemList.Add(new ItemStack(item, count));
            player.Inventory.Selected = 0;
        }

        public static void Install(TestWorld world, Player player, string mod)
        {
            PassiveService.InstallMod(world.Context, player, world.Context.Content.Mods[mod], isNew: true);
        }

        public static Prop AddProp(TestWorld world, string kind, Vec2 pos)
        {
            string json = "{ \"id\": \"extra" + world.Floor.PropList.Count + "\", \"kind\": \"" + kind + "\", \"xPx\": " + (int)pos.X
                + ", \"yPx\": " + (int)pos.Y + ", \"rotationDeg\": 0, \"variant\": 0 }";
            FieldReader fields = ContentFile.Open(new MemoryContentSource().With("p.json", json), "p.json", "Prop",
                new ContentReadContext());
            PropDef def = world.Context.Content.Props[kind];
            var prop = new Prop(world.Floor.NextId(), new LevelProp(fields), def) { Health = def.Health };
            world.Floor.PropList.Add(prop);
            return prop;
        }

        public static Npc AddNpc(TestWorld world, string kind, Vec2 pos, params string[] affixes)
        {
            Npc npc = Spawner.Create(world.Context, kind, new NpcOrigin(pos), null, affixes);
            world.Floor.NpcList.Add(npc);
            return npc;
        }

        public static Projectile EnemyBullet(TestWorld world, Vec2 pos, Vec2 velocity, float damage = 10f)
        {
            var bullet = new Projectile(world.Floor.NextId()) { Pos = pos, PrevPos = pos, Velocity = velocity, Radius = 4f };
            bullet.State.Side = SourceSide.World;
            bullet.State.Damage = damage;
            bullet.State.RangeLeft = 1000f;
            world.Floor.ProjectileList.Add(bullet);
            return bullet;
        }

        private static ContentDb ContentOf(string classId)
        {
            return Loaded.GetOrAdd(classId, id => new Lazy<ContentDb>(() => Load(id))).Value;
        }

        private static ContentDb Load(string classId)
        {
            MemoryContentSource source = TestContent.CreateSource();
            source.With("classes/" + TestContent.Class + ".json", source.ReadText("classes/" + classId + ".json"));
            ContentLoadResult result = ContentLoader.Load(source);
            Assert.That(result.Problems.Format(), Is.Empty);
            return result.Db;
        }
    }
}
