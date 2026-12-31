using NeonFrost.Core.Math;

namespace NeonFrost.Core.Model
{
    /// <summary>Nennt die Form einer Ansage und zugleich der Fläche, in der sie trifft.</summary>
    public enum AttackShape
    {
        /// <summary>Linie der Länge LengthPx und halben Breite HalfWidthPx: Schuss, Ansturm, Kette.</summary>
        Line,

        /// <summary>Kreissektor mit Radius LengthPx und halbem Winkel HalfAngle: Schlag.</summary>
        Sector,

        /// <summary>Kreis um Origin mit Radius LengthPx: Stampfstoß, Schockwelle.</summary>
        Circle
    }

    /// <summary>Nennt, was in der Fläche geschieht; nur für die Zeichnung, der Treffer folgt allein der Form.</summary>
    public enum AttackPattern
    {
        /// <summary>Die ganze Fläche trifft auf einmal.</summary>
        None,

        /// <summary>Kugeln fliegen als Ring nach außen.</summary>
        Ring,

        /// <summary>Arms Strahlen aus Kugeln drehen in Richtung TurnSign, der erste beginnt in Direction.</summary>
        Spiral,

        /// <summary>Ein Strahl streicht in Richtung TurnSign über den Sektor.</summary>
        Sweep
    }

    /// <summary>
    /// Beschreibt einen angesagten Angriff: Form, Richtung, Sperrzeitpunkt und Trefferfläche. Die Zeichnung der Ansage und
    /// der Treffer benutzen dasselbe Objekt; darum kann eine Ansage nicht lügen. Nur AttackDirector führt seine Uhr.
    /// </summary>
    public sealed class AttackPlan
    {
        internal AttackPlan(int sourceId, int targetId, AttackRightKind kind, AttackShape shape, float windupSeconds,
            float lockSeconds)
        {
            SourceId = sourceId;
            TargetId = targetId;
            Kind = kind;
            Shape = shape;
            WindupTotal = windupSeconds;
            WindupLeft = windupSeconds;
            LockSeconds = lockSeconds;
        }

        /// <summary>Angreifer: Figur oder Geschütz.</summary>
        public int SourceId { get; }

        public int TargetId { get; }

        /// <summary>Welches Angriffsrecht er braucht.</summary>
        public AttackRightKind Kind { get; }

        public AttackShape Shape { get; }

        /// <summary>Volle Dauer der Ansage in Sekunden.</summary>
        public float WindupTotal { get; }

        /// <summary>Restliche Sekunden, bis der Angriff geschieht.</summary>
        public float WindupLeft { get; internal set; }

        /// <summary>So viele Sekunden vor dem Angriff rasten Ort und Richtung ein. Gleich WindupTotal heißt: sofort.</summary>
        public float LockSeconds { get; }

        /// <summary>Ab wo die Form beginnt, in Weltpixeln.</summary>
        public Vec2 Origin { get; internal set; }

        /// <summary>Richtung, Länge 1; beim Kreis ohne Bedeutung.</summary>
        public Vec2 Direction { get; internal set; } = Vec2.Down;

        public float LengthPx { get; internal set; }

        /// <summary>Halbe Breite einer Linie in Pixeln.</summary>
        public float HalfWidthPx { get; internal set; }

        /// <summary>Halber Winkel eines Sektors im Bogenmaß; bei einer Linie die größte Streuung der Kugeln.</summary>
        public float HalfAngle { get; internal set; }

        public AttackPattern Pattern { get; internal set; }

        /// <summary>Zahl der Strahlen einer Spirale.</summary>
        public int Arms { get; internal set; }

        /// <summary>Drehrichtung von Spirale und Schwenk: 1 im Uhrzeigersinn auf dem Bildschirm, -1 dagegen.</summary>
        public float TurnSign { get; internal set; } = 1f;

        /// <summary>Wahr: Richtung und Ort ändern sich nicht mehr, Ausweichen lohnt sich.</summary>
        public bool IsLocked => WindupLeft <= LockSeconds;

        /// <summary>Wahr: Die Ansage ist abgelaufen, der Angriff geschieht in diesem Schritt.</summary>
        public bool IsDue => WindupLeft <= 0f;

        /// <summary>Fortschritt der Ansage 0 bis 1.</summary>
        public float Progress => WindupTotal > 0f ? MathUtil.Clamp01(1f - WindupLeft / WindupTotal) : 1f;

        /// <summary>Berührt ein Körperkreis die angesagte Fläche? Genau diese Frage entscheidet auch über den Treffer.</summary>
        public bool Covers(Vec2 center, float radius)
        {
            switch (Shape)
            {
                case AttackShape.Line:
                    return Geometry.DistanceToSegment(center, Origin, Origin + Direction * LengthPx) <= HalfWidthPx + radius;
                case AttackShape.Sector:
                    return Geometry.CircleOverlapsSector(center, radius, Origin, Direction, HalfAngle, LengthPx);
                default:
                    return Vec2.Distance(center, Origin) <= LengthPx + radius;
            }
        }
    }
}
