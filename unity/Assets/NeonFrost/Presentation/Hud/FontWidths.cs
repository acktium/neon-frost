using System.Collections.Generic;

namespace NeonFrost.Presentation.Hud
{
    /// <summary>
    /// Kennt die Breite jedes Zeichens der Spielschrift (Assets/NeonFrost/Resources/Fonts/ui.ttf) in Tausendsteln der
    /// Schriftgröße. Ein Test vergleicht die Tabelle mit der Schriftdatei.
    /// </summary>
    internal static class FontWidths
    {
        /// <summary>Breite eines Zeichens, das nicht in der Tabelle steht; lieber zu viel als zu wenig.</summary>
        public const int Unknown = 900;

        private const int FirstBasic = 32;
        private const int FirstLatin = 160;

        // Leerzeichen bis Tilde.
        private static readonly IReadOnlyList<short> Basic = new short[]
        {
            200, 328, 297, 669, 563, 839, 675, 145, 291, 291, 398, 495, 264, 400, 275, 426, 566, 352, 544, 524, 570, 523, 523,
            481, 527, 525, 348, 312, 495, 495, 495, 482, 823, 630, 624, 607, 618, 598, 565, 613, 645, 260, 579, 616, 570, 715,
            673, 622, 593, 582, 613, 588, 574, 641, 601, 878, 604, 585, 551, 393, 426, 393, 458, 498, 209, 517, 553, 526, 553,
            536, 367, 543, 542, 255, 248, 512, 235, 826, 542, 555, 558, 558, 371, 487, 369, 538, 491, 743, 499, 476, 451, 329,
            179, 329, 513
        };

        // Ab dem geschützten Leerzeichen, mit allen Umlauten.
        private static readonly IReadOnlyList<short> Latin = new short[]
        {
            200, 328, 526, 609, 540, 687, 179, 468, 360, 850, 326, 529, 495, 400, 449, 278, 379, 495, 332, 323, 209, 548, 594,
            219, 151, 188, 358, 529, 813, 798, 907, 482, 630, 630, 630, 630, 630, 630, 935, 607, 598, 598, 598, 598, 260, 260,
            260, 260, 678, 672, 622, 622, 622, 622, 622, 430, 622, 641, 641, 641, 641, 585, 572, 563, 517, 517, 517, 517, 517,
            517, 834, 526, 537, 537, 537, 537, 221, 221, 221, 221, 538, 542, 541, 541, 541, 541, 541, 495, 530, 541, 541, 541,
            541, 476, 544, 476
        };

        public static int Of(char c)
        {
            if (c >= FirstLatin)
            {
                return c - FirstLatin < Latin.Count ? Latin[c - FirstLatin] : Unknown;
            }

            return c >= FirstBasic && c - FirstBasic < Basic.Count ? Basic[c - FirstBasic] : Unknown;
        }
    }
}
