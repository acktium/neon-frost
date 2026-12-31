using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NeonFrost.Core.Math;
using NeonFrost.Core.Model;

namespace NeonFrost.Core.Tests.Support
{
    /// <summary>
    /// Rechnet eine Prüfsumme über den ganzen Zustand. Sie geht per Reflexion durch alle öffentlichen Eigenschaften der
    /// Model-Klassen; ein neues Feld zählt also von selbst mit. Inhalte (Defs) sind unveränderlich und zählen nur mit Kennung.
    /// </summary>
    internal static class StateHash
    {
        private const ulong Offset = 14695981039346656037UL;
        private const ulong Prime = 1099511628211UL;

        private static readonly ConcurrentDictionary<Type, PropertyInfo[]> Cache = new ConcurrentDictionary<Type, PropertyInfo[]>();

        public static ulong Of(RunState run, FloorState floor)
        {
            ulong hash = OfFloor(floor);
            Add(ref hash, run);
            return hash;
        }

        /// <summary>Nur die Ebene, ohne Startzahl: So zeigt sich, ob verschiedene Seeds wirklich verschieden spielen.</summary>
        public static ulong OfFloor(FloorState floor)
        {
            ulong hash = Offset;
            Add(ref hash, floor);
            for (int y = 0; y < floor.Map.Height; y++)
            {
                for (int x = 0; x < floor.Map.Width; x++)
                {
                    Add(ref hash, floor.Map.At(x, y).Id);
                    Add(ref hash, floor.Map.HealthAt(x, y));
                }
            }

            return hash;
        }

        private static void Add(ref ulong hash, object value)
        {
            switch (value)
            {
                case null:
                    Mix(ref hash, 0UL);
                    return;
                case string text:
                    foreach (char sign in text)
                    {
                        Mix(ref hash, sign);
                    }

                    return;
                case float number:
                    Mix(ref hash, (uint)BitConverter.SingleToInt32Bits(number));
                    return;
                case Vec2 vector:
                    Add(ref hash, vector.X);
                    Add(ref hash, vector.Y);
                    return;
                case Defs.Def def:
                    Add(ref hash, def.Id);
                    return;
                case IEnumerable list:
                    foreach (object item in list)
                    {
                        Add(ref hash, item);
                    }

                    return;
            }

            Type type = value.GetType();
            if (type.IsPrimitive || type.IsEnum)
            {
                Mix(ref hash, unchecked((ulong)Convert.ToDecimal(value).GetHashCode()));
            }
            else if (type.Namespace == typeof(Actor).Namespace && type != typeof(TileMap))
            {
                AddProperties(ref hash, value, type);
            }
        }

        private static void AddProperties(ref ulong hash, object value, Type type)
        {
            foreach (PropertyInfo property in PropertiesOf(type))
            {
                Add(ref hash, property.GetValue(value));
            }

            if (value is StatusState status)
            {
                foreach (StatusKind kind in (StatusKind[])Enum.GetValues(typeof(StatusKind)))
                {
                    Add(ref hash, status.Left(kind));
                }
            }

            if (value is RunState run)
            {
                Add(ref hash, run.LoadoutOf(BrotherId.Big));
                Add(ref hash, run.LoadoutOf(BrotherId.Small));
            }
        }

        private static PropertyInfo[] PropertiesOf(Type type)
        {
            if (!Cache.TryGetValue(type, out PropertyInfo[] properties))
            {
                properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                    .Where(property => property.GetIndexParameters().Length == 0)
                    .OrderBy(property => property.Name, StringComparer.Ordinal)
                    .ToArray();
                Cache.TryAdd(type, properties);
            }

            return properties;
        }

        private static void Mix(ref ulong hash, ulong value)
        {
            hash = unchecked((hash ^ value) * Prime);
        }
    }
}
