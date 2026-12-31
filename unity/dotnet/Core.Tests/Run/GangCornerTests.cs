using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Interactions;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;
using NeonFrost.Core.Tests.Support;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Run
{
    /// <summary>Prüft Gang-Ecken auf echten Karten: warnen, verlassen, bleiben, reden, zahlen, angreifen, auslöschen.</summary>
    public sealed class GangCornerTests
    {
        [Test]
        public void EveryOutdoorFloorWithTerritoriesHasTwoNeutralCorners([Values(1, 3, 5, 7, 8)] int floor)
        {
            GameSession session = StreetWorlds.Start(floor);
            Assert.That(session.Floor.Gangs.Corners, Has.Count.EqualTo(2));
            foreach (Npc npc in session.Floor.Npcs.Where(npc => npc.Origin.Group.Length > 0))
            {
                Assert.That(FactionRules.IsHostileToBrothers(session.Context, npc), Is.False, npc.Origin.Key);
            }
        }

        [Test]
        public void EnteringTheTerritoryWarnsFirst()
        {
            GameSession session = StreetWorlds.Start(3);
            GangCorner corner = session.Floor.Gangs.Corners[0];
            GoTo(session, corner, 0.9f);
            int warned = 0;
            StreetWorlds.Run(session, 2f, () => warned += Count(session, "run.gang_warn"));
            Assert.That(warned, Is.EqualTo(1));
            Assert.That(corner.Mood, Is.EqualTo(GangMood.Warning));
            Assert.That(Members(session, corner).Any(npc => npc.Brain.Mood == NpcMood.Combat), Is.False);
        }

        [Test]
        public void LeavingInTimeKeepsThePeaceAndPausesTheWarning()
        {
            GameSession session = StreetWorlds.Start(3);
            GangTuning tuning = session.Context.Tuning.Gangs;
            GangCorner corner = session.Floor.Gangs.Corners[0];
            GoTo(session, corner, 0.9f);
            StreetWorlds.Run(session, 1f);
            StreetWorlds.MoveBrothers(session, session.Floor.Level.BigStart);
            StreetWorlds.Run(session, 0.1f);
            Assert.That(corner.Mood, Is.EqualTo(GangMood.Neutral));
            GoTo(session, corner, 0.9f);
            StreetWorlds.Run(session, tuning.WarningPauseSeconds * 0.8f);
            Assert.That(corner.Mood, Is.EqualTo(GangMood.Neutral), "Direkt danach ist Schonzeit.");
            StreetWorlds.Run(session, tuning.WarningPauseSeconds * 0.4f);
            Assert.That(corner.Mood, Is.EqualTo(GangMood.Warning));
        }

        [Test]
        public void StayingTurnsTheWholeCornerButNotTheOtherOne()
        {
            GameSession session = StreetWorlds.Start(3);
            GangCorner corner = session.Floor.Gangs.Corners[0];
            GoTo(session, corner, 0.9f);
            StreetWorlds.Run(session, session.Context.Tuning.Gangs.WarningSeconds + 0.5f);
            Assert.That(corner.Mood, Is.EqualTo(GangMood.Hostile));
            Assert.That(Members(session, corner).All(npc => FactionRules.IsHostileToBrothers(session.Context, npc)), Is.True);
            StreetWorlds.Run(session, 10f);
            GangCorner other = session.Floor.Gangs.Corners[1];
            Assert.That(other.Mood, Is.EqualTo(GangMood.Neutral));
            Assert.That(Members(session, other).Any(npc => FactionRules.IsHostileToBrothers(session.Context, npc)), Is.False);
        }

        [Test]
        public void HittingOneTurnsAllOfThem()
        {
            GameSession session = StreetWorlds.Start(1);
            GangCorner corner = session.Floor.Gangs.Corners[0];
            corner.Mood = GangMood.Friendly;
            Members(session, corner)[0].Brain.IsProvoked = true;
            StreetWorlds.Run(session, 0.1f);
            Assert.That(corner.Mood, Is.EqualTo(GangMood.Hostile));
        }

        [Test]
        public void ACloakedBrotherIsNotWarned()
        {
            GameSession session = StreetWorlds.Start(3);
            GangCorner corner = session.Floor.Gangs.Corners[0];
            foreach (Player player in session.Floor.Players)
            {
                player.Ability.CloakLeft = 100f;
            }

            GoTo(session, corner, 0.9f);
            StreetWorlds.Run(session, 1f);
            Assert.That(corner.Mood, Is.EqualTo(GangMood.Neutral));
        }

        [Test]
        public void TalkingStopsTheWarningAndTheBossTakesTheToll()
        {
            GameSession session = StreetWorlds.Start(3);
            FloorContext c = session.Context;
            c.Floor.Gangs.War.Phase = GangWarPhase.Over;
            c.Run.Credits = 1000;
            GangCorner corner = c.Floor.Gangs.Corners[0];
            GoTo(session, corner, 0.9f);
            StreetWorlds.Run(session, 1f);
            Npc member = Members(session, corner).First(npc => npc.Origin.Role != SpawnRole.GangLeader);
            Talk(session, member, out InteractionTarget talk);
            Assert.That(talk.TextKey, Is.EqualTo("stations.talk"));
            Assert.That(corner.Mood, Is.EqualTo(GangMood.Neutral));
            Assert.That(corner.PauseLeft, Is.EqualTo(c.Tuning.Gangs.TalkPauseSeconds));
            Assert.That(c.Run.Credits, Is.EqualTo(1000));

            Talk(session, Leader(session, corner), out InteractionTarget toll);
            int price = c.Tuning.Gangs.TollCredits + c.Tuning.Gangs.TollCreditsPerFloor * 3;
            Assert.That(toll.PriceCredits, Is.EqualTo(price));
            Assert.That(c.Run.Credits, Is.EqualTo(1000 - price));
            Assert.That(corner.Mood, Is.EqualTo(GangMood.Friendly));
            StreetWorlds.Run(session, 20f);
            Assert.That(corner.Mood, Is.EqualTo(GangMood.Friendly), "Bezahlt gilt für die ganze Ebene.");
        }

        [Test]
        public void TollWithoutMoneyIsRefused()
        {
            GameSession session = StreetWorlds.Start(3);
            session.Context.Floor.Gangs.War.Phase = GangWarPhase.Over;
            session.Context.Run.Credits = 10;
            GangCorner corner = session.Floor.Gangs.Corners[0];
            Talk(session, Leader(session, corner), out InteractionTarget toll);
            Assert.That(toll.Refusal, Is.EqualTo("stations.no_credits"));
            Assert.That(corner.Mood, Is.EqualTo(GangMood.Neutral));
            Assert.That(session.Context.Run.Credits, Is.EqualTo(10));
        }

        [Test]
        public void AWipedGangLeavesItsTreasuryOnce()
        {
            GameSession session = StreetWorlds.Start(3);
            FloorContext c = session.Context;
            GangCorner corner = c.Floor.Gangs.Corners[0];
            foreach (Npc npc in Members(session, corner))
            {
                npc.Removed = true;
            }

            StreetWorlds.Run(session, 1f);
            Assert.That(corner.IsWiped, Is.True);
            Pickup[] near = c.Floor.Pickups.Where(pickup => Vec2.Distance(pickup.Pos, corner.Center) < 120f).ToArray();
            int credits = c.Tuning.Gangs.TreasuryCredits + c.Tuning.Gangs.TreasuryCreditsPerFloor * 3;
            Assert.That(near.Count(pickup => pickup.Item == PickupKeys.Credits && pickup.Amount == credits), Is.EqualTo(1));
            Assert.That(near.Any(pickup => pickup.Item == PickupKeys.Ammo), Is.True);
            Assert.That(near.Any(pickup => c.Content.Weapons.Contains(pickup.Item)), Is.True);
        }

        private static void Talk(GameSession session, Npc npc, out InteractionTarget target)
        {
            Player player = session.Floor.Players[0];
            MotionService.Teleport(player, npc.Pos + new Vec2(1f, 0f));
            var talk = new PersonInteraction();
            Assert.That(talk.TryFind(session.Context, player, out target), Is.True);
            Assert.That(target.Id, Is.EqualTo(npc.Id));
            talk.Complete(session.Context, player, target);
        }

        private static Npc[] Members(GameSession session, GangCorner corner)
        {
            return session.Floor.Npcs.Where(npc => npc.Origin.Group == corner.Group).ToArray();
        }

        private static Npc Leader(GameSession session, GangCorner corner)
        {
            return Members(session, corner).Single(npc => npc.Origin.Role == SpawnRole.GangLeader);
        }

        private static void GoTo(GameSession session, GangCorner corner, float radiusShare)
        {
            StreetWorlds.MoveBrothers(session, StreetWorlds.FreeAround(session, corner.Center, corner.RadiusPx * radiusShare));
        }

        private static int Count(GameSession session, string key)
        {
            return session.Context.Events.Count(happened => happened.Kind == SimEventKind.Notice && happened.Key == key);
        }
    }

    /// <summary>Echte Straßenkarten für Gangs, Krieg und Verkehr.</summary>
    internal static class StreetWorlds
    {
        public static GameSession Start(int floor, ulong seed = 3)
        {
            return GameSession.StartRun(TestContent.Real, new RunSetup(seed, "tank", "runner", startFloor: floor));
        }

        /// <summary>Rechnet Schritte, in denen die Brüder nichts tun und nichts abbekommen.</summary>
        public static void Run(GameSession session, float seconds, System.Action afterStep = null)
        {
            for (int i = 0; i < seconds * Sim.TickRate; i++)
            {
                foreach (Player player in session.Floor.Players)
                {
                    player.InvulnerableLeft = 1f;
                }

                session.Step(default);
                afterStep?.Invoke();
            }
        }

        public static void MoveBrothers(GameSession session, Vec2 pos)
        {
            foreach (Player player in session.Floor.Players)
            {
                MotionService.Teleport(player, pos);
            }
        }

        public static Vec2 FreeAround(GameSession session, Vec2 center, float distance)
        {
            for (int i = 0; i < 36; i++)
            {
                Vec2 spot = center + Vec2.FromAngle(i * MathUtil.TwoPi / 36f, distance);
                if (WeatherLightning.IsOpenSky(session.Floor, spot) && NeonFrost.Core.World.Collision.IsFree(session.Floor, spot, 16f))
                {
                    return spot;
                }
            }

            Assert.Fail("Kein freier Platz.");
            return default;
        }
    }
}
