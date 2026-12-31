using System;

namespace NeonFrost.Core.Defs.Blocks
{
    /// <summary>Nennt die Familien von Bausteinen, auf die Inhaltsdateien mit "type" verweisen.</summary>
    public enum BlockFamily
    {
        /// <summary>Wie eine Waffe trifft: Geschoss, Strahl, Schwung ...</summary>
        Attack,

        /// <summary>Was ein Treffer oder Einschlag zusätzlich bewirkt.</summary>
        HitEffect,

        /// <summary>Aktive Fähigkeit einer Klasse.</summary>
        Ability,

        /// <summary>Wirkung eines Items beim Benutzen.</summary>
        ItemUse,

        /// <summary>Bedingung, mit der ein Auftrag erledigt ist.</summary>
        Objective,

        /// <summary>Verhalten einer Figur, die kein Bruder ist.</summary>
        Brain,

        /// <summary>Einzelner Angriff eines Bosses.</summary>
        BossAttack,

        /// <summary>Dauerwirkung einer Klasse, eines Implantats oder eines Elite-Affixes.</summary>
        Passive
    }

    /// <summary>Kennt die deutschen Namen der Familien für Meldungen und Feldliste.</summary>
    public static class BlockFamilyNames
    {
        public static string Of(BlockFamily family)
        {
            switch (family)
            {
                case BlockFamily.Attack:
                    return "Waffenverhalten";
                case BlockFamily.HitEffect:
                    return "Trefferwirkung";
                case BlockFamily.Ability:
                    return "Fähigkeit";
                case BlockFamily.ItemUse:
                    return "Item-Wirkung";
                case BlockFamily.Objective:
                    return "Auftragsart";
                case BlockFamily.Brain:
                    return "Gegnerverhalten";
                case BlockFamily.BossAttack:
                    return "Bossangriff";
                case BlockFamily.Passive:
                    return "Dauerwirkung";
                default:
                    throw new ArgumentOutOfRangeException(nameof(family));
            }
        }
    }
}
