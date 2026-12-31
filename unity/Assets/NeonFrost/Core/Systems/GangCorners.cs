using System;
using NeonFrost.Core.Api;
using NeonFrost.Core.Brains;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Defs.Tuning;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;

namespace NeonFrost.Core.Systems
{
    /// <summary>
    /// Führt die Gang-Ecken: Wer ihr Revier betritt, wird erst gewarnt und erst dann angegriffen. Weggehen, reden oder zahlen
    /// hilft; wer einen von ihnen angreift, hat alle gegen sich. WorldEventSystem ruft es in jedem Schritt.
    /// </summary>
    internal static class GangCorners
    {
        // Eigener Zweig des Zufalls, damit der Wurf für den Krieg keinen anderen der Ebene verschiebt.
        private const ulong WarStream = 31UL;

        private const string AlertSound = "alert";

        // Faktor auf die Lautstärke der Warnung: hörbar, aber leiser als ein echter Alarm.
        private const float AlertLevel = 0.76f;

        // Kasse, Waffe und Munition liegen so weit um das Fass herum, dass man jedes einzeln sieht.
        private const float TreasuryBelowPx = 40f;
        private const float TreasurySidePx = 34f;

        /// <summary>Legt beim Bau der Ebene die Ecken an, die Mitglieder haben.</summary>
        public static void Prepare(FloorContext c)
        {
            GangState gangs = c.Floor.Gangs;
            foreach (LevelZone zone in c.Floor.Level.Zones)
            {
                if (zone.Kind != ZoneKind.GangTerritory)
                {
                    continue;
                }

                var corner = new GangCorner(gangs.CornerList.Count + 1, zone, c.Tuning.Gangs.TerritoryRadiusPx);
                if (NearestMember(c, corner, zone.Position, onlyCalm: false) != null)
                {
                    gangs.CornerList.Add(corner);
                }
            }

            gangs.War.IsPlanned = gangs.CornerList.Count > 0 && c.World.Fork(WarStream).Chance(c.Tuning.Gangs.WarChance);
        }

        public static void Step(FloorContext c)
        {
            foreach (GangCorner corner in c.Floor.Gangs.CornerList)
            {
                if (!corner.IsWiped)
                {
                    Step(c, corner);
                }
            }
        }

        /// <summary>Beendet eine Warnung und gibt Zeit zum Reden.</summary>
        public static void Listen(FloorContext c, GangCorner corner)
        {
            corner.Mood = corner.Mood == GangMood.Warning ? GangMood.Neutral : corner.Mood;
            corner.WarnLeft = 0f;
            corner.PauseLeft = MathF.Max(corner.PauseLeft, c.Tuning.Gangs.TalkPauseSeconds);
        }

        /// <summary>Meldung, in der die Gang vorkommt: Die Anzeige setzt Namen, Gegner, Straße und Zahl ein.</summary>
        public static void Notice(FloorContext c, string key, GangCorner corner, int number = 0, int importance = 2)
        {
            c.Emit(new SimEvent(SimEventKind.Notice, 0, corner.Number, amount: importance, amount2: number, key: key));
        }

        /// <summary>Gehört diese Figur zur Ecke selbst und nicht nur zu ihren Leuten im Krieg?</summary>
        public static bool IsMember(GangCorner corner, Npc npc)
        {
            return npc.Origin.Key.Length > 0 && string.Equals(npc.Origin.Group, corner.Group, StringComparison.Ordinal);
        }

        private static void Step(FloorContext c, GangCorner corner)
        {
            Npc standing = NearestMember(c, corner, corner.Center, onlyCalm: false);
            if (standing == null)
            {
                Wipe(c, corner);
                return;
            }

            if (corner.Mood != GangMood.Hostile && FindAttacked(c, corner) is Npc attacked)
            {
                TurnHostile(c, corner, attacked.Pos);
                return;
            }

            Hint(c, corner);
            corner.PauseLeft = MathF.Max(0f, corner.PauseLeft - c.Dt);
            if (corner.Mood == GangMood.Neutral && corner.PauseLeft <= 0f
                && FindBrother(c, corner.Center, corner.RadiusPx, onlyVisible: true) is Player intruder)
            {
                Warn(c, corner, intruder);
            }
            else if (corner.Mood == GangMood.Warning)
            {
                CountDown(c, corner);
            }
        }

        private static void Hint(FloorContext c, GangCorner corner)
        {
            if (!corner.IsHinted && corner.Mood == GangMood.Neutral
                && FindBrother(c, corner.Center, c.Tuning.Gangs.HintDistancePx, onlyVisible: false) != null)
            {
                corner.IsHinted = true;
                Notice(c, "run.gang_hint", corner, importance: 1);
            }
        }

        private static void Warn(FloorContext c, GangCorner corner, Player intruder)
        {
            GangTuning tuning = c.Tuning.Gangs;
            corner.Mood = GangMood.Warning;
            corner.WarnLeft = tuning.WarningSeconds;
            Speak(c, corner, intruder.Pos, "barks.gang_warn");
            Notice(c, "run.gang_warn", corner, (int)MathF.Ceiling(tuning.WarningSeconds));
            c.Emit(new SimEvent(SimEventKind.Sound, 0, pos: corner.Center, amount: AlertLevel, key: AlertSound));
        }

        private static void CountDown(FloorContext c, GangCorner corner)
        {
            GangTuning tuning = c.Tuning.Gangs;
            Player intruder = FindBrother(c, corner.Center, corner.RadiusPx + tuning.WarningLeaveExtraPx, onlyVisible: true);
            if (intruder == null)
            {
                corner.Mood = GangMood.Neutral;
                corner.PauseLeft = tuning.WarningPauseSeconds;
                corner.WarnLeft = 0f;
                Speak(c, corner, corner.Center, "barks.gang_ok");
                return;
            }

            FaceIntruder(c, corner, intruder);
            corner.WarnLeft -= c.Dt;
            if (corner.WarnLeft <= 0f)
            {
                TurnHostile(c, corner, intruder.Pos);
            }
        }

        private static void TurnHostile(FloorContext c, GangCorner corner, Vec2 seenPos)
        {
            bool isBetrayed = corner.Mood == GangMood.Friendly;
            corner.Mood = GangMood.Hostile;
            corner.WarnLeft = 0f;
            Speak(c, corner, seenPos, "barks.gang_attack");
            if (FindBrother(c, corner.Center, c.Tuning.Gangs.AttackNoticePx, onlyVisible: false) != null)
            {
                Notice(c, isBetrayed ? "run.gang_betrayed" : "run.gang_attack", corner);
            }

            foreach (Npc npc in c.Floor.NpcList)
            {
                if (npc.IsStanding && !npc.IsAlly && GangRules.CornerOf(c, npc) == corner)
                {
                    AlarmCalls.Alert(c, npc, seenPos);
                }
            }
        }

        // Die Kasse gibt es genau einmal, gleich wer die Gang ausgelöscht hat.
        private static void Wipe(FloorContext c, GangCorner corner)
        {
            GangTuning tuning = c.Tuning.Gangs;
            corner.IsWiped = true;
            corner.WarnLeft = 0f;
            int credits = tuning.TreasuryCredits + tuning.TreasuryCreditsPerFloor * c.Floor.Number;
            DropLoot(c, corner.Center + new Vec2(0f, TreasuryBelowPx), TreasurySidePx, credits);
            Notice(c, "run.gang_wiped", corner);
        }

        /// <summary>Legt Credits hin, daneben eine einfache Waffe und Munition.</summary>
        public static void DropLoot(FloorContext c, Vec2 pos, float sidePx, int credits)
        {
            LootService.Drop(c, PickupKeys.Credits, pos, credits);
            LootService.Drop(c, PickupKeys.Ammo, pos + new Vec2(-sidePx, 0f));
            if (LootRolls.PickGun(c, c.Loot, 1) is WeaponDef gun)
            {
                LootService.Drop(c, gun.Id, pos + new Vec2(sidePx, 0f));
            }
        }

        /// <summary>
        /// Wen von ihnen die Brüder angegriffen haben; null, wenn keinen. Ein lautloser Tod zählt erst, wenn ihn jemand sieht.
        /// </summary>
        private static Npc FindAttacked(FloorContext c, GangCorner corner)
        {
            Npc fallen = null;
            bool isAlerted = false;
            foreach (Npc npc in c.Floor.NpcList)
            {
                if (npc.IsAlly || GangRules.CornerOf(c, npc) != corner)
                {
                    continue;
                }

                if (npc.IsStanding && npc.Brain.IsProvoked)
                {
                    return npc;
                }

                isAlerted |= npc.IsStanding && npc.Brain.IsAlerted;
                fallen = !npc.IsStanding && c.Floor.FindActor(npc.KilledBy) is Player ? npc : fallen;
            }

            return isAlerted ? fallen : null;
        }

        private static void Speak(FloorContext c, GangCorner corner, Vec2 towards, string group)
        {
            Npc speaker = NearestMember(c, corner, towards, onlyCalm: true);
            if (speaker != null)
            {
                // Der Boss droht nicht, er fragt.
                bool isBossAsking = speaker.Origin.Role == SpawnRole.GangLeader && corner.Mood == GangMood.Warning;
                Barks.TrySay(c, speaker, isBossAsking ? "barks.gang_boss" : group);
            }
        }

        private static void FaceIntruder(FloorContext c, GangCorner corner, Player intruder)
        {
            foreach (Npc npc in c.Floor.NpcList)
            {
                if (npc.IsStanding && npc.Brain.Mood == NpcMood.Calm && !npc.Status.IsDisabled && IsMember(corner, npc))
                {
                    CombatMoves.Face(npc, intruder.Pos);
                }
            }
        }

        private static Npc NearestMember(FloorContext c, GangCorner corner, Vec2 pos, bool onlyCalm)
        {
            Npc best = null;
            float nearest = float.MaxValue;
            foreach (Npc npc in c.Floor.NpcList)
            {
                float distance = Vec2.Distance(npc.Pos, pos);
                if (npc.IsStanding && distance < nearest && IsMember(corner, npc)
                    && (!onlyCalm || npc.Brain.Mood != NpcMood.Combat && !npc.Status.IsDisabled))
                {
                    best = npc;
                    nearest = distance;
                }
            }

            return best;
        }

        private static Player FindBrother(FloorContext c, Vec2 pos, float range, bool onlyVisible)
        {
            Player best = null;
            float nearest = range;
            foreach (Player player in c.Floor.PlayerList)
            {
                float distance = Vec2.Distance(player.Pos, pos);
                if (distance < nearest && player.IsStanding && !(onlyVisible && (player.Ability.IsCloaked || player.IsHidden)))
                {
                    best = player;
                    nearest = distance;
                }
            }

            return best;
        }
    }
}
