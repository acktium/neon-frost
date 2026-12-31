using System.Collections.Generic;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;
using NeonFrost.Core.Systems;
using NeonFrost.Core.World;

namespace NeonFrost.Core.Run
{
    /// <summary>
    /// Sucht dem Bot Beute in der Nähe: nur Freies in Sicht, das ihm etwas bringt. Eine Waffe nimmt er nur, wenn sie eine
    /// höhere Stufe hat; so tauschen die Brüder nicht endlos hin und her. Was er nicht erreicht, vergisst er.
    /// </summary>
    internal sealed class BotLoot
    {
        private const float SearchRangePx = 320f;
        private const float GiveUpSeconds = 5f;

        private readonly List<int> ignored = new List<int>();

        // Waffen, die er schon trug: Sonst tauschen zwei Brüder dieselben Stücke endlos hin und her.
        private readonly List<string> known = new List<string>();
        private int lastId;
        private float seconds;

        public void Forget()
        {
            ignored.Clear();
            known.Clear();
            lastId = 0;
            seconds = 0f;
        }

        /// <summary>Das nächste lohnende Stück; null, wenn hier nichts liegt.</summary>
        public Pickup Find(FloorContext c, Player player)
        {
            NoteWeapons(player);
            Pickup best = null;
            float nearest = SearchRangePx;
            foreach (Pickup pickup in c.Floor.PickupList)
            {
                float distance = Vec2.Distance(pickup.Pos, player.Pos);
                if (distance < nearest && !pickup.Removed && pickup.PriceCredits == 0 && !ignored.Contains(pickup.Id)
                    && IsWorthIt(c, player, pickup) && LineOfSight.IsClear(c.Floor, player.Pos, pickup.Pos))
                {
                    best = pickup;
                    nearest = distance;
                }
            }

            NoteTime(c, best);
            return best;
        }

        private void NoteWeapons(Player player)
        {
            foreach (WeaponSlot slot in player.Weapons.Guns)
            {
                Remember(slot.Def.Id);
            }

            Remember(player.Weapons.Melee?.Id ?? "");
        }

        private void Remember(string weapon)
        {
            if (!known.Contains(weapon))
            {
                known.Add(weapon);
            }
        }

        private void NoteTime(FloorContext c, Pickup pickup)
        {
            int id = pickup == null ? 0 : pickup.Id;
            seconds = id != 0 && id == lastId ? seconds + c.Dt : 0f;
            lastId = id;
            if (seconds > GiveUpSeconds)
            {
                ignored.Add(id);
            }
        }

        private bool IsWorthIt(FloorContext c, Player player, Pickup pickup)
        {
            if (PickupService.Refusal(c, player, pickup) != null)
            {
                return false;
            }

            if (!c.Content.Weapons.Contains(pickup.Item))
            {
                return true;
            }

            WeaponDef weapon = c.Content.Weapons[pickup.Item];
            WeaponSlot gun = player.Weapons.Active;
            WeaponDef held = weapon.Kind == WeaponKind.Melee ? player.Weapons.Melee : gun?.Def;
            return held == null || held.Id == weapon.Id || weapon.Tier > held.Tier && !known.Contains(weapon.Id);
        }
    }
}
