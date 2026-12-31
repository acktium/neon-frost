using System.Collections.Generic;
using NeonFrost.Core.Api;
using NeonFrost.Core.Content;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;

namespace NeonFrost.Core.Run
{
    /// <summary>Beschreibt eine feste Ausrüstung für beide Bots, damit zwei Messungen vergleichbar sind.</summary>
    public sealed class BotBuild
    {
        /// <param name="guns">Kennungen aus weapons; sie ersetzen Schusswaffen der Klasse von hinten.</param>
        /// <param name="melee">Nahkampfwaffe; leer heißt: die der Klasse.</param>
        /// <param name="mods">Kennungen aus mods.</param>
        public BotBuild(IReadOnlyList<string> guns, string melee, IReadOnlyList<string> mods)
        {
            Guns = guns;
            Melee = melee ?? "";
            Mods = mods;
        }

        public IReadOnlyList<string> Guns { get; }
        public string Melee { get; }
        public IReadOnlyList<string> Mods { get; }

        /// <summary>
        /// Beginnt einen Lauf mit dieser Ausrüstung. Er geht über den Spielstand: So sehen auch die Gegner der ersten Ebene die
        /// Implantate, genau wie in einem echten Lauf.
        /// </summary>
        internal GameSession Start(ContentDb content, RunSetup setup)
        {
            GameSession session = GameSession.StartRun(content, setup);
            for (int i = 0; i < RunState.BrotherCount; i++)
            {
                BrotherLoadout loadout = session.Run.LoadoutOf((BrotherId)i);
                if (loadout != null)
                {
                    Pack(content, loadout);
                }
            }

            SaveGame save = SaveCodec.Describe(content, session.Run, SaveWriter.Write(session.Run, isResting: false));
            return GameSession.Resume(content, save, setup.Options);
        }

        private void Pack(ContentDb content, BrotherLoadout loadout)
        {
            foreach (string gun in Guns)
            {
                if (loadout.GunList.Count >= WeaponState.MaxGuns)
                {
                    loadout.GunList.RemoveAt(loadout.GunList.Count - 1);
                }

                loadout.GunList.Add(new LoadoutGun(gun, content.Weapons[gun].MagazineSize, content.Weapons[gun].FullReserve));
            }

            loadout.ActiveGun = Guns.Count > 0 ? loadout.GunList.Count - 1 : System.Math.Min(loadout.ActiveGun, loadout.GunList.Count - 1);
            loadout.Melee = Melee.Length > 0 ? Melee : loadout.Melee;
            foreach (string mod in Mods)
            {
                LoadoutService.AddMod(content, loadout, mod);
            }
        }
    }
}
