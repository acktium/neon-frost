namespace NeonFrost.Core.Api
{
    /// <summary>Nennt, was es kostet, den Lauf jetzt zu verlassen. Es ist dasselbe, was Bleiben gekostet hätte.</summary>
    public enum LeaveCost
    {
        /// <summary>Der Lauf bleibt gespeichert, ab dem Beginn der Ebene.</summary>
        Nothing,

        /// <summary>Alle liegen: Ein Klon-Chip ist weg.</summary>
        Chip,

        /// <summary>Alle liegen, kein Chip mehr: eine Ebene zurück und Credits weg.</summary>
        Setback,

        /// <summary>Alle liegen, nichts rettet sie: Der Lauf ist zu Ende.</summary>
        RunEnds
    }
}
