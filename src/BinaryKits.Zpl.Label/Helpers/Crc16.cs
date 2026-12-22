using System;

namespace BinaryKits.Zpl.Label.Helpers
{
    /// <summary>
    /// Calculate Crc16 Checksum.
    /// </summary>
    internal static class Crc16
    {
        private static readonly ushort[] crc16_table = CreateTable();

        /// <summary>
        /// Checksum of ASCII text, one byte per character
        /// </summary>
        /// <param name="text"></param>
        /// <returns></returns>
        public static ushort Compute(ReadOnlySpan<char> text)
        {
            ushort crc = 0;
            foreach (char c in text)
            {
                crc = (ushort)((crc << 8) ^ crc16_table[(crc >> 8) ^ (byte)c]);
            }

            return crc;
        }

        public static string ComputeHex(ReadOnlySpan<char> text)
        {
            return Compute(text).ToString("x4");
        }

        private static ushort[] CreateTable()
        {
            var table = new ushort[256];

            for (var i = 0; i < table.Length; i++)
            {
                var crc = i << 8;
                for (var bit = 0; bit < 8; bit++)
                {
                    crc = (crc & 0x8000) != 0 ? (crc << 1) ^ 0x1021 : crc << 1;
                }

                table[i] = (ushort)crc;
            }

            return table;
        }
    }
}
