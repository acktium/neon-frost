using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Presentation.Audio;
using NUnit.Framework;

namespace NeonFrost.Presentation.Tests.Audio
{
    /// <summary>Prüft je Ereignis und je Zustandskante den richtigen Klang, seinen Pegel und seine Richtung.</summary>
    public sealed class EventSoundTests
    {
        private static readonly string[] Hall = { "##################", "#A..............n#", "#...............n#", "##################" };
        private static readonly AudioEventTuning Tuning = TestContent.Db.Tuning.Audio.Events;
        private AudioRig _rig;

        [SetUp]
        public void SetUp()
        {
            _rig = new AudioRig(Hall);
        }

        private Player Big => _rig.World.Big;

        [TestCase("chilled", 1f, 1)]
        [TestCase("chilled", 0f, 0)]
        [TestCase("frozen", 0f, 1)]
        public void IceIsHeardWhenItTakesHold(string status, float isNew, int count)
        {
            _rig.Hear(new SimEvent(SimEventKind.StatusStarted, 0, Big.Id, Big.Pos, amount: 2f, amount2: isNew, key: status));
            Assert.That(_rig.Heard.Count(heard => heard.Sound == "freeze"), Is.EqualTo(count));
        }

        [TestCase("streetlamp", "glass", 1f)]
        [TestCase("neon_sign", "glass", 1f)]
        [TestCase("vending", "robot_death", 0.91f)]
        [TestCase("turret", "robot_death", 1.09f)]
        [TestCase("crate", "wall_break", 0.625f)]
        [TestCase("table", "wall_break", 0.5f)]
        public void EachPropBreaksWithItsOwnSound(string prop, string sound, float factor)
        {
            _rig.Hear(new SimEvent(SimEventKind.PropDestroyed, pos: Big.Pos, key: prop));
            Assert.That(_rig.Heard.Single().Sound, Is.EqualTo(sound));
            Assert.That(_rig.Heard.Single().Gain, Is.EqualTo(AudioRig.AtEar(sound, factor)).Within(0.001f));
        }

        [TestCase("barrel")]
        [TestCase("snowman")]
        public void SomePropsMakeNoBreakingSound(string prop)
        {
            _rig.Hear(new SimEvent(SimEventKind.PropDestroyed, pos: Big.Pos, key: prop));
            Assert.That(_rig.Heard, Is.Empty);
        }

        [Test]
        public void BrokenWindowIsHeardAsGlassOnlyOnce()
        {
            var rig = new AudioRig("########", "#A.W...#", "########");
            NeonFrost.Core.Services.TileService.Damage(rig.World.Context, 3, 1, 99f, rig.World.Big.Id);
            rig.Hear(rig.World.Context.Events.ToArray());
            Assert.That(rig.Heard.Select(play => play.Sound), Is.EqualTo(new[] { "glass" }));
        }

        [Test]
        public void RollIsHeard()
        {
            _rig.Hear(new SimEvent(SimEventKind.Roll, Big.Id, pos: Big.Pos));
            Assert.That(_rig.Heard.Single().Sound, Is.EqualTo("ability_dash"));
            Assert.That(_rig.Heard.Single().Gain, Is.EqualTo(0.35f * 0.88f).Within(0.001f));
        }

        [Test]
        public void TurretShotIsAsLoudAsInTheTemplate()
        {
            _rig.Hear(new SimEvent(SimEventKind.Sound, pos: Big.Pos, amount: 1f, key: "turret_shot"));
            Assert.That(_rig.Heard.Single().Gain, Is.EqualTo(0.4f * 0.88f).Within(0.001f));
        }

        [Test]
        public void BarrelExplosionSoundsBig()
        {
            PropDef barrel = TestContent.Db.Props["barrel"];
            _rig.Hear(new SimEvent(SimEventKind.Explosion, pos: Big.Pos, amount: barrel.Explosion.RadiusPx));
            _rig.Hear(new SimEvent(SimEventKind.Explosion, pos: Big.Pos, amount: 110f));
            Assert.That(_rig.Heard.Select(play => play.Sound), Is.EqualTo(new[] { "explosion_big", "explosion" }));
        }

        [Test]
        public void SirenBelongsToThePolice()
        {
            _rig.Hear(new SimEvent(SimEventKind.WantedChanged, amount: 1f, amount2: 0f));
            Assert.That(_rig.Heard.Single().Sound, Is.EqualTo("siren_far"));
            Assert.That(_rig.Heard.Single().Gain, Is.EqualTo(0.5f * 0.88f).Within(0.005f));
            _rig.Heard.Clear();
            _rig.Hear(new SimEvent(SimEventKind.Reinforcement, pos: Big.Pos + new Vec2(300f, 0f), amount: 2f));
            Assert.That(_rig.Heard.Single().Sound, Is.EqualTo("alert"));
            Assert.That(_rig.Heard.Single().Pan, Is.GreaterThan(0.1f));
        }

        [TestCase(-3000f)]
        [TestCase(3000f)]
        public void ComingPatrolIsHeardOnceFromItsSide(float offset)
        {
            _rig.Fill();
            _rig.World.Floor.Police.PatrolPos = Big.Pos + new Vec2(offset, 0f);
            _rig.World.Floor.Police.IsPatrolComing = true;
            _rig.Wait(3f);
            SoundPlay siren = _rig.Heard.Single(play => play.Sound == "siren_far");
            Assert.That(siren.Pan * offset, Is.GreaterThan(0f));
            Assert.That(siren.Gain, Is.EqualTo(0.35f * 0.88f).Within(0.001f), "der Mindestpegel greift");
        }

        [Test]
        public void GustIsHeardOncePerGust()
        {
            _rig.Fill();
            _rig.World.Floor.Weather.IsGusting = true;
            _rig.Wait(2f);
            Assert.That(_rig.Count("wind_gust"), Is.EqualTo(1));
            Assert.That(_rig.Heard.Single(play => play.Sound == "wind_gust").Gain, Is.GreaterThanOrEqualTo(0.25f * 0.88f - 0.001f));
            _rig.World.Floor.Weather.IsGusting = false;
            _rig.Wait(1f);
            _rig.World.Floor.Weather.IsGusting = true;
            _rig.Wait(1f);
            Assert.That(_rig.Count("wind_gust"), Is.EqualTo(2));
        }

        [Test]
        public void WorkAtAThingTicksTwicePerSecondAndLyingGripDoesNot()
        {
            var rig = new AudioRig("########", "#A.c...#", "########");
            InteractionState work = rig.World.Big.Interaction;
            work.TargetId = rig.World.Floor.Props.First(prop => prop.Def.Id == "crate").Id;
            Work(rig, work, 2.2f);
            Assert.That(rig.Count("hack_tick"), Is.EqualTo(4));
            rig.Heard.Clear();
            work.HeldSeconds = 0f;
            work.TargetId = 987654;
            Work(rig, work, 2.2f);
            Assert.That(rig.Count("hack_tick"), Is.EqualTo(0), "nur Dinge ticken, nicht Türen oder Personen");
        }

        [Test]
        public void OwnRapidAndForeignHitsAreQuieterAndRarer()
        {
            Npc victim = _rig.World.Floor.Npcs[0];
            Npc other = _rig.World.Floor.Npcs[1];
            victim.Pos = Big.Pos;
            WeaponDef slow = TestContent.Db.Weapons["pistol"];
            WeaponDef fast = TestContent.Db.Weapons["smg"];
            Assert.That(CountHits(Big.Id, victim, slow, out float slowGain), Is.InRange(28, 31));
            Assert.That(CountHits(Big.Id, victim, fast, out float fastGain), Is.InRange(9, 11));
            Assert.That(CountHits(other.Id, victim, slow, out float foreignGain), Is.InRange(6, 7));
            Assert.That(slowGain, Is.EqualTo(0.5f * 0.88f).Within(0.001f));
            Assert.That(fastGain, Is.EqualTo(0.3f * 0.88f).Within(0.001f));
            Assert.That(foreignGain, Is.EqualTo(0.22f * 0.88f).Within(0.001f));
        }

        [Test]
        public void SwingThatHitsTwoSoundsOnce()
        {
            SimEvent[] hits = _rig.World.Floor.Npcs.Select(npc => new SimEvent(SimEventKind.Hit, Big.Id, npc.Id, Big.Pos
                + new Vec2(npc.Pos.Y, 0f), amount: 10f, flags: HitFlags.Melee)).ToArray();
            Assert.That(hits.Length, Is.EqualTo(2));
            _rig.Hear(hits);
            Assert.That(_rig.Count("melee_hit"), Is.EqualTo(1));
        }

        [Test]
        public void ChristmasTreeJingles()
        {
            _rig.Hear(new SimEvent(SimEventKind.PropUsed, Big.Id, pos: Big.Pos, key: "xmas_tree"));
            Assert.That(_rig.Heard.Single().Sound, Is.EqualTo("jingle"));
        }

        [Test]
        public void BulletThatEndsInTheAirIsSilent()
        {
            _rig.Hear(new SimEvent(SimEventKind.Impact, Big.Id, pos: Big.Pos, key: ""));
            Assert.That(_rig.Heard, Is.Empty);
        }

        /// <summary>death und bell liefert die Vorlage mit, ohne sie zu benutzen.</summary>
        [Test]
        public void EverySoundHasASource()
        {
            var content = TestContent.Db;
            var used = new HashSet<string> { "death", "bell" };
            used.UnionWith(content.Weapons.All.Select(def => def.Sound));
            used.UnionWith(content.Classes.All.Select(def => def.AbilitySound));
            used.UnionWith(content.Items.All.Select(def => def.Sound));
            used.UnionWith(content.Enemies.All.Select(def => def.DeathSound));
            used.UnionWith(content.Props.All.Select(def => def.BreakSound));
            used.UnionWith(content.Tuning.Tiles.Kinds.All.Select(def => def.BreakSound));
            used.UnionWith(content.Bosses.All.SelectMany(def => new[] { def.RoarSound, def.DeathSound }));
            used.UnionWith(content.Tuning.Audio.FarSounds.SelectMany(set => set.Dark.Concat(set.Hope)).Select(def => def.Sound));
            AudioStepTuning steps = content.Tuning.Audio.Steps;
            used.UnionWith(new[] { steps.IndoorSound, steps.OutdoorSound, steps.WetSound });
            used.UnionWith(steps.Grounds.SelectMany(ground => new[] { ground.Sound, ground.WinterSound }));
            string code = string.Concat(Directory.GetFiles(CodeFolder(), "*.cs", SearchOption.AllDirectories).Select(File.ReadAllText));
            string[] silent = content.Sounds.All.Where(def => !def.IsLoop && !used.Contains(def.Id) && !code.Contains("\"" + def.Id + "\""))
                .Select(def => def.Id).ToArray();
            Assert.That(silent, Is.Empty);
        }

        private static string CodeFolder()
        {
            string folder = AppContext.BaseDirectory;
            while (!Directory.Exists(Path.Combine(folder, "Assets", "NeonFrost")))
            {
                folder = Path.GetDirectoryName(folder) ?? throw new DirectoryNotFoundException("Assets/NeonFrost");
            }

            return Path.Combine(folder, "Assets", "NeonFrost");
        }

        private static void Work(AudioRig rig, InteractionState work, float seconds)
        {
            for (float held = 0f; held < seconds; held += AudioRig.Frame)
            {
                work.HeldSeconds = held;
                rig.Fill();
            }
        }

        // Eine Sekunde lang trifft in jedem Bild etwas.
        private int CountHits(int sourceId, Npc victim, WeaponDef weapon, out float gain)
        {
            Big.Weapons.GunList.Clear();
            Big.Weapons.GunList.Add(new WeaponSlot(weapon));
            _rig.Wait(1f);
            _rig.Heard.Clear();
            for (int i = 0; i < 60; i++)
            {
                _rig.Hear(new SimEvent(SimEventKind.Hit, sourceId, victim.Id, Big.Pos, amount: 5f));
            }

            SoundPlay[] hits = _rig.Heard.Where(play => play.Sound.StartsWith("hit_", StringComparison.Ordinal)).ToArray();
            gain = hits[0].Gain;
            return hits.Length;
        }
    }
}
