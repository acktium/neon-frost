using System.Collections.Generic;
using NeonFrost.Core.Math;

namespace NeonFrost.Core.Model
{
    /// <summary>Beschreibt eine Fahrbahn: ein gerades, langes Stück Straße.</summary>
    public sealed class StreetLane
    {
        internal StreetLane(bool isHorizontal, float center, float start, float end)
        {
            IsHorizontal = isHorizontal;
            Center = center;
            Start = start;
            End = end;
        }

        public bool IsHorizontal { get; }

        /// <summary>Mitte quer zur Fahrt in Weltpixeln.</summary>
        public float Center { get; }

        /// <summary>Anfang und Ende längs der Fahrt in Weltpixeln.</summary>
        public float Start { get; }

        public float End { get; }

        /// <summary>Ort auf der Bahn; side ist der Abstand von der Mitte.</summary>
        public Vec2 At(float along, float side = 0f)
        {
            return IsHorizontal ? new Vec2(along, Center + side) : new Vec2(Center + side, along);
        }

        /// <summary>Wie weit ein Ort längs der Bahn liegt.</summary>
        public float AlongOf(Vec2 pos)
        {
            return IsHorizontal ? pos.X : pos.Y;
        }
    }

    /// <summary>Nennt, was ein Fahrzeug gerade tut.</summary>
    public enum VehicleStage
    {
        Arriving,
        Stopped,
        Leaving
    }

    /// <summary>Beschreibt ein fahrendes Fahrzeug. Es fährt niemanden an: Vor einem Bruder bremst es.</summary>
    public sealed class Vehicle
    {
        internal Vehicle(int id, string kind, StreetLane lane, int direction, float along, float side)
        {
            Id = id;
            Kind = kind;
            Lane = lane;
            Direction = direction;
            Along = along;
            PrevAlong = along;
            Side = side;
        }

        public int Id { get; }

        /// <summary>Bild ohne Vorsatz: "police" zeigt props/vehicle_police.</summary>
        public string Kind { get; }

        public StreetLane Lane { get; }

        /// <summary>1 in Richtung Lane.End, -1 zurück.</summary>
        public int Direction { get; }

        /// <summary>Abstand von der Mitte der Bahn: Rechtsverkehr.</summary>
        public float Side { get; }

        public float Along { get; internal set; }

        /// <summary>Along vor diesem Schritt; die Darstellung blendet zwischen beiden.</summary>
        public float PrevAlong { get; internal set; }

        public float SpeedPxPerSecond { get; internal set; }
        public VehicleStage Stage { get; internal set; }

        /// <summary>Hält unterwegs an, bei StopAlong; sonst fährt es durch.</summary>
        public bool Stops { get; internal set; }

        public float StopAlong { get; internal set; }

        /// <summary>Restliche Sekunden im Stand.</summary>
        public float WaitLeft { get; internal set; }

        /// <summary>Wartet auf seine Leute, gleich wie lange.</summary>
        public bool IsHeld { get; internal set; }

        /// <summary>Polizisten, die beim Halt aussteigen.</summary>
        public int PassengerCount { get; internal set; }

        /// <summary>Sekunden, die ihm schon jemand im Weg steht.</summary>
        public float BlockedSeconds { get; internal set; }

        public float AgeSeconds { get; internal set; }

        /// <summary>Die Sirene war schon zu hören; sie heult nur einmal.</summary>
        public bool HasHowled { get; internal set; }

        public Vec2 Position => Lane.At(Along, Side);
        public Vec2 Heading => Lane.IsHorizontal ? new Vec2(Direction, 0f) : new Vec2(0f, Direction);
    }

    /// <summary>Hält die Fahrbahnen der Ebene und was darauf fährt.</summary>
    public sealed class TrafficState
    {
        internal readonly List<StreetLane> LaneList = new List<StreetLane>();
        internal readonly List<Vehicle> VehicleList = new List<Vehicle>();

        public IReadOnlyList<StreetLane> Lanes => LaneList;
        public IReadOnlyList<Vehicle> Vehicles => VehicleList;

        /// <summary>Fahrzeug zu einer Kennung; null, wenn es weg ist.</summary>
        public Vehicle Find(int id)
        {
            for (int i = 0; i < VehicleList.Count; i++)
            {
                if (VehicleList[i].Id == id)
                {
                    return VehicleList[i];
                }
            }

            return null;
        }
    }
}
