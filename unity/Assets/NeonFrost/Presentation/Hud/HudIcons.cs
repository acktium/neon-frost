using System;
using System.Collections.Generic;
using NeonFrost.Core.Content;
using NeonFrost.Core.Defs;
using NeonFrost.Presentation.Frame;

namespace NeonFrost.Presentation.Hud
{
    /// <summary>Hält alle Bilder, die HUD und Menüs brauchen; sie werden beim Start gesucht, damit ein fehlendes sofort auffällt.</summary>
    public sealed class HudIcons
    {
        private readonly Dictionary<string, SpriteRef> _byItem = new Dictionary<string, SpriteRef>(StringComparer.Ordinal);
        private readonly Dictionary<string, SpriteRef> _portraits = new Dictionary<string, SpriteRef>(StringComparer.Ordinal);
        private readonly SpriteRef[] _crosshairs = new SpriteRef[8];

        public HudIcons(ContentDb content, SpriteCatalog sprites)
        {
            foreach (WeaponDef weapon in content.Weapons.All)
            {
                _byItem[weapon.Id] = sprites.Find(weapon.Icon);
            }

            foreach (ItemDef item in content.Items.All)
            {
                _byItem[item.Id] = sprites.Find(item.Icon);
            }

            foreach (ModDef mod in content.Mods.All)
            {
                _byItem[mod.Id] = sprites.Find(mod.Icon);
            }

            foreach (ClassDef playable in content.Classes.All)
            {
                _portraits["0" + playable.Id] = sprites.Find(playable.Portraits.Big);
                _portraits["1" + playable.Id] = sprites.Find(playable.Portraits.Small);
            }

            for (int i = 0; i < _crosshairs.Length; i++)
            {
                _crosshairs[i] = sprites.Find("ui/crosshair_" + ((i & 1) == 0 ? "mouse" : "gamepad")
                    + ((i & 2) == 0 ? "_first" : "_second") + ((i & 4) == 0 ? "" : "_big"));
            }

            Credits = sprites.Find("icons/credits");
            Exit = sprites.Find("icons/marker_exit");
            Objective = sprites.Find("icons/marker_objective");
            Downed = sprites.Find("icons/marker_downed");
            FirstBrother = sprites.Find("icons/marker_p1");
            SecondBrother = sprites.Find("icons/marker_p2");
            StarOn = sprites.Find("icons/wanted_star_on");
            StarOff = sprites.Find("icons/wanted_star_off");
            Logo = sprites.Find("ui/logo");
            Skyline = sprites.Find("ui/skyline_dawn");
            Fire = sprites.Find("props/fire_barrel_0");
            NightSky = sprites.Find("ui/skyline_sky");
            CityFront = sprites.Find("ui/skyline_front");
            CityDark = new[] { sprites.Find("ui/skyline_far"), sprites.Find("ui/skyline_middle"), sprites.Find("ui/skyline_near") };
            CityLit = new[]
            {
                sprites.Find("ui/skyline_far_lit"), sprites.Find("ui/skyline_middle_lit"), sprites.Find("ui/skyline_near_lit")
            };
        }

        public SpriteRef Credits { get; }
        public SpriteRef Exit { get; }
        public SpriteRef Objective { get; }
        public SpriteRef Downed { get; }
        public SpriteRef FirstBrother { get; }
        public SpriteRef SecondBrother { get; }
        public SpriteRef StarOn { get; }
        public SpriteRef StarOff { get; }
        public SpriteRef Logo { get; }
        public SpriteRef Skyline { get; }
        public SpriteRef Fire { get; }
        public SpriteRef NightSky { get; }
        public SpriteRef CityFront { get; }

        /// <summary>Häuserreihen von hinten nach vorn, mit wenigen hellen Fenstern.</summary>
        public IReadOnlyList<SpriteRef> CityDark { get; }

        /// <summary>Dieselben Reihen mit allen Fenstern hell.</summary>
        public IReadOnlyList<SpriteRef> CityLit { get; }

        /// <summary>Bild einer Waffe, eines Items oder Implantats; ohne Eintrag "kein Bild".</summary>
        public SpriteRef Of(string item)
        {
            return _byItem.TryGetValue(item, out SpriteRef icon) ? icon : default;
        }

        public SpriteRef Portrait(int brother, string playableClass)
        {
            return _portraits[(brother == 0 ? "0" : "1") + playableClass];
        }

        public SpriteRef Crosshair(int brother, bool isGamepad, bool isBig)
        {
            return _crosshairs[(isGamepad ? 1 : 0) + (brother == 0 ? 0 : 2) + (isBig ? 4 : 0)];
        }
    }
}
