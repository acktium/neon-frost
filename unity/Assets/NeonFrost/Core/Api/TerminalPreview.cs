using NeonFrost.Core.Model;
using NeonFrost.Core.Systems;

namespace NeonFrost.Core.Api
{
    /// <summary>Sagt der Anzeige, ob das Terminal vor einem Bruder mehr als eine Funktion hat.</summary>
    public static class TerminalPreview
    {
        /// <summary>Wahr, wenn Buttons.NextHack hier eine andere Funktion wählt.</summary>
        public static bool HasChoice(GameSession session, Player player)
        {
            Prop terminal = TerminalService.TerminalOf(session.Context, player);
            return terminal != null && TerminalService.HasChoice(session.Context, terminal);
        }
    }
}
