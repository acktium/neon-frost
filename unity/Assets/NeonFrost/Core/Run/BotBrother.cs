using System;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Interactions;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Run
{
    /// <summary>
    /// Spielt einen Bruder über dieselben Eingaben wie ein Mensch: aufhelfen, kämpfen, ausweichen (BotDodge), Beute holen
    /// (BotLoot), Items benutzen (BotPockets), zum Ziel laufen, benutzen, Aufzug.
    /// Er liest den Zustand, ändert ihn aber nie. Seine Zahlen sind keine Balance, darum stehen sie hier und nicht in den Daten.
    /// </summary>
    internal sealed class BotBrother
    {
        private const float FightRangePx = 420f;
        private const float KeepAwayPx = 190f;
        private const float ShootGoalRangePx = 260f;
        private const float NearGoalPx = 130f;
        private const float WaypointReachedPx = 11f;
        private const float RepathSeconds = 0.6f;
        private const float StuckSeconds = 0.8f;
        private const float SidestepSeconds = 0.35f;
        private const float KeepAwayFromBossPx = 260f;
        private const float UsefulRangeFraction = 0.85f;
        private const float LongestFightSeconds = 14f;
        private const float BlockedShotSeconds = 5f;
        private const int PressEveryTicks = 9;

        private readonly BrotherId brother;
        private int escapeTries;
        private readonly BotRoute route = new BotRoute();
        private readonly BotLoot loot = new BotLoot();
        private int pathIndex;
        private float repathLeft;
        private Vec2 pathGoal;
        private Vec2 lastPos;
        private float slowSeconds;
        private float sidestepLeft;
        private float sidestepSign = 1f;
        private float fightSeconds;
        private float goalShotSeconds;

        public BotBrother(BrotherId brother)
        {
            this.brother = brother;
        }

        /// <summary>Gab es zum letzten Ziel einen Weg?</summary>
        public bool HasPath => route.Exists;

        /// <summary>Beginnt auf einer neuen Ebene ohne altes Wissen.</summary>
        public void Forget()
        {
            route.Clear();
            repathLeft = 0f;
            fightSeconds = 0f;
            slowSeconds = 0f;
            sidestepLeft = 0f;
            loot.Forget();
        }

        /// <summary>Eingabe für genau einen Schritt.</summary>
        /// <param name="isBreakingLoose">Wahr: Es ging lange nichts voran. Kampf und Beute ruhen, er läuft nur zum Ziel.</param>
        public PlayerCommand Think(FloorContext c, in BotGoal goal, bool isBreakingLoose = false)
        {
            PlayerCommand wish = Decide(c, goal, isBreakingLoose);
            Player player = c.Floor.PlayerOf(brother);
            if (player == null || player.IsDowned || player.Mode == PlayerMode.Channeling || player.Interaction.HeldSeconds > 0f)
            {
                return wish;
            }

            Vec2 move = BotDodge.Adjust(c, player, wish.Move, out bool wantsRoll);
            Buttons roll = wantsRoll ? Buttons.Dodge : Buttons.None;
            return new PlayerCommand(move, wish.Aim, wish.AimIsPoint, wish.Held | roll, wish.Pressed | roll);
        }

        private PlayerCommand Decide(FloorContext c, in BotGoal goal, bool isBreakingLoose)
        {
            Player player = c.Floor.PlayerOf(brother);
            if (player == null || player.IsDowned)
            {
                return default;
            }

            if (player.IsHidden)
            {
                // Er versteckt sich nie selbst; steckt er doch in einem Spind, steigt er aus.
                bool isDone = player.Interaction.DoneId != 0;
                return isDone ? default : new PlayerCommand(Vec2.Zero, player.Facing, false, Buttons.Interact, Buttons.None);
            }

            repathLeft -= c.Dt;
            sidestepLeft -= c.Dt;
            NoteSlowness(c, player);
            route.NoteStep(player.Pos);
            bool isPressTick = c.Floor.Tick % PressEveryTicks == 0;
            Npc foeNpc = null;
            Vec2 foe = default;
            bool isFighting = !isBreakingLoose && TryFindFoe(c, player, out foe, out foeNpc);
            Buttons extra = isPressTick
                ? BotPockets.Choose(c, player, foeNpc, Vec2.Distance(foe, player.Pos), fightSeconds)
                : Buttons.None;
            Player fallen = FindFallen(c, player);
            if (fallen != null)
            {
                return Approach(c, player, fallen.Pos, fallen.Id, isPressTick, extra);
            }

            if (isFighting)
            {
                fightSeconds += c.Dt;
                return Fight(player, foe, foeNpc, goal, isPressTick, extra);
            }

            fightSeconds = 0f;
            Pickup found = isBreakingLoose ? null : loot.Find(c, player);
            if (found != null)
            {
                return Approach(c, player, found.Pos, PickupService.IsLoose(found) ? 0 : found.Id, isPressTick, extra);
            }

            if (!goal.Exists)
            {
                return new PlayerCommand(Vec2.Zero, player.Facing, false, extra, extra);
            }

            bool isInReach = Vec2.Distance(player.Pos, goal.Pos) < ShootGoalRangePx && LineOfSight.IsClear(c.Floor, player.Pos, goal.Pos);
            goalShotSeconds = goal.IsShot && isInReach ? goalShotSeconds + c.Dt : 0f;
            bool isBlocked = goalShotSeconds > BlockedShotSeconds && Vec2.Distance(player.Pos, goal.Pos) > c.Floor.Map.TileSize;
            if (goal.IsShot && isInReach && !isBlocked)
            {
                return Attack(player, goal.Pos, Vec2.Zero, isPressTick, extra);
            }

            return Approach(c, player, goal.Pos, goal.IsShot ? 0 : goal.TargetId, isPressTick, extra);
        }

        private static Player FindFallen(FloorContext c, Player player)
        {
            foreach (Player other in c.Floor.PlayerList)
            {
                if (other.Id != player.Id && other.IsDowned)
                {
                    return other;
                }
            }

            return null;
        }

        /// <param name="foe">Die Figur; null, wenn es ein Geschütz ist.</param>
        private static bool TryFindFoe(FloorContext c, Player player, out Vec2 pos, out Npc foe)
        {
            float nearest = FightRangePx;
            pos = default;
            foe = null;
            foreach (Npc npc in c.Floor.NpcList)
            {
                float distance = Vec2.Distance(npc.Pos, player.Pos);
                if (npc.IsStanding && distance < nearest && FactionRules.IsHostileToBrothers(c, npc)
                    && LineOfSight.IsClear(c.Floor, player.Pos, npc.Pos))
                {
                    nearest = distance;
                    pos = npc.Pos;
                    foe = npc;
                }
            }

            foreach (Prop prop in c.Floor.PropList)
            {
                float distance = Vec2.Distance(prop.Pos, player.Pos);
                if (prop.Def.Turret != null && !prop.IsDestroyed && prop.State.OffLeft <= 0f && prop.State.AllyLeft <= 0f
                    && prop.Def.IsDestructible && distance < nearest && LineOfSight.IsClear(c.Floor, player.Pos, prop.Pos))
                {
                    nearest = distance;
                    pos = prop.Pos;
                    foe = null;
                }
            }

            return nearest < FightRangePx;
        }

        // Abstand halten und quer laufen; zieht sich der Kampf, geht es trotzdem weiter zum Ziel.
        private PlayerCommand Fight(Player player, Vec2 foe, Npc foeNpc, in BotGoal goal, bool isPressTick, Buttons extra)
        {
            Vec2 toFoe = foe - player.Pos;
            Vec2 ahead = toFoe.LengthSquared > 0f ? toFoe.Normalized : Vec2.Right;
            var across = new Vec2(-ahead.Y, ahead.X) * (brother == BrotherId.Big ? 1f : -1f) * sidestepSign;
            float range = player.Weapons.Active?.Def.Behavior?.NumberOr("rangePx", FightRangePx) ?? FightRangePx;
            float distance = MathF.Min(foeNpc != null && foeNpc.IsBoss ? KeepAwayFromBossPx : KeepAwayPx, range * UsefulRangeFraction);
            Vec2 move = toFoe.Length < distance ? across - ahead * 0.6f
                : toFoe.Length > range * UsefulRangeFraction ? across * 0.5f + ahead
                : across;
            bool isGoalInFight = goal.IsShot && foeNpc != null && goal.TargetId == foeNpc.Id;
            if (fightSeconds > LongestFightSeconds && !isGoalInFight && goal.Exists && pathIndex < route.Points.Count)
            {
                move = route.Points[pathIndex] - player.Pos;
            }

            if (slowSeconds > StuckSeconds)
            {
                sidestepSign = -sidestepSign;
                slowSeconds = 0f;
            }

            return Attack(player, foe, move, isPressTick, extra);
        }

        private static PlayerCommand Attack(Player player, Vec2 aim, Vec2 move, bool isPressTick, Buttons extra)
        {
            WeaponSlot gun = player.Weapons.Active;
            if (gun == null || gun.Magazine <= 0 && !gun.HasReserve)
            {
                // Leer: andere Waffe, und ohne eine zweite hin zum Ziel und zuschlagen.
                Buttons other = Buttons.Melee | extra;
                foreach (WeaponSlot slot in player.Weapons.Guns)
                {
                    other = slot.Magazine > 0 || slot.HasReserve ? Buttons.SwitchGun | extra : other;
                }

                return new PlayerCommand(aim - player.Pos, aim, true, other, isPressTick ? other : Buttons.None);
            }

            Buttons pressed = isPressTick ? Buttons.Fire | extra : Buttons.None;
            return new PlayerCommand(move, aim, true, Buttons.Fire | extra, pressed);
        }

        private PlayerCommand Approach(FloorContext c, Player player, Vec2 goal, int targetId, bool isPressTick, Buttons extra)
        {
            if (repathLeft <= 0f || Vec2.Distance(goal, pathGoal) > c.Floor.Map.TileSize)
            {
                repathLeft = RepathSeconds;
                pathGoal = goal;
                pathIndex = 0;
                route.Find(c, player, goal);
                if (!route.Exists)
                {
                    route.FindFromNook(c, player, goal);
                }

                escapeTries = route.Exists ? 0 : escapeTries + 1;
            }

            if (route.LockedDoor != null)
            {
                goal = BotRoute.CenterOf(c, route.LockedDoor);
                targetId = route.LockedDoor.Id;
            }

            // Dieselbe Frage wie Anzeige und Ausführung: Nur wenn die Taste das Richtige täte, wird sie gedrückt.
            // Steht etwas Kostenloses davor (ein Terminal vor dem Mainframe), wird erst das benutzt. Eine Waffe am Boden zählt
            // nicht, er tauschte sie sonst endlos gegen die in der Hand; um sie geht er seitlich herum.
            InteractionTarget target = default;
            bool isFound = targetId != 0 && InteractionList.TryFind(c, player, out target);
            bool isNear = Vec2.Distance(player.Pos, goal) < NearGoalPx;
            bool isCovered = isFound && isNear && target.Id != targetId && c.Floor.FindPickup(target.Id) != null;
            // Verstecke und Lampen sind keine Hindernisse; er lässt sie links liegen.
            bool isAside = isFound && (target.Interaction is HideoutInteraction || target.Interaction is LampInteraction);
            bool isUsable = isFound && !isAside && !isCovered && target.Refusal.Length == 0
                && (target.Id == targetId || target.PriceCredits == 0 && isNear);
            sidestepLeft = isCovered ? SidestepSeconds : sidestepLeft;
            if (isUsable || player.Interaction.HeldSeconds > 0f)
            {
                return new PlayerCommand(Vec2.Zero, goal, true, Buttons.Interact, isPressTick ? Buttons.Interact : Buttons.None);
            }

            // Ohne Weg aus einer engen Lücke heraus: reihum in jede Richtung, wie ein Mensch, der hängt.
            Vec2 move = !route.Exists && BotRoute.IsWedged(c, player.Pos) ? Vec2.FromAngle(escapeTries * MathUtil.Pi * 0.25f)
                : MoveAlong(player, goal);
            return new PlayerCommand(move, player.Pos + move * 100f, true, extra, extra);
        }

        private Vec2 MoveAlong(Player player, Vec2 goal)
        {
            while (pathIndex < route.Points.Count - 1 && Vec2.Distance(route.Points[pathIndex], player.Pos) < WaypointReachedPx)
            {
                pathIndex++;
            }

            if (pathIndex >= route.Points.Count || Vec2.Distance(player.Pos, goal) < WaypointReachedPx)
            {
                return Vec2.Zero;
            }

            // Am Ende des Weges steht ein großes Ding vielleicht noch zu weit weg; das letzte Stück geht es geradeaus.
            bool isAtEnd = pathIndex == route.Points.Count - 1 && Vec2.Distance(route.Points[pathIndex], player.Pos) < WaypointReachedPx;
            Vec2 ahead = (isAtEnd ? goal : route.Points[pathIndex]) - player.Pos;
            if (slowSeconds > StuckSeconds)
            {
                slowSeconds = 0f;
                sidestepLeft = SidestepSeconds;
                sidestepSign = -sidestepSign;
            }

            Vec2 move = ahead.LengthSquared > 0f ? ahead.Normalized : Vec2.Zero;
            return sidestepLeft > 0f ? new Vec2(-move.Y, move.X) * sidestepSign : move;
        }

        private void NoteSlowness(FloorContext c, Player player)
        {
            float speed = Vec2.Distance(player.Pos, lastPos) / c.Dt;
            lastPos = player.Pos;
            slowSeconds = speed < player.Class.SpeedPxPerSecond * 0.2f ? slowSeconds + c.Dt : 0f;
        }
    }

    /// <summary>Beschreibt, wohin die Brüder gerade wollen.</summary>
    internal readonly struct BotGoal
    {
        public readonly bool Exists;
        public readonly Vec2 Pos;

        /// <summary>Kennung von Figur oder Ding, das benutzt werden soll; 0 beim Aufzug.</summary>
        public readonly int TargetId;

        /// <summary>Beschießen statt benutzen.</summary>
        public readonly bool IsShot;

        public BotGoal(Vec2 pos, int targetId, bool isShot)
        {
            Exists = true;
            Pos = pos;
            TargetId = targetId;
            IsShot = isShot;
        }
    }
}
