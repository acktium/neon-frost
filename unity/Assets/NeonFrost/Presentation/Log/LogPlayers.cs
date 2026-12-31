using System.Collections.Generic;
using NeonFrost.Core.Model;

namespace NeonFrost.Presentation.Log
{
    /// <summary>Schreibt in eine Zeile des Protokolls, wie es den Brüdern geht und wo jemand steht.</summary>
    internal static class LogPlayers
    {
        public static JsonLine Players(JsonLine line, FloorState floor)
        {
            line.OpenList("brueder");
            foreach (Player player in floor.Players)
            {
                line.OpenItem().Text("wer", FloorTally.NameOf(player.Brother)).Text("klasse", player.Class.Id)
                    .Number("leben", player.Health).Number("max", player.MaxHealth)
                    .Number("schild", player.Shield).Flag("liegt", player.IsDowned);
                var guns = new List<string>();
                foreach (WeaponSlot gun in player.Weapons.Guns)
                {
                    guns.Add(gun.Def.Id);
                }

                line.Texts("waffen", guns).Text("nahkampf", player.Weapons.Melee?.Id ?? "").Texts("implantate", player.Mods.Mods);
                Tile(line, floor, player).CloseItem();
            }

            return line.CloseList();
        }

        public static JsonLine Tile(JsonLine line, FloorState floor, Actor actor)
        {
            return line.Number("kachel_x", floor.Map.ToTile(actor.Pos.X)).Number("kachel_y", floor.Map.ToTile(actor.Pos.Y));
        }
    }
}
