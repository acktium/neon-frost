using System.Collections.Generic;
using NeonFrost.Core.Content;

namespace NeonFrost.Core.Defs.Tuning
{
    /// <summary>
    /// Hält, wie viele Kampfgegner bleiben, wenn nur ein Bruder spielt: Die Karten sind für zwei bestückt.
    /// Teil von tuning/enemies.json, Feld soloStreet.
    /// </summary>
    public sealed class SoloStreetTuning
    {
        internal SoloStreetTuning(FieldReader r)
        {
            Foes = r.Float("foes", 0f, 100f, "Kampfgegner ohne Gangs, aber mit Zielpersonen und Cyberpsychos, fester Teil");
            FoesPerFloor = r.Float("foesPerFloor", 0f, 10f, "dazu je Ebene; abgerundet");
            var keep = new List<SoloKeepDef>();
            foreach (FieldReader entry in r.ObjectList("keep", 0, 20, "Arten, von denen immer einige bleiben"))
            {
                keep.Add(new SoloKeepDef(entry));
            }

            Keep = keep;
        }

        public float Foes { get; }
        public float FoesPerFloor { get; }
        public IReadOnlyList<SoloKeepDef> Keep { get; }
    }

    /// <summary>Nennt eine Art, von der auch allein gespielt immer einige auf der Karte bleiben.</summary>
    public sealed class SoloKeepDef
    {
        internal SoloKeepDef(FieldReader r)
        {
            Kind = r.Key("kind", ContentKinds.Enemies, "Art");
            Count = r.Int("count", 1, 50, "so viele bleiben mindestens");
            FromFloor = r.Int("fromFloor", 1, 100, "erst ab dieser Ebene");
        }

        public string Kind { get; }
        public int Count { get; }
        public int FromFloor { get; }
    }
}
