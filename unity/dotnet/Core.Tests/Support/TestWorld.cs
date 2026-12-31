using System;
using System.Collections.Generic;
using System.Linq;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Registry;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Tests.Support
{
    /// <summary>
    /// Eine kleine Ebene aus einer Zeichenkarte (Legende in TestMap), gebaut wie im Spiel, samt Zugriff auf FloorContext.
    /// Kai und Milo spielen mit, wenn A und B auf der Karte stehen. Die Schutzzeit vom Ebenenbeginn ist schon vorbei.
    /// </summary>
    internal sealed class TestWorld
    {
        private readonly TestMap map;
        private readonly List<SimEvent> stepEvents = new List<SimEvent>();
        private readonly List<SimEvent> allEvents = new List<SimEvent>();

        /// <param name="floor">Nummer der Ebene; sie bestimmt Gegnerstärke, Angriffsrechte und Feindseligkeit.</param>
        public TestWorld(TestMap map, ulong seed = 1, int floor = 1, RunOptions options = null, ContentDb content = null)
        {
            this.map = map;
            content = content ?? TestContent.Db;
            // Auf einer Ebene mit Etagen die oberste: dort, wo der Boss wartet.
            var run = new RunState(seed, options ?? new RunOptions())
            {
                Floor = floor, Stage = TestContent.Db.Floors.All[floor - 1].LastStage, Level = "test", Chips = 2, MaxChips = 2
            };
            foreach (BrotherId brother in new[] { BrotherId.Big, BrotherId.Small })
            {
                if (map.Has(brother == BrotherId.Big ? 'A' : 'B'))
                {
                    run.SetLoadout(LoadoutService.CreateStart(content, brother, TestContent.Class));
                }
            }

            BlockLibrary blocks = content == TestContent.Db ? TestContent.Blocks : new BlockLibrary(content);
            Context = FloorBuilder.Build(content, blocks, run, map.ToLevel(), stepEvents);
            foreach (Player player in Floor.Players)
            {
                player.InvulnerableLeft = 0f;
            }
        }

        public TestWorld(params string[] rows) : this(new TestMap(rows))
        {
        }

        public FloorContext Context { get; }
        public FloorState Floor => Context.Floor;
        public Player Big => Floor.PlayerOf(BrotherId.Big);
        public Player Small => Floor.PlayerOf(BrotherId.Small);

        /// <summary>Erste Figur der Karte, in Leserichtung.</summary>
        public Npc Npc => Floor.NpcList[0];

        /// <summary>Alle Ereignisse seit Beginn, über alle Schritte.</summary>
        public IReadOnlyList<SimEvent> Events => allEvents;

        public Vec2 Spot(char sign)
        {
            return map.Spot(sign);
        }

        /// <summary>Rechnet Schritte mit gleichbleibender Eingabe; Druckkanten gelten nur im ersten.</summary>
        public void Step(int count = 1, PlayerCommand big = default, PlayerCommand small = default)
        {
            for (int i = 0; i < count; i++)
            {
                stepEvents.Clear();
                Context.Input = new TickInput(i == 0 ? big : Inputs.WithoutPresses(big), i == 0 ? small : Inputs.WithoutPresses(small));
                Floor.Tick++;
                Pipeline.Step(Context);
                allEvents.AddRange(stepEvents);
            }
        }

        /// <summary>Rechnet, bis eine Bedingung gilt; falsch, wenn sie in dieser Zeit nie gilt.</summary>
        public bool StepUntil(Func<bool> condition, float maxSeconds, PlayerCommand big = default, PlayerCommand small = default)
        {
            for (int i = 0; i < maxSeconds * Sim.TickRate; i++)
            {
                if (condition())
                {
                    return true;
                }

                Step(1, big, small);
            }

            return condition();
        }

        public int CountEvents(SimEventKind kind)
        {
            return allEvents.Count(simEvent => simEvent.Kind == kind);
        }

        /// <summary>Lässt eine Figur sofort und ohne Schreckmoment gegen einen Bruder kämpfen.</summary>
        public void MakeFight(Npc npc, Player target)
        {
            Brains.CombatMoves.EnterCombat(Context, npc, target);
            npc.Brain.ReactionLeft = 0f;
        }

        public HitResult Hit(Actor target, float damage, SourceSide side = SourceSide.World, HitFlags flags = HitFlags.None,
            int sourceId = 0)
        {
            return DamageService.Apply(Context, target,
                new HitRequest { Damage = damage, Side = side, Flags = flags, SourceId = sourceId, Pos = target.Pos });
        }
    }

    /// <summary>Baut Eingaben für Tests in einer Zeile.</summary>
    internal static class Inputs
    {
        public static PlayerCommand Walk(Vec2 direction)
        {
            return new PlayerCommand(direction, Vec2.Zero, false, Buttons.None, Buttons.None);
        }

        /// <summary>Zielt mit der Maus auf einen Punkt; pressed gilt als gedrückt und gehalten.</summary>
        public static PlayerCommand AimAt(Vec2 point, Buttons held = Buttons.None, Buttons pressed = Buttons.None, Vec2 move = default)
        {
            return new PlayerCommand(move, point, true, held | pressed, pressed);
        }

        public static PlayerCommand Press(Buttons buttons, Vec2 move = default)
        {
            return new PlayerCommand(move, Vec2.Zero, false, buttons, buttons);
        }

        public static PlayerCommand WithoutPresses(PlayerCommand command)
        {
            return new PlayerCommand(command.Move, command.Aim, command.AimIsPoint, command.Held, Buttons.None);
        }
    }
}
