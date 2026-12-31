using System;
using System.Collections.Generic;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;
using NeonFrost.Presentation.World;

namespace NeonFrost.Presentation.Frame
{
    /// <summary>Hält die Nachbearbeitungswerte, die für das ganze Bild gelten.</summary>
    public struct PostValues
    {
        /// <summary>Stärke des Überstrahlens; 1 ist normal.</summary>
        public float Bloom;

        /// <summary>1 volle Farbe, 0 grau.</summary>
        public float Saturation;

        /// <summary>Vollbildblitz 0..1 in FlashColor.</summary>
        public float Flash;

        public Rgba FlashColor;

        public static PostValues Default => new PostValues { Bloom = 1f, Saturation = 1f, Flash = 0f, FlashColor = Rgba.White };
    }

    /// <summary>Beschreibt die Linie zwischen den Bildhälften.</summary>
    public struct DividerLine
    {
        /// <summary>Wahr: Linie läuft von oben nach unten; falsch: von links nach rechts.</summary>
        public bool Vertical;

        /// <summary>Punkt auf der Linie (0..1), aus dem sie wächst: dort lief der Bruder weg.</summary>
        public float Origin;

        /// <summary>Gewachsener Anteil 0..1; 0 heißt: keine Linie.</summary>
        public float Growth;
    }

    /// <summary>Trägt alles, was Unity in einem Bild zeichnet; wird je Bild geleert und neu gefüllt.</summary>
    public sealed class FramePlan
    {
        public const int MaxViews = 2;

        private readonly ViewPlan[] _views = { new ViewPlan(), new ViewPlan() };
        private int _viewCount = 1;

        /// <summary>1 im gemeinsamen, 2 im geteilten Bild.</summary>
        public int ViewCount
        {
            get => _viewCount;
            set
            {
                if (value < 1 || value > MaxViews)
                {
                    throw new ArgumentOutOfRangeException(nameof(value), "Ein Bild hat 1 oder 2 Ansichten, nicht " + value + ".");
                }

                _viewCount = value;
            }
        }

        /// <summary>Welche Häuser zu sind; null, solange noch kein Bild der Ebene gebaut ist.</summary>
        internal RoofStates Roofs { get; set; }

        public List<UiItem> Ui { get; } = new List<UiItem>(256);

        public PostValues Post { get; set; } = PostValues.Default;

        /// <summary>0 = gemeinsames Bild, 1 = zwei fertige Hälften; schon weich gerechnet.</summary>
        public float SplitBlend { get; set; }

        public DividerLine Divider { get; set; }

        /// <summary>Ansicht 0 liegt links (bzw. oben), Ansicht 1 rechts (bzw. unten).</summary>
        public ViewPlan View(int index)
        {
            if (index < 0 || index >= _viewCount)
            {
                throw new ArgumentOutOfRangeException(nameof(index), "Ansicht " + index + " gibt es in diesem Bild nicht.");
            }

            return _views[index];
        }

        /// <summary>Die Ansicht, die diesem Bruder gehört; im gemeinsamen Bild die eine.</summary>
        public ViewPlan ViewOf(int brother)
        {
            return _viewCount == 2 && _views[1].Brother == brother ? _views[1] : _views[0];
        }

        /// <summary>Liegt dieser Ort unter einem geschlossenen Dach? Was dort steht, darf keine Anzeige verraten.</summary>
        public bool IsUnderRoof(Vec2 pos)
        {
            return Roofs != null && Roofs.Hides(pos);
        }

        /// <summary>Wohin Karte und Wegweiser zeigen, siehe RoofStates.PlaceToShow.</summary>
        public Vec2 PlaceToShow(FloorState floor, int id, Vec2 pos)
        {
            return Roofs == null ? pos : Roofs.PlaceToShow(floor, id, pos);
        }

        /// <summary>Stellt alles auf leer, ohne neuen Speicher anzufordern.</summary>
        public void Clear()
        {
            for (int i = 0; i < _views.Length; i++)
            {
                _views[i].Clear();
            }

            _viewCount = 1;
            Ui.Clear();
            Post = PostValues.Default;
            SplitBlend = 0f;
            Divider = default;
        }
    }
}
