using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;

namespace NeonFrost.Core.Content
{
    /// <summary>Sammelt alle Fehler eines Ladevorgangs, statt beim ersten abzubrechen.</summary>
    public sealed class ProblemList : IReadOnlyList<ContentProblem>
    {
        private readonly List<ContentProblem> items = new List<ContentProblem>();

        public int Count => items.Count;
        public bool IsEmpty => items.Count == 0;
        public ContentProblem this[int index] => items[index];

        public void Add(ContentProblem problem)
        {
            items.Add(problem ?? throw new ArgumentNullException(nameof(problem)));
        }

        /// <summary>Alle Meldungen untereinander, mit einer Leerzeile dazwischen.</summary>
        public string Format()
        {
            var text = new StringBuilder();
            foreach (ContentProblem problem in items)
            {
                if (text.Length > 0)
                {
                    text.Append("\n\n");
                }

                text.Append(problem.Format());
            }

            return text.ToString();
        }

        public IEnumerator<ContentProblem> GetEnumerator()
        {
            return items.GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }
    }
}
