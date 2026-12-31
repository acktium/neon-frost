using System;
using NeonFrost.Core.Api;
using NeonFrost.Core.Math;

namespace NeonFrost.Presentation.Input
{
    /// <summary>Sagt, was der Zielwert eines Bruders bedeutet.</summary>
    public enum AimKind
    {
        /// <summary>Kein Ziel vorgegeben; der Kern nimmt Laufrichtung oder letzte Richtung.</summary>
        None,

        /// <summary>Mauspunkt im logischen Bild 1280 x 720.</summary>
        ScreenPoint,

        /// <summary>Einheitsvektor vom rechten Stick.</summary>
        Direction
    }

    /// <summary>Nennt die Menü-Eingaben als Bitfeld.</summary>
    [Flags]
    public enum MenuButtons
    {
        None = 0,
        Up = 1,
        Down = 2,
        Left = 4,
        Right = 8,
        Confirm = 16,
        Back = 32,
        Pause = 64
    }

    /// <summary>Trägt die Menü-Eingaben eines Bildes; Richtungen kommen beim Halten wiederholt.</summary>
    public readonly struct MenuInput
    {
        public readonly MenuButtons Pressed;

        /// <summary>Mauszeiger im logischen Bild; nur gültig, wenn HasPointer wahr ist.</summary>
        public readonly Vec2 Pointer;

        public readonly bool HasPointer;
        public readonly bool PointerMoved;
        public readonly bool PointerClicked;

        public MenuInput(MenuButtons pressed)
            : this(pressed, Vec2.Zero, false, false, false)
        {
        }

        public MenuInput(MenuButtons pressed, Vec2 pointer, bool hasPointer, bool pointerMoved, bool pointerClicked)
        {
            Pressed = pressed;
            Pointer = pointer;
            HasPointer = hasPointer;
            PointerMoved = pointerMoved;
            PointerClicked = pointerClicked;
        }

        public bool Has(MenuButtons button)
        {
            return (Pressed & button) != 0;
        }

        public MenuInput With(MenuButtons more)
        {
            return new MenuInput(Pressed | more, Pointer, HasPointer, PointerMoved, PointerClicked);
        }
    }

    /// <summary>Trägt die Spieleingabe eines Bruders für ein Bild, noch ohne Bezug zur Welt.</summary>
    public readonly struct BrotherInput
    {
        /// <summary>Laufrichtung, Länge höchstens 1.</summary>
        public readonly Vec2 Move;

        public readonly AimKind AimKind;
        public readonly Vec2 Aim;
        public readonly Buttons Held;

        /// <summary>In diesem Bild gedrückt.</summary>
        public readonly Buttons Pressed;

        /// <summary>Rasten des Mausrads: positiv nächstes, negativ voriges Item.</summary>
        public readonly int ItemSteps;

        public BrotherInput(Vec2 move, AimKind aimKind, Vec2 aim, Buttons held, Buttons pressed, int itemSteps)
        {
            Move = move;
            AimKind = aimKind;
            Aim = aim;
            Held = held;
            Pressed = pressed;
            ItemSteps = itemSteps;
        }
    }

    /// <summary>Hält, was ein Gerät in einem Bild meldet, übersetzt in Aktionen, aber noch ohne Druckkanten.</summary>
    internal struct DeviceSample
    {
        public Vec2 Move;
        public AimKind AimKind;
        public Vec2 Aim;
        public Buttons Held;
        public MenuButtons Menu;
        public int ItemSteps;
    }
}
