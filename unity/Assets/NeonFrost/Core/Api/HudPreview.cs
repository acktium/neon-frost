using NeonFrost.Core.Brains;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Run;
using NeonFrost.Core.Systems;
using NeonFrost.Core.Weapons;

namespace NeonFrost.Core.Api
{
    /// <summary>Nennt, was geschieht, wenn alle Brüder am Boden liegen.</summary>
    public enum DefeatOutcome
    {
        /// <summary>Ein Klon-Chip stellt beide wieder auf.</summary>
        Chip,

        /// <summary>Eine Ebene zurück und Credits verloren.</summary>
        Setback,

        /// <summary>Der Lauf ist zu Ende.</summary>
        End
    }

    /// <summary>Beschreibt für die Anzeige die Folge einer Niederlage, bevor sie eintritt.</summary>
    public readonly struct DefeatPreview
    {
        public readonly DefeatOutcome Outcome;

        /// <summary>Sekunden, bis es geschieht, falls niemand aufsteht.</summary>
        public readonly float SecondsLeft;

        /// <summary>Klon-Chips, die danach noch da sind.</summary>
        public readonly int ChipsAfter;

        /// <summary>Credits, die ein Rückfall kostet.</summary>
        public readonly int CreditsLost;

        internal DefeatPreview(DefeatOutcome outcome, float secondsLeft, int chipsAfter, int creditsLost)
        {
            Outcome = outcome;
            SecondsLeft = secondsLeft;
            ChipsAfter = chipsAfter;
            CreditsLost = creditsLost;
        }
    }

    /// <summary>Beschreibt für die Anzeige, worauf der Aufzug gerade wartet.</summary>
    public readonly struct ElevatorPreview
    {
        /// <summary>Hauptaufträge, die noch offen sind; solange ist der Aufzug zu.</summary>
        public readonly int OpenJobs;

        /// <summary>Stehende Brüder im Aufzug.</summary>
        public readonly int Inside;

        /// <summary>Stehender Bruder außerhalb oder null.</summary>
        public readonly Player Missing;

        /// <summary>Liegender Bruder oder null; ohne ihn fährt der Aufzug nicht.</summary>
        public readonly Player Downed;

        /// <summary>Sekunden bis zur Abfahrt, wenn alle drin bleiben.</summary>
        public readonly float SecondsLeft;

        /// <summary>Wie viel der Wartezeit um ist, 0 bis 1.</summary>
        public readonly float Fraction;

        /// <summary>Wahr, wenn jemand so nah ist, dass ihn der Aufzug etwas angeht.</summary>
        public readonly bool IsSomeoneClose;

        internal ElevatorPreview(int openJobs, int inside, Player missing, Player downed, float secondsLeft, float fraction,
            bool isSomeoneClose)
        {
            OpenJobs = openJobs;
            Inside = inside;
            Missing = missing;
            Downed = downed;
            SecondsLeft = secondsLeft;
            Fraction = fraction;
            IsSomeoneClose = isSomeoneClose;
        }
    }

    /// <summary>
    /// Beantwortet Fragen des HUDs, die Preview noch nicht kennt: Anteile statt Sekunden, Folgen, Lohn. Ändert nie etwas.
    /// Alle Funktionen brauchen eine Ebene (GameSession.Floor nicht null).
    /// </summary>
    public static class HudPreview
    {
        /// <summary>
        /// Ladung der Waffe in der Hand, 0 bis 1; bei 1 fällt der Schuss. Was nur einmal anlaufen muss, steht danach auf 0.
        /// </summary>
        public static float ChargeFraction(GameSession session, Player player)
        {
            Attack attack = AttackOf(session, player);
            float share = attack == null ? 0f : Share(player.Weapons.Charge, attack.ChargeSeconds);
            return share >= 1f && !attack.ChargesEveryShot ? 0f : share;
        }

        /// <summary>Hitze der Nahkampfwaffe, 0 bis 1; bei 1 beginnt die Sperre.</summary>
        public static float HeatFraction(GameSession session, Player player)
        {
            Attack attack = MeleeAttackOf(session, player);
            return attack == null ? 0f : Share(player.Weapons.Heat, attack.HeatSeconds);
        }

        /// <summary>Rest der Sperre nach einer Überhitzung, 1 bis 0.</summary>
        public static float HeatLockFraction(GameSession session, Player player)
        {
            Attack attack = MeleeAttackOf(session, player);
            return attack == null ? 0f : Share(player.Weapons.HeatLock, attack.HeatLockSeconds);
        }

        /// <summary>Was geschieht, wenn alle liegen bleiben.</summary>
        public static DefeatPreview Defeat(GameSession session)
        {
            RunState run = session.Run;
            float left = System.MathF.Max(0f,
                session.Content.Tuning.Revive.ChipDelaySeconds - session.Floor.Defeat.AllDownSeconds);
            if (run.Chips > 0)
            {
                return new DefeatPreview(DefeatOutcome.Chip, left, run.Chips - 1, 0);
            }

            return Setback.IsAllowed(session.Content.Tuning, run)
                ? new DefeatPreview(DefeatOutcome.Setback, left, 0, run.Credits - Setback.CreditsAfter(session.Content.Tuning, run.Credits))
                : new DefeatPreview(DefeatOutcome.End, left, 0, 0);
        }

        /// <summary>Wie oft dieser Lauf noch zurückfallen darf.</summary>
        public static int SetbacksLeft(GameSession session)
        {
            return System.Math.Max(0, session.Content.Tuning.Run.MaxSetbacks - session.Run.Setbacks);
        }

        /// <summary>Sieht gerade ein Polizist einen gesuchten Bruder? Dann läuft die Fahndung nicht ab.</summary>
        public static bool IsSeenByPolice(GameSession session)
        {
            return session.Floor.Police.IsSeeingBrothers;
        }

        /// <summary>Lohn eines offenen Auftrags in Credits, ohne den Bonus für die leise Lösung.</summary>
        public static int RewardOf(FloorState floor, Objective objective)
        {
            return ObjectiveSystem.RewardOf(objective.Def, floor.Number);
        }

        /// <summary>Lebende Helfer, die diesen Boss schützen.</summary>
        public static int GuardsOf(FloorState floor, Npc boss)
        {
            int count = 0;
            foreach (Npc npc in floor.Npcs)
            {
                count += npc.IsStanding && npc.Brain.BossId == boss.Id && npc.Brain.BossGuardFactor < 1f ? 1 : 0;
            }

            return count;
        }

        /// <summary>Worauf der Aufzug wartet; gezählt wird wie in ElevatorSystem.</summary>
        public static ElevatorPreview Elevator(FloorState floor)
        {
            int open = 0;
            foreach (Objective objective in floor.Objectives)
            {
                open += !objective.IsResolved && !objective.Def.IsSide ? 1 : 0;
            }

            PropInteractionDef def = floor.FindProp(floor.Elevator.PropId)?.Def.Interaction;
            float radius = def == null ? 0f : def.RadiusPx;
            float hold = def == null ? 0f : def.HoldSeconds;
            int inside = 0;
            bool isClose = false;
            Player missing = null;
            Player downed = null;
            foreach (Player player in floor.Players)
            {
                float distance = Vec2.Distance(player.Pos, floor.Elevator.Pos);
                isClose |= !player.IsDowned && distance <= radius * 2f;
                if (player.IsDowned)
                {
                    downed = player;
                }
                else if (distance <= radius && !player.IsHidden)
                {
                    inside++;
                }
                else
                {
                    missing = player;
                }
            }

            float held = floor.Elevator.HeldSeconds;
            return new ElevatorPreview(open, inside, missing, downed, System.MathF.Max(0f, hold - held), Share(held, hold), isClose);
        }

        private static float Share(float part, float whole)
        {
            return whole > 0f ? MathUtil.Clamp01(part / whole) : 0f;
        }

        private static Attack AttackOf(GameSession session, Player player)
        {
            WeaponSlot gun = player.Weapons.Active;
            return gun == null ? null : session.Context.Blocks.Weapon(gun.Def.Id).Attack;
        }

        private static Attack MeleeAttackOf(GameSession session, Player player)
        {
            WeaponDef melee = player.Weapons.Melee;
            return melee == null ? null : session.Context.Blocks.Weapon(melee.Id).Attack;
        }
    }
}
