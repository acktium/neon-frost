using NeonFrost.Core.Math;

namespace NeonFrost.Core.Model
{
    /// <summary>Hält den Alarm der Ebene und die Verstärkung, die er ruft.</summary>
    public sealed class AlarmState
    {
        /// <summary>Restliche Sekunden Alarm; 0 heißt: ruhig. Erneutes Auslösen setzt sie auf den vollen Wert.</summary>
        public float Left { get; internal set; }

        /// <summary>Wo er ausgelöst wurde.</summary>
        public Vec2 Pos { get; internal set; }

        /// <summary>Wie oft er auf dieser Ebene losging; 0 heißt: bisher leise.</summary>
        public int Count { get; internal set; }

        /// <summary>Sekunden, bis wieder eine Wache vor dem Sperrbereich warnen darf.</summary>
        public float WarnPauseLeft { get; internal set; }

        /// <summary>Gesammelter Lärm, der Verstärkung herbeiruft.</summary>
        public float Noise { get; internal set; }

        /// <summary>Sekunden, bis die gerufene Verstärkung da ist; 0 ohne.</summary>
        public float ReinforcementLeft { get; internal set; }

        /// <summary>Zahl der schon gerufenen Verstärkungen.</summary>
        public int Reinforcements { get; internal set; }

        public bool IsActive => Left > 0f;

        /// <summary>Wo der Lärm die Verstärkung gerufen hat; dorthin kommt sie, auch wenn später anderswo Alarm losgeht.</summary>
        public Vec2 ReinforcementPos { get; internal set; }

        /// <summary>Wie oft sie schon vergeblich einen Eingang außer Sicht gesucht hat.</summary>
        public int ReinforcementTries { get; internal set; }
    }
}
