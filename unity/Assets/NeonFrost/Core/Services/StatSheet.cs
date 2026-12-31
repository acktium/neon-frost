using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace NeonFrost.Core.Services
{
    /// <summary>
    /// Nennt jeden Wert, den etwas verändern kann. Die ersten Einträge heißen wie StatKind und stehen in derselben Reihenfolge
    /// (Test), damit der Baustein stat_factor sie aus JSON lesen kann. Preise rechnet die Ökonomie ebenso.
    /// </summary>
    internal enum Stat
    {
        MoveSpeed,
        DamageTaken,
        ExplosionDamageTaken,
        MeleeDamage,
        MeleeReach,
        RollCooldown,
        AbilityCooldown,
        ExplosionRadius,
        AmmoGain,
        CreditGain,
        CreditPickupRange,
        ReviveTime,

        // Ab hier: Werte, die nur eigene Bausteine und Zustände verändern.
        /// <summary>Schaden aller Angriffe.</summary>
        Damage,

        /// <summary>Anteil der Treffer mit Krit, Grundwert 0.</summary>
        CritChance,

        /// <summary>Schadensfaktor eines Krits.</summary>
        CritDamage,

        /// <summary>Anteil der Schüsse, die keine Munition kosten, Grundwert 0.</summary>
        FreeShotChance,

        /// <summary>Abpraller für Geschosse ohne eigene, Grundwert 0.</summary>
        ExtraBounces,

        /// <summary>Hörweite der Schritte.</summary>
        StepNoise,

        /// <summary>Laden der Fähigkeit je Sekunde.</summary>
        AbilityRecharge,

        /// <summary>Überraschungsfaktor gegen Ahnungslose.</summary>
        UnawareDamage,

        /// <summary>Haltezeit an verriegelten Türen in Sekunden.</summary>
        DoorHackSeconds,

        /// <summary>Haltezeit an Safe, Terminal und Geldautomat in Sekunden.</summary>
        MachineHackSeconds,

        /// <summary>Haltezeit am Mainframe in Sekunden.</summary>
        MainframeHackSeconds,

        Price
    }

    /// <summary>Nennt die drei erlaubten Quellenarten. Eine vierte Art gibt es mit Absicht nicht.</summary>
    internal enum StatSourceKind
    {
        /// <summary>Klasse und Implantate.</summary>
        Permanent,

        /// <summary>Was gleich wieder vergeht: Item, Zustand, Haltung, Nähe zum Bruder.</summary>
        Temporary,

        /// <summary>Was von außen kommt: Waffe, Boden, Wetter, Ebene.</summary>
        Surroundings
    }

    /// <summary>
    /// Berechnet einen veränderlichen Wert aus Grundwert und benannten Quellen: erst Zuschläge, dann Faktoren.
    /// Ein Blatt entsteht für eine Frage und wird danach verworfen; FloorContext hält eines zum Wiederverwenden.
    /// </summary>
    internal sealed class StatSheet
    {
        private readonly List<Entry> entries = new List<Entry>();
        private float baseValue;
        private float sum;
        private float product;

        public Stat Stat { get; private set; }

        public float Value => (baseValue + sum) * product;

        /// <summary>Beginnt eine neue Rechnung und vergisst die alte.</summary>
        public StatSheet Start(Stat stat, float value)
        {
            Stat = stat;
            baseValue = value;
            sum = 0f;
            product = 1f;
            entries.Clear();
            return this;
        }

        /// <summary>Faktor; 1 wird nicht aufgeführt.</summary>
        public void Multiply(StatSourceKind kind, string source, float factor)
        {
            if (factor != 1f)
            {
                product *= factor;
                entries.Add(new Entry(kind, source, factor, isFactor: true));
            }
        }

        /// <summary>Zuschlag auf den Grundwert; 0 wird nicht aufgeführt.</summary>
        public void Add(StatSourceKind kind, string source, float amount)
        {
            if (amount != 0f)
            {
                sum += amount;
                entries.Add(new Entry(kind, source, amount, isFactor: false));
            }
        }

        /// <summary>Rechenweg auf Deutsch: "297 = 265 × 1,12 (Reflexbeine)".</summary>
        public string Explain()
        {
            var text = new StringBuilder();
            text.Append(Format(Value)).Append(" = ").Append(Format(baseValue));
            AppendAmounts(text);
            for (StatSourceKind kind = StatSourceKind.Permanent; kind <= StatSourceKind.Surroundings; kind++)
            {
                AppendFactors(text, kind);
            }

            return text.ToString();
        }

        private void AppendAmounts(StringBuilder text)
        {
            foreach (Entry entry in entries)
            {
                if (!entry.IsFactor)
                {
                    text.Append(" + ").Append(Format(entry.Amount)).Append(" (").Append(entry.Source).Append(')');
                }
            }
        }

        private void AppendFactors(StringBuilder text, StatSourceKind kind)
        {
            foreach (Entry entry in entries)
            {
                if (entry.IsFactor && entry.Kind == kind)
                {
                    text.Append(" × ").Append(Format(entry.Amount)).Append(" (").Append(entry.Source).Append(')');
                }
            }
        }

        private static string Format(float value)
        {
            return value.ToString("0.##", CultureInfo.InvariantCulture).Replace('.', ',');
        }

        /// <summary>Hält einen Summanden oder Faktor samt dem Namen, unter dem Explain ihn nennt.</summary>
        private readonly struct Entry
        {
            public readonly StatSourceKind Kind;
            public readonly string Source;
            public readonly float Amount;
            public readonly bool IsFactor;

            public Entry(StatSourceKind kind, string source, float amount, bool isFactor)
            {
                Kind = kind;
                Source = source;
                Amount = amount;
                IsFactor = isFactor;
            }
        }
    }
}
