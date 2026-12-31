using System.Collections.Generic;
using NeonFrost.Core.Content;
using NeonFrost.Core.Model;
using NeonFrost.Core.Services;

namespace NeonFrost.Core.Api
{
    /// <summary>Beschreibt für das Menü, wie ein Bruder in einem gespeicherten Lauf dasteht.</summary>
    public sealed class SavedBrother
    {
        internal SavedBrother(ContentDb content, BrotherLoadout loadout)
        {
            Loadout = loadout;
            MaxHealth = LoadoutStats.MaxHealthOf(content, loadout);
            StartHealth = LoadoutStats.StartHealthOf(content, loadout);
        }

        /// <summary>Gepäck samt Klasse, Waffen, Items und Implantaten.</summary>
        public BrotherLoadout Loadout { get; }

        public BrotherId Brother => Loadout.Brother;
        public float Health => System.MathF.Min(Loadout.Health, MaxHealth);
        public float MaxHealth { get; }

        /// <summary>Leben, mit dem es beim Fortsetzen wirklich losgeht: Jede Ebene beginnt mindestens mit einem festen Anteil.</summary>
        public float StartHealth { get; }

        internal static IReadOnlyList<SavedBrother> AllOf(ContentDb content, RunState run)
        {
            var brothers = new List<SavedBrother>();
            for (int i = 0; i < RunState.BrotherCount; i++)
            {
                if (run.LoadoutOf((BrotherId)i) != null)
                {
                    brothers.Add(new SavedBrother(content, run.LoadoutOf((BrotherId)i)));
                }
            }

            return brothers;
        }
    }
}
