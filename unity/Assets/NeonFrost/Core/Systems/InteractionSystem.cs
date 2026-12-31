using System;
using NeonFrost.Core.Api;
using NeonFrost.Core.Interactions;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;

namespace NeonFrost.Core.Systems
{
    /// <summary>
    /// Bestimmt je Bruder das eine Ziel der Aktionstaste und führt das Halten. Was es gibt und was Vorrang hat, steht in
    /// InteractionList; Preview fragt dieselbe Liste, darum zeigt die Anzeige immer genau das, was die Taste tut.
    /// Halten sperrt nichts: Wer aufhilft oder ein Schloss knackt, geht und schießt weiter; nur ein anderes Ziel fängt neu an.
    /// </summary>
    internal static class InteractionSystem
    {
        internal static void Step(FloorContext c)
        {
            StationWares.Step(c);
            SecretRoomService.Step(c);
            StationGifts.Step(c);
            HideoutService.Step(c);
            LampService.Step(c);
            RoomTalk.Step(c);
            CityEcho.Step(c);
            QuietMoment.Step(c);
            foreach (Player player in c.Floor.PlayerList)
            {
                player.Interaction.DoneId = player.Input.IsHeld(Buttons.Interact) ? player.Interaction.DoneId : 0;
                if (!PlayerRules.Can(player, PlayerAction.Interact) || !InteractionList.TryFind(c, player, out InteractionTarget target))
                {
                    Reset(player);
                    continue;
                }

                if (player.Interaction.TargetId != target.Id)
                {
                    Reset(player);
                    player.Interaction.TargetId = target.Id;
                }

                player.Interaction.NeededSeconds = target.Seconds;
                TerminalService.Step(c, player);
                Use(c, player, target);
            }
        }

        private static void Use(FloorContext c, Player player, in InteractionTarget target)
        {
            if (target.Seconds <= 0f)
            {
                if (player.Input.InteractBuffer > 0f)
                {
                    player.Input.InteractBuffer = 0f;
                    target.Interaction.Complete(c, player, target);
                }

                return;
            }

            if (!KeepsUsing(c, player, target.Id))
            {
                Reset(player);
                return;
            }

            target.Interaction.Hold(c, player, target);
            player.Interaction.HeldSeconds = MathF.Min(target.Seconds, player.Interaction.HeldSeconds + c.Dt);
            if (player.Interaction.HeldSeconds >= target.Seconds)
            {
                Reset(player);
                player.Interaction.DoneId = target.Id;
                target.Interaction.Complete(c, player, target);
            }
        }

        /// <summary>
        /// Läuft die lange Handlung weiter? Üblich: solange die Taste gehalten wird. Mit "Antippen statt Halten" beginnt sie
        /// ein Druck, und der nächste bricht sie ab.
        /// </summary>
        private static bool KeepsUsing(FloorContext c, Player player, int targetId)
        {
            if (!c.Run.Options.TapsToInteract)
            {
                player.Interaction.IsTapped = false;
                return player.Input.IsHeld(Buttons.Interact) && player.Interaction.DoneId != targetId;
            }

            if (player.Input.InteractBuffer > 0f)
            {
                player.Input.InteractBuffer = 0f;
                player.Interaction.IsTapped = !player.Interaction.IsTapped;
            }

            return player.Interaction.IsTapped;
        }

        private static void Reset(Player player)
        {
            player.Interaction.TargetId = 0;
            player.Interaction.HeldSeconds = 0f;
            player.Interaction.NeededSeconds = 0f;
            player.Interaction.IsTapped = false;
        }
    }
}
