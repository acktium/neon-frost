using NeonFrost.Presentation.Input;

namespace NeonFrost.Presentation.Menu.Screens
{
    /// <summary>Erkennt im Titel die Tastenfolge, die die Geheimklasse freischaltet. Sie geht mit jedem Gerät.</summary>
    internal sealed class SecretCode
    {
        private static readonly System.Collections.Generic.IReadOnlyList<MenuButtons> Sequence = new[]
        {
            MenuButtons.Up, MenuButtons.Up, MenuButtons.Down, MenuButtons.Down, MenuButtons.Left, MenuButtons.Right,
            MenuButtons.Left, MenuButtons.Right
        };

        private int _done;

        /// <summary>Wahr in dem Bild, in dem die Folge vollständig ist.</summary>
        public bool Update(in MenuInput input)
        {
            MenuButtons pressed = PressedOf(input);
            if (pressed == MenuButtons.None)
            {
                return false;
            }

            if (pressed != Sequence[_done])
            {
                // Dreimal hoch ist immer noch zweimal hoch; alles andere beginnt von vorn.
                _done = pressed == MenuButtons.Up ? (_done == 2 ? 2 : 1) : 0;
                return false;
            }

            _done++;
            if (_done < Sequence.Count)
            {
                return false;
            }

            _done = 0;
            return true;
        }

        private static MenuButtons PressedOf(in MenuInput input)
        {
            return input.Has(MenuButtons.Up) ? MenuButtons.Up
                : input.Has(MenuButtons.Down) ? MenuButtons.Down
                : input.Has(MenuButtons.Left) ? MenuButtons.Left
                : input.Has(MenuButtons.Right) ? MenuButtons.Right
                : input.Has(MenuButtons.Confirm) || input.Has(MenuButtons.Back) ? MenuButtons.Confirm : MenuButtons.None;
        }
    }
}
