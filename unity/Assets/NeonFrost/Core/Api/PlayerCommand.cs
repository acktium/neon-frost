using System;
using NeonFrost.Core.Math;

namespace NeonFrost.Core.Api
{
    /// <summary>Benennt die Tasten eines Bruders, unabhängig vom Gerät.</summary>
    [Flags]
    public enum Buttons
    {
        None = 0,
        Fire = 1,
        Melee = 2,
        Dodge = 4,
        Interact = 8,
        Ability = 16,
        SwitchGun = 32,
        UseItem = 64,
        NextItem = 128,
        PrevItem = 256,
        Sneak = 512,
        Distract = 1024,

        // Für das Nachladen von Hand; ohne Belegung bleibt es beim automatischen Nachladen.
        Reload = 2048,

        // Nächster Hack des Netzläufers; andere Klassen haben keinen.
        NextHack = 4096
    }

    /// <summary>Trägt die Eingabe eines Bruders für genau einen Schritt.</summary>
    public readonly struct PlayerCommand
    {
        /// <summary>Laufrichtung, Länge höchstens 1 (der Konstruktor kürzt).</summary>
        public readonly Vec2 Move;

        /// <summary>Zielpunkt in Weltpixeln (Maus) oder Richtung (Stick), siehe AimIsPoint.</summary>
        public readonly Vec2 Aim;

        /// <summary>Wahr: Aim ist ein Punkt von der Maus, keine Zielhilfe.</summary>
        public readonly bool AimIsPoint;

        /// <summary>Gehaltene Tasten.</summary>
        public readonly Buttons Held;

        /// <summary>Druckkanten: jede genau einmal, im Schritt des Drückens.</summary>
        public readonly Buttons Pressed;

        public PlayerCommand(Vec2 move, Vec2 aim, bool aimIsPoint, Buttons held, Buttons pressed)
        {
            Move = move.ClampLength(1f);
            Aim = aim;
            AimIsPoint = aimIsPoint;
            Held = held;
            Pressed = pressed;
        }
    }

    /// <summary>Bündelt die Eingaben beider Brüder für einen Schritt.</summary>
    public readonly struct TickInput
    {
        public readonly PlayerCommand First;
        public readonly PlayerCommand Second;

        public TickInput(PlayerCommand first, PlayerCommand second)
        {
            First = first;
            Second = second;
        }
    }
}
