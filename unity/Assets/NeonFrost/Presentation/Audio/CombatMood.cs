using NeonFrost.Core.Model;

namespace NeonFrost.Presentation.Audio
{
    /// <summary>Liest einmal je Bild, wie hitzig die Ebene ist; danach richten sich Musik und Umgebung.</summary>
    public struct CombatMood
    {
        /// <summary>Wahr, sobald ein lebender Boss wach ist.</summary>
        public bool IsBossFight;

        /// <summary>Gegner, die gerade gegen einen Bruder kämpfen; fremde Kämpfe am anderen Ende der Karte zählen nicht.</summary>
        public int Attackers;

        /// <summary>Laufende Ansagen gegen einen Bruder; für sie macht die Musik Platz.</summary>
        public int Windups;

        /// <summary>Wahr im Kampf und eine Weile danach; den Nachlauf rechnet der AudioDirector.</summary>
        public bool IsCombat;

        public static CombatMood Of(FloorState floor)
        {
            var mood = new CombatMood();
            foreach (Npc npc in floor.Npcs)
            {
                if (!npc.IsStanding || npc.IsAlly)
                {
                    continue;
                }

                mood.IsBossFight |= npc.IsBoss && npc.BossFight != null && npc.BossFight.IsAwake;
                if (!(floor.FindActor(npc.Brain.TargetId) is Player))
                {
                    continue;
                }

                mood.Attackers += npc.Brain.Mood == NpcMood.Combat ? 1 : 0;
                mood.Windups += npc.Brain.Plan != null ? 1 : 0;
            }

            mood.IsCombat = mood.Attackers > 0;
            return mood;
        }
    }
}
