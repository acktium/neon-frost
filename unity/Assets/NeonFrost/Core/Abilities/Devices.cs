using System;
using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Abilities
{
    /// <summary>
    /// Bedient Technik aus der Ferne, für Fernhack und EMP: entriegeln, abschalten, übernehmen, leeren. Die Uhren OffLeft und
    /// AllyLeft zählt DoorSystem herunter.
    /// </summary>
    internal static class Devices
    {
        private const string GeneratorProp = "generator";
        // Platz für einen Fund: so weit vor dem Ding und so viel freier Raum darum; reine Aufstellung.
        private const float DropGapPx = 14f;
        private const float DropRoomPx = 8f;
        private const int SideCount = 4;

        public static bool IsGenerator(Prop prop)
        {
            return prop.Def.Id == GeneratorProp;
        }

        /// <summary>Schließt eine Tür auf; eine Energiebarriere dahinter öffnet mit.</summary>
        public static void Unlock(FloorContext c, Door door, int sourceId)
        {
            door.State.IsLocked = false;
            if (c.Map.At(door.TileX, door.TileY).Id == TileKeys.LockedDoor)
            {
                TileService.Replace(c, door.TileX, door.TileY, TileKeys.Door, sourceId);
            }

            Prop barrier = door.Level.BarrierProp.Length > 0 ? c.Floor.FindProp(door.Level.BarrierProp) : null;
            if (barrier != null)
            {
                barrier.State.IsBodyOpen = true;
            }

            c.Emit(new SimEvent(SimEventKind.Unlocked, sourceId, door.Id, c.Map.CenterOf(door.TileX, door.TileY)));
        }

        /// <summary>Schaltet ein Gerät ab; eine schon längere Pause bleibt.</summary>
        public static void SwitchOff(FloorContext c, Prop prop, float seconds, int sourceId)
        {
            AttackDirector.CancelAll(c, prop.Id);
            prop.State.TargetId = 0;
            prop.State.Detection = 0f;
            prop.State.OffLeft = MathF.Max(prop.State.OffLeft, seconds);
            c.Emit(new SimEvent(SimEventKind.DeviceChanged, sourceId, prop.Id, prop.Pos, amount: prop.State.OffLeft));
        }

        public static bool IsLamp(Prop prop)
        {
            return prop.Def.Interaction != null && prop.Def.Interaction.Kind == PropInteractionKind.LightSwitch;
        }

        /// <summary>Lässt eine Lampe eine Weile ausgehen. Ohne Meldung: Eine ganze Straße voller Quittungstöne wäre nur Lärm.</summary>
        public static void Darken(Prop lamp, float seconds)
        {
            lamp.State.OffLeft = MathF.Max(lamp.State.OffLeft, seconds);
        }

        /// <summary>Lässt ein Geschütz eine Weile für die Brüder schießen, auch wenn es gerade abgeschaltet war.</summary>
        public static void TakeOver(FloorContext c, Prop turret, float seconds, int sourceId)
        {
            AttackDirector.CancelAll(c, turret.Id);
            turret.State.TargetId = 0;
            turret.State.OffLeft = 0f;
            turret.State.AllyLeft = seconds;
            c.Emit(new SimEvent(SimEventKind.AllyChanged, sourceId, turret.Id, turret.Pos, amount: seconds));
        }

        /// <summary>Leert Safe, Terminal, Geldautomat oder Automat und zieht Daten vom Mainframe.</summary>
        public static void Empty(FloorContext c, Prop prop, Player player)
        {
            PropInteractionDef def = prop.Def.Interaction;
            prop.State.UseCount++;
            if (def.Kind == PropInteractionKind.Safe)
            {
                // Derselbe Weg wie Knacken und Sprengen; er meldet das Ding selbst als benutzt.
                c.Emit(new SimEvent(SimEventKind.Unlocked, player.Id, prop.Id, prop.Pos));
                PropActions.OpenSafe(c, prop, player.Id);
                return;
            }

            prop.State.IsUsed = true;
            switch (def.Kind)
            {
                case PropInteractionKind.Terminal:
                    DropCredits(c, prop, c.Loot.RangeInt(def.CreditsMin, def.CreditsMax + 1));
                    break;
                case PropInteractionKind.Atm:
                    DropCredits(c, prop, def.HackerCredits);
                    break;
                case PropInteractionKind.Vending:
                    DropWare(c, prop);
                    break;
                case PropInteractionKind.Mainframe:
                    if (def.RaisesAlarm)
                    {
                        AlarmService.Raise(c, prop.Pos, player.Id);
                    }

                    break;
            }

            c.Emit(new SimEvent(SimEventKind.PropUsed, player.Id, prop.Id, prop.Pos, key: prop.Def.Id));
        }

        /// <summary>Freie Stelle vor einem Ding, auf der ein Fund erreichbar liegt; sonst neben dem Bruder.</summary>
        private static Vec2 DropSpot(FloorContext c, Prop prop)
        {
            RectF body = prop.Body;
            Vec2 side = Vec2.Down;
            for (int i = 0; i < SideCount; i++)
            {
                float half = side.X == 0f ? body.Height * 0.5f : body.Width * 0.5f;
                Vec2 spot = body.Center + side * (half + DropGapPx);
                if (Collision.IsFree(c.Floor, spot, DropRoomPx))
                {
                    return spot;
                }

                side = side.Perpendicular;
            }

            return prop.Pos;
        }

        private static void DropCredits(FloorContext c, Prop prop, int credits)
        {
            if (credits > 0)
            {
                LootService.Drop(c, PickupKeys.Credits, DropSpot(c, prop), credits);
            }
        }

        private static void DropWare(FloorContext c, Prop prop)
        {
            IReadOnlyList<ItemDef> items = c.Content.Items.All;
            int total = 0;
            for (int i = 0; i < items.Count; i++)
            {
                total += WeightOf(c, items[i]);
            }

            int roll = c.Loot.RangeInt(0, System.Math.Max(1, total));
            for (int i = 0; i < items.Count; i++)
            {
                int weight = WeightOf(c, items[i]);
                if (roll < weight)
                {
                    LootService.Drop(c, items[i].Id, DropSpot(c, prop));
                    return;
                }

                roll -= weight;
            }
        }

        private static int WeightOf(FloorContext c, ItemDef item)
        {
            return c.Blocks.CanAppear(c.Content, item.Id) ? item.VendingWeight : 0;
        }
    }
}
