using System;
using System.Collections.Generic;
using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Tests.Support;
using NeonFrost.Presentation.Frame;
using NeonFrost.Presentation.Hud;
using NeonFrost.Presentation.World;
using NUnit.Framework;

namespace NeonFrost.Presentation.Tests.World
{
    /// <summary>Prüft, was ein Kampf zeigt: Wörter, Richtung eines Treffers, Schutz eines Bosses, Ansagen, Wurf und Kamerastoß.</summary>
    public sealed class CombatSignsTests
    {
        private static readonly FeedbackTuning Tuning = TestContent.Real.Tuning.Feedback;

        private TestWorld _world;
        private Stage _stage;

        [SetUp]
        public void SetUp()
        {
            _world = new TestWorld(
                "####################",
                "#..................#",
                "#.A.......n......B.#",
                "#..........u.......#",
                "#..................#",
                "####################");
            _stage = new Stage(_world, TestContent.Real);
        }

        [Test]
        public void EveryHitThatFailsSaysWhyAndNotTooOften()
        {
            var texts = new UiTexts(TestContent.Real);
            Npc npc = _world.Npc;
            for (int i = 0; i < 5; i++)
            {
                _stage.Draw(HitOn(npc.Id, npc.Pos, 0f, HitFlags.Immune));
            }

            Assert.That(CountText(texts.Get("hud.immune")), Is.EqualTo(2), "Schatten und Schrift, nur einmal");
            _stage.Draw(HitOn(npc.Id, npc.Pos, 0f, HitFlags.Weak));
            Assert.That(CountText(texts.Get("hud.resisted")), Is.EqualTo(2));
            _stage.Draw(new SimEvent(SimEventKind.DoorHeld, _world.Big.Id, pos: _world.Big.Pos));
            Assert.That(CountText(texts.Get("hud.held")), Is.EqualTo(2));
        }

        [Test]
        public void ACriticalHitAndAShieldAreNamedInTheNumber()
        {
            var texts = new UiTexts(TestContent.Real);
            _stage.Draw(new SimEvent(SimEventKind.Hit, _world.Big.Id, _world.Npc.Id, _world.Npc.Pos, new Vec2(1f, 0f), 30f, 12f,
                flags: HitFlags.Crit));
            string crit = texts.Fill("hud.number_crit", "n", "42");
            Assert.That(CountText(texts.Fill("hud.number_shield", "text", crit, "n", "12")), Is.EqualTo(2));
        }

        [Test]
        public void HelpersThatGuardABossAreTiedToHim()
        {
            Npc boss = _world.Npc;
            Npc helper = _world.Floor.NpcList[1];
            boss.Boss = TestContent.Real.Bosses.All[0];
            helper.Brain.BossId = boss.Id;
            helper.Brain.BossGuardFactor = 1f;
            _stage.Draw();
            int before = GroundMarks();
            helper.Brain.BossGuardFactor = 0.2f;
            _stage.Draw(HitOn(boss.Id, boss.Pos, 3f, HitFlags.Boss));
            Assert.That(GroundMarks(), Is.GreaterThan(before));
            Assert.That(CountText(new UiTexts(TestContent.Real).Get("hud.guarded")), Is.EqualTo(2));
            helper.Health = 0f;
            _stage.Draw();
            Assert.That(GroundMarks(), Is.EqualTo(before));
        }

        [Test]
        public void AHurtBrotherSeesWhereItCameFrom()
        {
            Player big = _world.Big;
            HurtDirections marks = _stage.Builder.HurtDirections;
            _stage.Draw(HitOn(big.Id, big.Pos, 0f, HitFlags.Shielded, 9f, new Vec2(-1f, 0f)));
            Assert.That(marks.CountOf(BrotherId.Big), Is.EqualTo(1), "Auch ein Treffer auf den Schild hat eine Richtung");
            Assert.That(marks.CountOf(BrotherId.Small), Is.EqualTo(0));
            Vec2 middle = big.Pos - new Vec2(0f, 30f);
            List<SpriteDraw> strokes = _stage.View.Sprites.Where(draw => draw.Layer == SpriteLayer.Overhead
                && Vec2.Distance(draw.Position, middle) < 110f && Vec2.Distance(draw.Position, middle) > 40f).ToList();
            Assert.That(strokes, Is.Not.Empty);
            Assert.That(strokes.All(draw => draw.Position.X > middle.X), Is.True, "Der Bogen steht auf der Seite des Schützen");
            _stage.Draw(HitOn(big.Id, big.Pos, 5f, HitFlags.None, 0f, new Vec2(-1f, 0.1f)));
            Assert.That(marks.CountOf(BrotherId.Big), Is.EqualTo(1), "Fast dieselbe Richtung erneuert den Bogen");
            for (int i = 0; i < 12; i++)
            {
                _stage.Draw(HitOn(big.Id, big.Pos, 5f, HitFlags.None, 0f, Vec2.FromAngle(i)));
            }

            Assert.That(marks.CountOf(BrotherId.Big), Is.EqualTo(HurtDirections.MaxPerBrother));
            _stage.Draw(HitOn(_world.Small.Id, _world.Small.Pos, 5f, HitFlags.OverTime, 0f, new Vec2(1f, 0f)));
            Assert.That(marks.CountOf(BrotherId.Small), Is.EqualTo(0), "Brand hat keine Richtung");
            for (int i = 0; i < (int)(Tuning.DirectionSeconds * 60f) + 5; i++)
            {
                _world.Step();
                _stage.Draw();
            }

            Assert.That(marks.CountOf(BrotherId.Big), Is.EqualTo(0));
        }

        [Test]
        public void AnAimLineStopsAtTheWallAndShortlyBehindItsTarget()
        {
            Npc npc = _world.Npc;
            AttackPlan plan = Aim(npc, new Vec2(0f, -1f), 0);
            float toWall = npc.Pos.Y - Sim.TilePx;
            Assert.That(AimLine.ShownLengthOf(_world.Floor, plan), Is.EqualTo(toWall).Within(8f));
            plan = Aim(npc, new Vec2(-1f, 0f), _world.Big.Id);
            _world.Big.Pos = npc.Pos - new Vec2(150f, 0f);
            Assert.That(AimLine.ShownLengthOf(_world.Floor, plan), Is.EqualTo(200f).Within(1f));
        }

        [Test]
        public void ASweepShowsWhereItStarts()
        {
            Npc npc = _world.Npc;
            AttackPlan plan = Aim(npc, new Vec2(1f, 0f), _world.Big.Id, AttackShape.Sector);
            _stage.Draw();
            Assert.That(SweepMarks(), Is.Zero);
            plan.Pattern = AttackPattern.Sweep;
            plan.TurnSign = 1f;
            _stage.Draw();
            Assert.That(SweepMarks(), Is.GreaterThan(6), "Helle Startkante und Pfeile in Drehrichtung.");
        }

        private int SweepMarks()
        {
            return _stage.View.Sprites.Count(draw => draw.Layer == SpriteLayer.GroundMark && draw.Color.R == 255
                && draw.Color.G == 225 && draw.Color.B == 190);
        }

        [Test]
        public void ElitesNearABrotherNameTheirImplants()
        {
            Npc npc = _world.Npc;
            AffixDef affix = TestContent.Real.Affixes.All[0];
            npc.AffixList.Add(affix.Id);
            npc.Pos = npc.PrevPos = _world.Big.Pos + new Vec2(Tuning.SignNamesWithinPx + 40f, 0f);
            _world.Small.Pos = _world.Small.PrevPos = _world.Big.Pos;
            _stage.Draw();
            Assert.That(CountText(affix.Name), Is.EqualTo(0));
            npc.Pos = npc.PrevPos = _world.Big.Pos + new Vec2(100f, 0f);
            _stage.Draw();
            Assert.That(CountText(affix.Name), Is.EqualTo(2));
        }

        [Test]
        public void ACallForHelpAndASearchRunDownInARing()
        {
            Npc npc = _world.Npc;
            npc.Brain.Mood = NpcMood.Search;
            npc.Brain.MoodLeft = 4f;
            _stage.Draw();
            int full = Overhead();
            npc.Brain.MoodLeft = 1f;
            _stage.Draw();
            int late = Overhead();
            Assert.That(full, Is.GreaterThan(late));
            Assert.That(_stage.Shown("icons/marker_question"), Is.Not.Empty);
            npc.Brain.CallLeft = 1f;
            _stage.Draw();
            Assert.That(_stage.Shown("icons/marker_alert"), Is.Not.Empty);
        }

        [Test]
        public void AWeakHitDropsABodyAndAStrongOneThrowsItButNeverIntoAWall()
        {
            Assert.That(DeathEffects.ThrowPxOf(Tuning, Tuning.CorpseThrowFromPxPerSecond), Is.EqualTo(0f));
            Assert.That(DeathEffects.ThrowPxOf(Tuning, 200f), Is.EqualTo(200f * Tuning.CorpseThrowPerKnockback).Within(0.01f));
            Assert.That(DeathEffects.ThrowPxOf(Tuning, 99999f), Is.EqualTo(Tuning.CorpseThrowMaxPx));
            Npc npc = _world.Npc;
            npc.Pos = npc.PrevPos = new Vec2(npc.Pos.X, Sim.TilePx + 14f);
            _stage.Draw();
            npc.Health = 0f;
            _stage.Draw(new SimEvent(SimEventKind.Death, _world.Big.Id, npc.Id, npc.Pos, new Vec2(0f, -1f), 9999f, key: "thug"));
            for (int i = 0; i < 60; i++)
            {
                _world.Step();
                _stage.Draw();
            }

            string corpse = "corpse";
            SpriteDraw body = _stage.View.Sprites.First(draw => draw.Sprite.Key.Contains(corpse));
            Assert.That(body.Position.Y, Is.GreaterThan(Sim.TilePx - 1f));
        }

        [Test]
        public void EveryShotKicksTheCameraAsHardAsItsWeapon()
        {
            float smg = KickOf("smg", SimEventKind.Shot);
            float pistol = KickOf("pistol", SimEventKind.Shot);
            float shotgun = KickOf("shotgun", SimEventKind.Shot);
            Assert.That(smg, Is.GreaterThan(0f));
            Assert.That(pistol, Is.GreaterThan(smg));
            Assert.That(shotgun, Is.GreaterThan(pistol));
            Assert.That(KickOf("railgun", SimEventKind.Beam), Is.GreaterThan(shotgun));
        }

        private static AttackPlan Aim(Npc npc, Vec2 direction, int targetId, AttackShape shape = AttackShape.Line)
        {
            npc.Brain.Plan = new AttackPlan(npc.Id, targetId, AttackRightKind.Ranged, shape, 1f, 0.3f)
            {
                Origin = npc.Pos, Direction = direction, LengthPx = 600f, HalfWidthPx = 2f, HalfAngle = 0.5f, WindupLeft = 0.5f
            };
            return npc.Brain.Plan;
        }

        private float KickOf(string weapon, SimEventKind kind)
        {
            _stage.Shake.Clear();
            _stage.Draw(new SimEvent(kind, _world.Big.Id, pos: _world.Big.Pos, dir: new Vec2(1f, 0f), key: weapon));
            _stage.Shake.Update(Stage.FrameSeconds);
            return _stage.Shake.Offset.Length;
        }

        private SimEvent HitOn(int target, Vec2 pos, float amount, HitFlags flags, float shield = 0f, Vec2 dir = default)
        {
            return new SimEvent(SimEventKind.Hit, target == _world.Big.Id ? _world.Npc.Id : _world.Big.Id, target, pos, dir, amount, shield,
                flags: flags);
        }

        private int CountText(string text)
        {
            Assert.That(text, Is.Not.Empty);
            return _stage.Plan.Ui.Count(item => string.Equals(item.Content, text, StringComparison.Ordinal));
        }

        private int GroundMarks()
        {
            return _stage.View.Sprites.Count(draw => draw.Layer == SpriteLayer.GroundMark);
        }

        private int Overhead()
        {
            return _stage.View.Sprites.Count(draw => draw.Layer == SpriteLayer.Overhead);
        }
    }
}
