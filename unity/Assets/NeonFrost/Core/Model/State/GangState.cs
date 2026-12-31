using System;
using System.Collections.Generic;
using NeonFrost.Core.Defs;
using NeonFrost.Core.Defs.Levels;
using NeonFrost.Core.Math;

namespace NeonFrost.Core.Model
{
    /// <summary>Nennt, wie eine Gang mit eigenem Revier gerade zu den Brüdern steht.</summary>
    public enum GangMood
    {
        Neutral,

        /// <summary>Ein Bruder steht im Revier; die Uhr bis zum Angriff läuft.</summary>
        Warning,

        /// <summary>Greift an, bis die Ebene endet.</summary>
        Hostile,

        /// <summary>Bezahlt oder angeheuert: Freunde, solange die Brüder keinen von ihnen angreifen.</summary>
        Friendly
    }

    /// <summary>Beschreibt eine Gang-Ecke: das Revier um ihr Feuerfass und ihre Laune.</summary>
    public sealed class GangCorner
    {
        internal GangCorner(int number, LevelZone zone, float radiusPx)
        {
            Number = number;
            Group = zone.Group;
            Name = zone.Name;
            Color = zone.Color;
            Center = zone.Position;
            RadiusPx = radiusPx;
        }

        /// <summary>Nummer auf dieser Ebene ab 1; Meldungen nennen die Gang darüber.</summary>
        public int Number { get; }

        /// <summary>Gruppe ihrer Mitglieder, wie NpcOrigin.Group.</summary>
        public string Group { get; }

        public string Name { get; }
        public ColorRgb Color { get; }
        public Vec2 Center { get; }
        public float RadiusPx { get; }
        public GangMood Mood { get; internal set; }

        /// <summary>Restliche Sekunden der laufenden Warnung.</summary>
        public float WarnLeft { get; internal set; }

        /// <summary>Restliche Sekunden, in denen sie nicht neu warnt.</summary>
        public float PauseLeft { get; internal set; }

        /// <summary>Der Hinweis auf dieses Revier war schon zu lesen.</summary>
        public bool IsHinted { get; internal set; }

        /// <summary>Kein Mitglied steht mehr; die Kasse liegt am Fass.</summary>
        public bool IsWiped { get; internal set; }
    }

    /// <summary>Nennt den Abschnitt des Bandenkriegs.</summary>
    public enum GangWarPhase
    {
        None,
        Fighting,

        /// <summary>Die Kämpfer laufen davon, die Polizei sieht sich um.</summary>
        Police,
        Over
    }

    /// <summary>Hält den einen Bandenkrieg, den es auf einer Ebene geben kann.</summary>
    public sealed class GangWarState
    {
        internal readonly List<int> FirstList = new List<int>();
        internal readonly List<int> SecondList = new List<int>();
        internal readonly List<int> OfficerList = new List<int>();
        internal readonly List<int> CarList = new List<int>();

        public GangWarPhase Phase { get; internal set; }

        /// <summary>Auf dieser Ebene bricht er von selbst aus, als erster Vorfall.</summary>
        public bool IsPlanned { get; internal set; }

        /// <summary>Nummer der Gang, für die die Brüder kämpfen; 0 ohne Auftrag.</summary>
        public int EmployerNumber { get; internal set; }

        /// <summary>Nummer der Gang auf der ersten Seite.</summary>
        public int FirstNumber { get; internal set; }

        /// <summary>Name der Gegenseite: die andere Gang oder der Konzern.</summary>
        public string RivalName { get; internal set; } = "";

        public string Street { get; internal set; } = "";
        public Vec2 Site { get; internal set; }

        /// <summary>Richtung von der ersten zur zweiten Seite, Länge 1.</summary>
        public Vec2 Axis { get; internal set; }

        /// <summary>Kämpfer der ersten Seite.</summary>
        public IReadOnlyList<int> First => FirstList;

        /// <summary>Kämpfer der Gegenseite.</summary>
        public IReadOnlyList<int> Second => SecondList;

        /// <summary>Polizisten, die danach nach dem Rechten sehen.</summary>
        public IReadOnlyList<int> Officers => OfficerList;

        /// <summary>Sekunden im laufenden Abschnitt.</summary>
        public float Seconds { get; internal set; }

        /// <summary>Sekunden, seit eine Seite am Ende ist.</summary>
        public float DecidedSeconds { get; internal set; }

        /// <summary>Sekunden bis zum nächsten Schlachtruf.</summary>
        public float BarkLeft { get; internal set; }

        /// <summary>Sekunden, die schon kein Bruder zusieht.</summary>
        public float UnseenSeconds { get; internal set; }

        /// <summary>Sekunden bis zum nächsten Versuch, die Polizei hereinzulassen.</summary>
        public float RetryLeft { get; internal set; }

        /// <summary>Sekunden seit der Ankunft der Polizei; 0, solange sie noch kommt.</summary>
        public float ArrivedSeconds { get; internal set; }

        /// <summary>Die Polizisten gehen zurück zu ihren Wagen.</summary>
        public bool IsRecalled { get; internal set; }
    }

    /// <summary>Hält die Gang-Ecken der Ebene und ihren Krieg.</summary>
    public sealed class GangState
    {
        internal readonly List<GangCorner> CornerList = new List<GangCorner>();

        public IReadOnlyList<GangCorner> Corners => CornerList;
        public GangWarState War { get; } = new GangWarState();

        /// <summary>Ecke zu einer Gruppe; null, wenn es keine gibt.</summary>
        public GangCorner CornerOf(string group)
        {
            for (int i = 0; group.Length > 0 && i < CornerList.Count; i++)
            {
                if (string.Equals(CornerList[i].Group, group, StringComparison.Ordinal))
                {
                    return CornerList[i];
                }
            }

            return null;
        }

        /// <summary>Ecke zu einer Nummer; null bei 0.</summary>
        public GangCorner Find(int number)
        {
            return number > 0 && number <= CornerList.Count ? CornerList[number - 1] : null;
        }
    }
}
