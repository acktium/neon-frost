using System.Collections.Generic;
using NeonFrost.Core.Content;

namespace NeonFrost.Core.Defs.Tuning
{
    /// <summary>Hält die Farben der Türlichter: Sie sagen, ob eine Tür offen, zu oder verriegelt ist.</summary>
    public sealed class SceneDoors
    {
        internal SceneDoors(FieldReader r)
        {
            OpenColor = r.Color("openColor", "offene Tür");
            ClosedColor = r.Color("closedColor", "geschlossene Tür");
            LockedColor = r.Color("lockedColor", "verriegelte Tür");
            PatchStrength = r.Float("patchStrength", 0f, 1f, "Lichtfleck vor der Tür");
        }

        public ColorRgb OpenColor { get; }
        public ColorRgb ClosedColor { get; }
        public ColorRgb LockedColor { get; }
        public float PatchStrength { get; }
    }

    /// <summary>Hält, wo Lichterketten zwischen Straßenlampen hängen.</summary>
    public sealed class SceneStrings
    {
        internal SceneStrings(FieldReader r)
        {
            ChanceByDistrict = r.FloatList("chanceByDistrict", 0f, 1f, 5, 5,
                "Anteil der Lampen mit Kette je Viertel, in der Reihenfolge der Viertel");
            MaxCount = r.Int("maxCount", 0, 200, "höchstens so viele Ketten je Ebene");
            MinTiles = r.Float("minTiles", 0f, 50f, "kürzester Abstand zweier Lampen nach rechts in Kacheln");
            MaxTiles = r.Float("maxTiles", 0f, 50f, "längster Abstand nach rechts in Kacheln");
            MaxTilesUpDown = r.Float("maxTilesUpDown", 0f, 50f, "größter Versatz nach oben oder unten in Kacheln");
            BulbGapPx = r.Float("bulbGapPx", 4f, 200f, "Abstand zweier Lämpchen");
        }

        public IReadOnlyList<float> ChanceByDistrict { get; }
        public int MaxCount { get; }
        public float MinTiles { get; }
        public float MaxTiles { get; }
        public float MaxTilesUpDown { get; }
        public float BulbGapPx { get; }
    }

    /// <summary>Hält, welche Dinge Glut oder Dampf abgeben.</summary>
    public sealed class SceneSmoke
    {
        internal SceneSmoke(FieldReader r)
        {
            EmberProps = r.KeyList("emberProps", ContentKinds.Props, 0, 20, "darüber steigt Glut auf");
            EmberCount = r.Int("emberCount", 0, 40, "Glutpunkte je Ding");
            SteamCount = r.Int("steamCount", 0, 20, "Dampfwolken je Ding");
            FieldReader steam = r.Object("steamProps", "daraus dampft es, je Viertel");
            var byDistrict = new List<IReadOnlyList<string>>();
            foreach (string district in FloorDef.DistrictKeys)
            {
                byDistrict.Add(steam.KeyList(district, ContentKinds.Props, 0, 20, "Dinge mit Dampf in diesem Viertel"));
            }

            SteamProps = byDistrict;
        }

        public IReadOnlyList<string> EmberProps { get; }
        public int EmberCount { get; }
        public int SteamCount { get; }

        /// <summary>Kennungen der Props, in der Reihenfolge der Viertel.</summary>
        public IReadOnlyList<IReadOnlyList<string>> SteamProps { get; }
    }
}
