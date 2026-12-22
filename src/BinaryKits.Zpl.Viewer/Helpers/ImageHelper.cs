using BinaryKits.Zpl.Label.Helpers;

using System;
using System.Buffers;

namespace BinaryKits.Zpl.Viewer.Helpers
{
    internal static class ImageHelper
    {
        private static readonly SearchValues<char> hexDigits = SearchValues.Create("0123456789ABCDEFabcdef");

        /// <param name="dataHex">Hex, <c>:Z64:</c>, <c>:B64:</c> or ACS data</param>
        /// <param name="bytesPerRow">Row length for ACS</param>
        /// <param name="verifyCrc">Check the CRC of <c>:Z64:</c>/<c>:B64:</c> data; throws <see cref="System.FormatException"/> on mismatch</param>
        public static byte[] GetImageBytes(string dataHex, int bytesPerRow, bool verifyCrc = false)
        {
            if (ZebraZ64CompressionHelper.TryUncompress(dataHex, verifyCrc, out byte[] bytes)
                || ZebraB64CompressionHelper.TryUncompress(dataHex, verifyCrc, out bytes))
            {
                return bytes;
            }

            if (IsHex(dataHex))
            {
                return dataHex.ToBytesFromHex();
            }

            return ZebraACSCompressionHelper.UncompressToBytes(dataHex, bytesPerRow);
        }

        /// <summary>
        /// Whether the text has only hexadecimal digits; also true for an empty text.
        /// </summary>
        public static bool IsHex(string text)
        {
            return !text.AsSpan().ContainsAnyExcept(hexDigits);
        }
    }
}
