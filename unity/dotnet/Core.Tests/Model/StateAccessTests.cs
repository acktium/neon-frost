using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using NeonFrost.Core.Model;
using NUnit.Framework;

namespace NeonFrost.Core.Tests.Model
{
    /// <summary>
    /// Prüft A3 und A4 an der gebauten Assembly. Die Textsuche der Regelprüfung lässt sich durch Schreibweisen umgehen, das hier nicht.
    /// </summary>
    public sealed class StateAccessTests
    {
        private const BindingFlags Visible = BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly;
        private const BindingFlags Shared = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.DeclaredOnly;

        private static readonly Type[] CoreTypes = typeof(RunState).Assembly.GetTypes()
            .Where(type => !type.IsDefined(typeof(CompilerGeneratedAttribute), false)).ToArray();

        [Test]
        public void NobodyOutsideCanChangeTheState()
        {
            var open = new List<string>();
            foreach (Type type in CoreTypes.Where(type => type.IsVisible && type.Namespace.StartsWith("NeonFrost.Core.Model")))
            {
                open.AddRange(type.GetProperties(Visible).Where(property => property.GetSetMethod() != null)
                    .Select(property => type.Name + "." + property.Name + " hat einen öffentlichen Setter"));
                open.AddRange(type.GetProperties(Visible).Where(property => IsReadable(property) && IsChangeable(property.PropertyType))
                    .Select(property => type.Name + "." + property.Name + " gibt eine änderbare Liste heraus"));
                open.AddRange(type.GetFields(Visible).Where(field => !type.IsEnum && (!field.IsInitOnly || IsChangeable(field.FieldType)))
                    .Select(field => type.Name + "." + field.Name + " ist ein änderbares Feld"));
                open.AddRange(type.GetMethods(Visible).Where(method => !method.IsSpecialName && method.ReturnType == typeof(void))
                    .Select(method => type.Name + "." + method.Name + " ist öffentlich und ändert etwas"));
            }

            Assert.That(open, Is.Empty);
        }

        [Test]
        public void NothingStaticRemembersAnything()
        {
            var changeable = new List<string>();
            foreach (Type type in CoreTypes.Where(type => !type.IsEnum))
            {
                changeable.AddRange(type.GetFields(Shared)
                    .Where(field => !field.IsLiteral && (!field.IsInitOnly || IsChangeable(field.FieldType)))
                    .Where(field => !field.IsDefined(typeof(CompilerGeneratedAttribute), false))
                    .Select(field => type.Name + "." + field.Name));
            }

            Assert.That(changeable, Is.Empty);
        }

        private static bool IsReadable(PropertyInfo property)
        {
            return property.GetGetMethod() != null;
        }

        private static bool IsChangeable(Type type)
        {
            bool isCollection = type.IsArray || typeof(IList).IsAssignableFrom(type) || typeof(IDictionary).IsAssignableFrom(type);
            return isCollection || type.IsGenericType && (type.GetGenericTypeDefinition() == typeof(HashSet<>)
                || type.GetGenericTypeDefinition() == typeof(Queue<>) || type.GetGenericTypeDefinition() == typeof(IList<>));
        }
    }
}
