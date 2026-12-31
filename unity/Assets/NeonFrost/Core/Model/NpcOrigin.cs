using System;
using System.Collections.Generic;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Math;

namespace NeonFrost.Core.Model
{
    /// <summary>Hält, wo und wozu eine Figur aufgestellt wurde. Entsteht einmal und ändert sich nie.</summary>
    public sealed class NpcOrigin
    {
        /// <summary>Aufstellung aus einer Leveldatei.</summary>
        internal NpcOrigin(LevelSpawn spawn)
        {
            Key = spawn.Id;
            Home = spawn.Position;
            Behavior = spawn.Behavior;
            Room = spawn.Room;
            Group = spawn.Group;
            Role = spawn.Role;
            Tag = spawn.Tag;
            PatrolPoints = spawn.PatrolPoints;
            Drops = spawn.Drops;
            HasArmorPlates = spawn.HasArmorPlates;
            PsychoAbility = spawn.PsychoAbility;
            FacingRadians = spawn.FacingDegrees * MathUtil.Pi / HalfCircle;
        }

        /// <summary>Aufstellung während des Spiels: Verstärkung, Streife, Boss-Helfer.</summary>
        internal NpcOrigin(Vec2 home, SpawnRole role = SpawnRole.None, SpawnBehavior behavior = SpawnBehavior.Idle,
            string group = "")
        {
            Behavior = behavior;
            Home = home;
            Role = role;
            Group = group;
        }

        private const float HalfCircle = 180f;

        /// <summary>Kennung in der Leveldatei ("n12"); leer bei Figuren, die erst im Spiel dazukamen.</summary>
        public string Key { get; } = "";

        public Vec2 Home { get; }
        public SpawnBehavior Behavior { get; }

        /// <summary>Nummer des Raums oder -1 im Freien.</summary>
        public int Room { get; } = -1;

        /// <summary>Gang-Gruppe ("gang1") oder leer.</summary>
        public string Group { get; } = "";

        public SpawnRole Role { get; }

        /// <summary>Marke des Auftrags ("m0", "m0_key") oder leer.</summary>
        public string Tag { get; } = "";

        public IReadOnlyList<Vec2> PatrolPoints { get; } = Array.Empty<Vec2>();

        /// <summary>Fällt beim Tod sicher; leer heißt: normaler Beutewurf.</summary>
        public string Drops { get; } = "";

        public bool HasArmorPlates { get; }

        /// <summary>Spezialangriff eines Cyberpsychos oder leer.</summary>
        public string PsychoAbility { get; } = "";

        public float FacingRadians { get; }
    }
}
