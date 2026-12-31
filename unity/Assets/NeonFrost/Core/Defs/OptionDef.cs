using System.Collections.Generic;
using NeonFrost.Core.Content;

namespace NeonFrost.Core.Defs
{
    /// <summary>Nennt die Abschnitte des Optionsmenüs.</summary>
    public enum OptionGroup
    {
        Picture,
        Comfort,
        Sound,
        Controls
    }

    /// <summary>Beschreibt eine wählbare Stufe einer Option.</summary>
    public sealed class OptionChoiceDef
    {
        internal OptionChoiceDef(FieldReader r)
        {
            Id = r.Text("id", "Kennung, die in den Einstellungen gespeichert wird");
            Name = r.Text("name", "Name im Menü");
            Value = r.FloatOr("value", 0f, 10f, 1f, "Zahlenwert der Stufe, zum Beispiel Faktor, Zoom oder Dauer in Sekunden");
            LightFactor = r.FloatOr("lightFactor", 0f, 1f, 1f, "Faktor auf Lichtblitze der Welt");
            HurtFactor = r.FloatOr("hurtFactor", 0f, 1f, 1f, "Faktor auf die Trefferwarnung am Bildrand");
        }

        public string Id { get; }
        public string Name { get; }
        public float Value { get; }
        public float LightFactor { get; }
        public float HurtFactor { get; }
    }

    /// <summary>Beschreibt eine Zeile im Optionsmenü mit ihren Stufen und der Vorgabe.</summary>
    public sealed class OptionDef : Def
    {
        public OptionDef(DefReader reader) : base(reader.Id)
        {
            FieldReader r = reader.Fields;
            Name = r.Text("name", "Name im Menü");
            Help = reader.Describe("help", "Hilfetext unter der Zeile");
            Group = r.Enum<OptionGroup>("group", "Abschnitt im Menü");
            Order = r.Int("order", 0, 100, "Platz im Abschnitt");
            DefaultChoice = r.Text("defaultChoice", "Kennung der voreingestellten Stufe");
            var choices = new List<OptionChoiceDef>();
            var ids = new List<string>();
            foreach (FieldReader choice in r.ObjectList("choices", 2, 20, "wählbare Stufen"))
            {
                choices.Add(new OptionChoiceDef(choice));
                ids.Add(choices[choices.Count - 1].Id);
            }

            Choices = choices;
            if (r.Has("defaultChoice") && r.Has("choices") && !ids.Contains(DefaultChoice))
            {
                r.ReportRule("defaultChoice", "Vorgabe ist keine der Stufen", "\"" + DefaultChoice + "\"", string.Join(", ", ids),
                    ProblemFactory.DefaultConsequence, "Nenne eine der Kennungen aus choices.");
            }
        }

        public string Name { get; }
        public string Help { get; }
        public OptionGroup Group { get; }
        public int Order { get; }
        public string DefaultChoice { get; }
        public IReadOnlyList<OptionChoiceDef> Choices { get; }
    }
}
