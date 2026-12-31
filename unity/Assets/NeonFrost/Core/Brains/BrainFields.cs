using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;

namespace NeonFrost.Core.Brains
{
    /// <summary>Liest die Felder, die mehrere Verhalten gemeinsam haben, überall mit demselben Text.</summary>
    internal static class BrainFields
    {
        public static CombatStance Stance(FieldReader r)
        {
            return r.Enum<CombatStance>("stance", "Stellung im Kampf");
        }

        public static bool OnlyWhenProvoked(FieldReader r)
        {
            return r.BoolOr("onlyWhenProvoked", false,
                "greift nur an, wenn die Brüder etwas verbrochen haben oder zuerst angreifen");
        }
    }
}
