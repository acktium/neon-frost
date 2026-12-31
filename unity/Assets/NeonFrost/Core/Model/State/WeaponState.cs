using System.Collections.Generic;
using NeonFrost.Core.Defs;

namespace NeonFrost.Core.Model
{
    /// <summary>Hält eine getragene Schusswaffe mit Magazin, Reserve und eigener Nachladeuhr.</summary>
    public sealed class WeaponSlot
    {
        internal WeaponSlot(WeaponDef def)
        {
            Def = def;
            Magazine = def.MagazineSize;
            Reserve = def.FullReserve;
        }

        public WeaponDef Def { get; }

        /// <summary>Schuss im Magazin.</summary>
        public int Magazine { get; internal set; }

        /// <summary>Schuss außerhalb des Magazins; ohne Bedeutung bei HasEndlessAmmo.</summary>
        public int Reserve { get; internal set; }

        /// <summary>Restzeit des Nachladens in Sekunden; 0 heißt: lädt nicht. Steht still, solange die andere Waffe aktiv ist.</summary>
        public float ReloadLeft { get; internal set; }

        /// <summary>Volle Dauer des laufenden Nachladens in Sekunden.</summary>
        public float ReloadTotal { get; internal set; }

        public bool IsReloading => ReloadLeft > 0f;
        public bool HasReserve => Def.HasEndlessAmmo || Reserve > 0;
    }

    /// <summary>Hält die Waffen eines Bruders: höchstens zwei Schusswaffen und eine Nahkampfwaffe.</summary>
    public sealed class WeaponState
    {
        public const int MaxGuns = 2;

        internal readonly List<WeaponSlot> GunList = new List<WeaponSlot>(MaxGuns);

        public IReadOnlyList<WeaponSlot> Guns => GunList;

        /// <summary>Platz der Waffe in der Hand.</summary>
        public int ActiveGun { get; internal set; }

        /// <summary>Waffe in der Hand; null, wenn der Bruder keine Schusswaffe hat.</summary>
        public WeaponSlot Active => GunList.Count > 0 ? GunList[ActiveGun] : null;

        public WeaponDef Melee { get; internal set; }

        /// <summary>
        /// Sekunden bis zum nächsten Schuss. Darf bis zu einem Schritt unter 0 fallen: Der Rest verkürzt die nächste Pause,
        /// damit die eingetragene Rate auch die wirkliche ist.
        /// </summary>
        public float FireCooldown { get; internal set; }

        /// <summary>Sekunden bis zum nächsten Schlag; Rest wie bei FireCooldown.</summary>
        public float MeleeCooldown { get; internal set; }

        /// <summary>Sekunden seit dem letzten Schuss; steuert das Nachladen eines angebrochenen Magazins.</summary>
        public float SecondsSinceShot { get; internal set; }

        /// <summary>Aufladung oder Anlauf der aktiven Waffe in Sekunden.</summary>
        public float Charge { get; internal set; }

        /// <summary>
        /// Wahr nach dem Wechsel von einer leeren Waffe: Gefeuert wird erst, wenn neu gedrückt wird. So verschießt niemand aus
        /// Versehen die andere Waffe.
        /// </summary>
        public bool NeedsNewPress { get; internal set; }

        /// <summary>Sekunden, bis es an einer leeren Waffe wieder klicken darf.</summary>
        public float EmptyClickLeft { get; internal set; }

        /// <summary>Sekunden, bis eine Tötung im Nahkampf wieder heilt; gilt für alle solchen Heilungen gemeinsam.</summary>
        public float KillHealLeft { get; internal set; }

        /// <summary>Heilung aus dem gerade verrechneten Treffer, noch nicht ausgezahlt.</summary>
        public float KillHealDue { get; internal set; }

        /// <summary>Pause in Sekunden, die nach dieser Heilung gilt.</summary>
        public float KillHealPause { get; internal set; }

        /// <summary>Hitze der Kettensäge in Sekunden Dauerbetrieb.</summary>
        public float Heat { get; internal set; }

        /// <summary>Restliche Zwangspause nach der Überhitzung in Sekunden.</summary>
        public float HeatLock { get; internal set; }

        /// <summary>Restzeit des sichtbaren Schwungs in Sekunden; so lange wehren abwehrende Waffen Kugeln ab.</summary>
        public float SwingLeft { get; internal set; }

        /// <summary>Restzeit einer Feuersperre durch gegnerische Technik in Sekunden.</summary>
        public float JamLeft { get; internal set; }
    }
}
