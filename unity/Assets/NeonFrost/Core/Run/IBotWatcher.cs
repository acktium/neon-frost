using System.Collections.Generic;
using NeonFrost.Core.Api;

namespace NeonFrost.Core.Run
{
    /// <summary>
    /// Sieht dem Bot bei jedem Schritt zu, ohne etwas zu ändern: Tempo-Messer, Ruhe-Messer und Protokoll hängen sich hier ein.
    /// </summary>
    public interface IBotWatcher
    {
        /// <summary>Direkt vor dem Schritt des Kerns; die Eingaben stehen schon fest.</summary>
        void BeforeStep(GameSession session);

        /// <summary>Direkt nach dem Schritt. Die Liste der Ereignisse gilt nur während des Aufrufs.</summary>
        void AfterStep(GameSession session, IReadOnlyList<SimEvent> events);
    }
}
