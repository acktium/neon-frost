using NeonFrost.Core.Api;

namespace NeonFrost.Presentation.Input
{
    /// <summary>Übersetzt eine belegbare Aktion in das Tastenbit des Kerns; Laufen und Pause haben keines.</summary>
    internal static class ActionButtons
    {
        public static Buttons Of(GameAction action)
        {
            switch (action)
            {
                case GameAction.Fire: return Buttons.Fire;
                case GameAction.Melee: return Buttons.Melee;
                case GameAction.Dodge: return Buttons.Dodge;
                case GameAction.Interact: return Buttons.Interact;
                case GameAction.Ability: return Buttons.Ability;
                case GameAction.SwitchGun: return Buttons.SwitchGun;
                case GameAction.UseItem: return Buttons.UseItem;
                case GameAction.NextItem: return Buttons.NextItem;
                case GameAction.PrevItem: return Buttons.PrevItem;
                case GameAction.Sneak: return Buttons.Sneak;
                case GameAction.Distract: return Buttons.Distract;
                case GameAction.Reload: return Buttons.Reload;
                case GameAction.NextHack: return Buttons.NextHack;
                default: return Buttons.None;
            }
        }
    }
}
