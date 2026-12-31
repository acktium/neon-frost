using System.Collections.Generic;
using NeonFrost.Core.Model;

namespace NeonFrost.Core.Systems
{
    /// <summary>
    /// Hält die eine Tabelle, welcher Modus welche Handlung erlaubt. Nachladen und Abklingzeiten laufen immer weiter.
    /// In der Rolle geht alles außer einer zweiten Rolle und Laufen; ein Schlag daraus ist der Sprunghieb.
    /// </summary>
    internal static class PlayerRules
    {
        private const int Move = 1 << (int)PlayerAction.Move;
        private const int Shoot = 1 << (int)PlayerAction.Shoot;
        private const int Melee = 1 << (int)PlayerAction.Melee;
        private const int Roll = 1 << (int)PlayerAction.Roll;
        private const int Ability = 1 << (int)PlayerAction.Ability;
        private const int Item = 1 << (int)PlayerAction.Item;
        private const int Interact = 1 << (int)PlayerAction.Interact;
        private const int Switch = 1 << (int)PlayerAction.SwitchWeapon;

        // Reihenfolge wie PlayerMode.
        private static readonly IReadOnlyList<int> Allowed = new[]
        {
            Move | Shoot | Melee | Roll | Ability | Item | Interact | Switch, // Free
            Shoot | Melee | Ability | Item | Switch, // Rolling
            Move | Shoot | Melee | Roll | Ability | Item | Interact | Switch, // Leaping: nur noch eine Haltung im Bild
            0, // Dashing
            0, // Ramming
            Roll, // Channeling: der Griff; rollen bricht ihn ab
            0, // Stunned
            0, // Frozen
            0, // Asleep
            0, // Downed
            Interact // Hidden: nur aussteigen
        };

        public static bool Can(Player player, PlayerAction action)
        {
            return Can(player.Mode, action);
        }

        public static bool Can(PlayerMode mode, PlayerAction action)
        {
            return (Allowed[(int)mode] & 1 << (int)action) != 0;
        }
    }
}
