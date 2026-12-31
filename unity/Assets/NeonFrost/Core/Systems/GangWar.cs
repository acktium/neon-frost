using System;
using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Brains;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Systems
{
    /// <summary>
    /// Führt den Bandenkrieg: Zwei Seiten ziehen aufeinander los, treffen nur einander und laufen danach vor der Polizei
    /// davon. Die Brüder dürfen zusehen, mitkämpfen oder weitergehen. Den Ort sucht GangWarSite, den Rest macht GangWarPolice.
    /// </summary>
    internal static class GangWar
    {
        // Aufstellung je Seite: Abstand der Reihen, seitlicher Versatz der zwei Mann einer Reihe, Halt vor der Mitte.
        private const float RowPx = 34f;
        private const float BesidePx = 26f;
        private const float GoalPx = 120f;
        private const float BodyPx = 20f;

        private const string Shooter = "gunner";
        private const string Brawler = "thug";
        private const string CorpGuard = "guard";
        private const string CorpHeavy = "heavy";
        private static readonly IReadOnlyList<string> LeaderAffixes = new[] { "panzer" };

        // Waffe und Munition liegen so weit neben der Kriegskasse, dass man jedes einzeln sieht.
        private const float ChestSidePx = 30f;

        // So weit um ihren Startplatz suchen sie ein Versteck.
        private const float HideoutPx = 700f;

        private const string AlertSound = "alert";
        private const string PaidSound = "mission_done";

        // Faktoren auf die Lautstärke der Klänge zu Beginn und beim Lohn.
        private const float AlertLevel = 1.14f;
        private const float PaidLevel = 1f;

        /// <summary>Ist er der nächste Vorfall? Bestellt geht er allem vor, sonst nur als erster der Ebene.</summary>
        public static bool IsDue(FloorContext c)
        {
            GangWarState war = c.Floor.Gangs.War;
            return war.Phase == GangWarPhase.None
                && (war.EmployerNumber > 0 || war.IsPlanned && c.Floor.Stations.Incident.Count == 0);
        }

        /// <summary>Beginnt ihn; falsch ohne Platz. Ein bestellter wird später noch einmal versucht, ein geplanter entfällt.</summary>
        public static bool TryStart(FloorContext c, IncidentState incident)
        {
            GangState gangs = c.Floor.Gangs;
            GangWarState war = gangs.War;
            if (gangs.CornerList.Count == 0 || !GangWarSite.TryFind(c, out Vec2 site, out Vec2 axis))
            {
                war.IsPlanned = false;
                return false;
            }

            GangTuning tuning = c.Tuning.Gangs;
            GangCorner first = gangs.Find(war.EmployerNumber) ?? gangs.CornerList[0];
            GangCorner second = c.Floor.Number >= tuning.CorpRivalFromFloor ? null : OtherCorner(gangs, first);
            war.Phase = GangWarPhase.Fighting;
            war.Seconds = 0f;
            war.Site = site;
            war.Axis = axis;
            war.BarkLeft = tuning.WarBarkSeconds;
            war.FirstNumber = first.Number;
            war.RivalName = second == null ? c.Content.Texts.All("names.gang_rival")[0] : second.Name;
            war.Street = c.World.Pick(c.Content.Texts.All("names.streets_"
                + Defs.FloorDef.DistrictKeys[(int)c.Floor.Def.District]));
            WorldIncidents.Begin(c, incident, IncidentKind.GangWar, site, tuning.WarMaxSeconds);
            Line(c, incident, first, side: 1);
            Line(c, incident, second, side: 2);
            Vec2 way = site - c.Floor.PlayerList[0].Pos;
            GangCorners.Notice(c, "run.war", first, StationHints.DirectionOf(way));
            c.Emit(new SimEvent(SimEventKind.Sound, 0, pos: site, amount: AlertLevel, key: AlertSound));
            return true;
        }

        public static void Step(FloorContext c, IncidentState incident)
        {
            GangWarState war = c.Floor.Gangs.War;
            war.Seconds += c.Dt;
            if (war.Phase == GangWarPhase.Police)
            {
                GangWarPolice.Step(c, war, incident);
                return;
            }

            GangTuning tuning = c.Tuning.Gangs;
            incident.Left = MathF.Max(0f, tuning.WarMaxSeconds - war.Seconds);
            int first = KeepStanding(c.Floor, war.FirstList);
            int second = KeepStanding(c.Floor, war.SecondList);
            bool isDecided = first == 0 || second == 0;
            war.DecidedSeconds = isDecided ? war.DecidedSeconds + c.Dt : 0f;
            if (war.Seconds >= tuning.WarMaxSeconds || war.DecidedSeconds >= tuning.WarDecidedSeconds)
            {
                Finish(c, war, incident, isWon: first > second);
                return;
            }

            if (!isDecided)
            {
                FightOn(c, war);
                FallUnseen(c, war);
            }
        }

        private static int FallenCreditsOf(FloorContext c)
        {
            return c.World.RangeInt(c.Tuning.Gangs.WarFallenCreditsMin, c.Tuning.Gangs.WarFallenCreditsMax + 1);
        }

        private static int FightersPerSide(FloorContext c)
        {
            GangTuning tuning = c.Tuning.Gangs;
            return tuning.FightersPerSide + (c.Floor.Number >= tuning.SecondFighterFromFloor ? 1 : 0)
                + (c.Floor.Number >= tuning.ThirdFighterFromFloor ? 1 : 0);
        }

        private static GangCorner OtherCorner(GangState gangs, GangCorner first)
        {
            foreach (GangCorner corner in gangs.CornerList)
            {
                if (corner != first)
                {
                    return corner;
                }
            }

            return null;
        }

        // Stellt eine Seite auf; ohne Ecke sind es die Leute des Konzerns.
        private static void Line(FloorContext c, IncidentState incident, GangCorner corner, int side)
        {
            GangTuning tuning = c.Tuning.Gangs;
            GangWarState war = c.Floor.Gangs.War;
            Vec2 outward = war.Axis * (side == 1 ? -1f : 1f);
            var across = new Vec2(-war.Axis.Y, war.Axis.X);
            for (int i = 0; i < FightersPerSide(c); i++)
            {
                Vec2 beside = across * (i % 2 == 0 ? -BesidePx : BesidePx);
                Vec2 start = war.Site + outward * (GangWarSite.StartPx + i / 2 * RowPx) + beside;
                Vec2 goal = war.Site + outward * GoalPx + beside;
                string kind = corner == null ? (i == 0 && c.Floor.Number >= tuning.CorpHeavyFromFloor ? CorpHeavy : CorpGuard)
                    : i % c.Tuning.Gangs.WarShooterEvery == 1 ? Shooter : Brawler;
                var origin = new NpcOrigin(FreeSpot.Near(c.Floor, start, BodyPx));
                Npc npc = Spawner.Spawn(c, kind, origin, corner != null && i == 0 ? LeaderAffixes : null);

                // Ab jetzt ist ihr Platz vor der Mitte: Dorthin gehen sie von selbst.
                npc.Origin = new NpcOrigin(FreeSpot.Near(c.Floor, goal, BodyPx), group: corner == null ? "" : corner.Group);
                npc.Facing = -outward;
                npc.Brain.WarSide = side;
                npc.DamageFactor *= tuning.WarDamageFactor;
                float health = npc.MaxHealth * tuning.WarHealthFactor;
                HealService.Initialize(npc, health, health, npc.Shield, npc.MaxShield);
                (side == 1 ? war.FirstList : war.SecondList).Add(npc.Id);
                incident.MemberList.Add(npc.Id);
            }
        }

        private static int KeepStanding(FloorState floor, List<int> fighters)
        {
            fighters.RemoveAll(id => floor.FindNpc(id)?.IsStanding != true);
            return fighters.Count;
        }

        private static void FightOn(FloorContext c, GangWarState war)
        {
            war.BarkLeft -= c.Dt;
            if (war.BarkLeft > 0f)
            {
                return;
            }

            war.BarkLeft = c.Tuning.Gangs.WarBarkSeconds;
            Npc speaker = c.Floor.FindNpc(c.World.Pick(war.FirstList));
            Barks.TrySay(c, speaker, "barks.gang_war");
            Join(c, war.FirstList, war.SecondList);
            Join(c, war.SecondList, war.FirstList);
        }

        private static void Join(FloorContext c, List<int> fighters, List<int> enemies)
        {
            foreach (int id in fighters)
            {
                Npc npc = c.Floor.FindNpc(id);
                Npc nearest = null;
                float best = c.Tuning.Gangs.WarJoinRangePx;
                foreach (int enemyId in enemies)
                {
                    Npc enemy = c.Floor.FindNpc(enemyId);
                    float distance = Vec2.Distance(npc.Pos, enemy.Pos);
                    nearest = distance < best ? enemy : nearest;
                    best = MathF.Min(best, distance);
                }

                if (nearest != null && npc.Brain.Mood != NpcMood.Combat && !npc.IsAlly)
                {
                    CombatMoves.EnterCombat(c, npc, nearest);
                }
            }
        }

        // Fern der Brüder ruhen die Figuren; damit der Krieg trotzdem weitergeht, fällt ab und zu einer.
        private static void FallUnseen(FloorContext c, GangWarState war)
        {
            GangTuning tuning = c.Tuning.Gangs;
            if (war.Seconds < tuning.WarUnseenDelaySeconds
                || WorldIncidents.DistanceToBrothers(c, war.Site) <= tuning.WarUnseenPx)
            {
                return;
            }

            war.UnseenSeconds += c.Dt;
            if (war.UnseenSeconds < tuning.WarUnseenFallSeconds)
            {
                return;
            }

            war.UnseenSeconds = 0f;
            Npc fallen = c.Floor.FindNpc(c.World.Pick(c.World.Chance(0.5f) ? war.FirstList : war.SecondList));
            AttackDirector.CancelAll(c, fallen.Id);
            LootService.Drop(c, PickupKeys.Credits, fallen.Pos, FallenCreditsOf(c));
            fallen.Removed = true;
        }

        private static void Finish(FloorContext c, GangWarState war, IncidentState incident, bool isWon)
        {
            GangTuning tuning = c.Tuning.Gangs;
            GangCorners.DropLoot(c, war.Site, ChestSidePx, tuning.WarChestCredits + tuning.WarChestCreditsPerFloor * c.Floor.Number);
            GangCorner employer = c.Floor.Gangs.Find(war.EmployerNumber);
            if (employer == null)
            {
                GangCorners.Notice(c, "run.war_over", c.Floor.Gangs.Find(war.FirstNumber));
            }
            else if (isWon)
            {
                int reward = StationGang.Reward(c);
                CreditService.Earn(c, reward, null);
                c.Emit(new SimEvent(SimEventKind.Sound, 0, pos: war.Site, amount: PaidLevel, key: PaidSound));
                GangCorners.Notice(c, "run.war_won", employer, reward);
            }
            else
            {
                GangCorners.Notice(c, "run.war_lost", employer);
            }

            war.Phase = GangWarPhase.Police;
            war.Seconds = 0f;
            RunAway(c, war, war.FirstList);
            RunAway(c, war, war.SecondList);
        }

        // Wer übrig ist, läuft außer Sicht, weg von der Straße, und verschwindet dort (WorldIncidents.LetLeave).
        private static void RunAway(FloorContext c, GangWarState war, List<int> fighters)
        {
            float side = fighters == war.FirstList ? -1f : 1f;
            Vec2 start = war.Site + war.Axis * (side * GangWarSite.StartPx);
            bool isHidden = SpawnSpots.TryFind(c, start, 0f, HideoutPx, c.Tuning.Wanted.PatrolBrotherMinPx, out Vec2 hideout);
            hideout = FreeSpot.Near(c.Floor, isHidden ? hideout : start, BodyPx);
            foreach (int id in fighters)
            {
                Npc npc = c.Floor.FindNpc(id);
                if (npc.IsAlly)
                {
                    continue;
                }

                AttackDirector.CancelAll(c, id);
                npc.Origin = new NpcOrigin(hideout);
                npc.Brain.IsLeavingWar = true;
                npc.Brain.IsProvoked = false;
                npc.Brain.Mood = NpcMood.Calm;
                npc.Brain.TargetId = 0;
                npc.Brain.ThinkLeft = 0f;

                // Der Rückweg rechnet mit dem Tempo einer Streife; sie rennen.
                npc.SpeedPxPerSecond *= c.Tuning.Enemies.FleeSpeedFactor / c.Tuning.Stealth.PatrolSpeedFactor;
                if (c.World.Chance(c.Tuning.Gangs.WarFleeBarkChance))
                {
                    Barks.TrySay(c, npc, "barks.gang_flee");
                }
            }
        }
    }
}
