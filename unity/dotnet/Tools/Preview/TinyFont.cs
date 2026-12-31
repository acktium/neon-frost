using System;

namespace NeonFrost.Tools.Preview
{
    /// <summary>
    /// Hält eine eingebettete Kleinstschrift mit 5 x 7 Punkten je Zeichen (Spalten von links, unterstes Bit oben). Sie zeigt
    /// nur, wo Text steht und was darin steht; die Schrift des Spiels kommt vom Host.
    /// </summary>
    internal static class TinyFont
    {
        public const int Columns = 5;
        public const int Rows = 7;
        private const char First = ' ';
        private const string Hex =
            "000000000000005F00000007000700147F147F14242A7F2A12231308646236495620500008070300"
            + "001C2241000041221C002A1C7F1C2A08083E08080080703000080808080800006060002010080402"
            + "3E5149453E00427F400072494949462141494D331814127F1027454545393C4A4949314121110907"
            + "3649494936464949291E000014000000403400000008142241141414141400412214080201590906"
            + "3E415D594E7C1211127C7F494949363E414141227F4141413E7F494949417F090909013E41415173"
            + "7F0808087F00417F41002040413F017F081422417F404040407F021C027F7F0408107F3E4141413E"
            + "7F090909063E4151215E7F09192946264949493203017F01033F4040403F1F2040201F3F4038403F"
            + "631408146303047804036159494D43007F4141410204081020004141417F04020102044040404040"
            + "000307080020545478407F284444383844444428384444287F385454541800087E090218A4A49C78"
            + "7F0804047800447D40002040403D007F1028440000417F40007C047804787C080404783844444438"
            + "FC1824241818242418FC7C08040408485454542404043F44243C4040207C1C2040201C3C4030403C"
            + "44281028444C9090907C4464544C440008364100000077000000413608000201020402";

        /// <summary>Wahr: Dieser Punkt des Zeichens ist gesetzt. Umlaute bekommen zwei Punkte über den Grundbuchstaben.</summary>
        public static bool IsSet(char sign, int column, int row)
        {
            int umlaut = "äöüÄÖÜ".IndexOf(sign);
            if (umlaut >= 0)
            {
                return (row == 0 && (column == 1 || column == 3)) || (row > 0 && IsSet("aouAOU"[umlaut], column, row));
            }

            int index = (sign == 'ß' ? 'B' : sign) - First;
            if (index < 0 || index * Columns * 2 + Columns * 2 > Hex.Length)
            {
                index = '?' - First;
            }

            int bits = Convert.ToInt32(Hex.Substring((index * Columns + column) * 2, 2), 16);
            return (bits >> row & 1) != 0;
        }
    }
}
