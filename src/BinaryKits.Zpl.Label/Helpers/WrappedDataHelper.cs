using System;

namespace BinaryKits.Zpl.Label.Helpers
{
    /// <summary>
    /// The <c>:id:data:crc</c> format shared by B64 and Z64
    /// </summary>
    internal static class WrappedDataHelper
    {
        /// <summary>
        /// Find <c>:id:data:crc</c> in a text. The data ends at the last colon followed by a hexadecimal digit.
        /// </summary>
        /// <param name="text"></param>
        /// <param name="header"><c>:B64:</c> or <c>:Z64:</c></param>
        /// <param name="base64">Data without white space</param>
        /// <param name="crcHex">Every hexadecimal digit after the data</param>
        /// <returns></returns>
        public static bool TryParse(ReadOnlySpan<char> text, string header, out ReadOnlySpan<char> base64, out ReadOnlySpan<char> crcHex)
        {
            int index;
            while ((index = text.IndexOf(header, StringComparison.Ordinal)) >= 0)
            {
                text = text.Slice(index + header.Length);

                ReadOnlySpan<char> data = text.Slice(0, IndexOfWhiteSpace(text));

                for (var colon = data.LastIndexOf(':'); colon > 0; colon = data.Slice(0, colon).LastIndexOf(':'))
                {
                    ReadOnlySpan<char> crc = data.Slice(colon + 1);
                    var crcLength = 0;

                    while (crcLength < crc.Length && char.IsAsciiHexDigit(crc[crcLength]))
                    {
                        crcLength++;
                    }

                    if (crcLength > 0)
                    {
                        base64 = data.Slice(0, colon);
                        crcHex = crc.Slice(0, crcLength);
                        return true;
                    }
                }

                // Later headers before the white space have the same colons, so they fail too
                text = text.Slice(data.Length);
            }

            base64 = default;
            crcHex = default;
            return false;
        }

        public static string Wrap(string header, string base64)
        {
            return string.Concat(header, base64, ":", Crc16.ComputeHex(base64));
        }

        /// <summary>
        /// Throws <see cref="FormatException"/> when <paramref name="crcHex"/> (1 to 4 hex digits) is not the
        /// CRC-16/CCITT-XMODEM of the ASCII text <paramref name="base64"/>.
        /// </summary>
        public static void VerifyCrc(ReadOnlySpan<char> base64, ReadOnlySpan<char> crcHex)
        {
            var actual = Crc16.Compute(base64);
            if (crcHex.Length > 4 || Convert.ToUInt16(crcHex.ToString(), 16) != actual)
            {
                throw new FormatException($"CRC {crcHex} does not match the data CRC {actual:X4}");
            }
        }

        private static int IndexOfWhiteSpace(ReadOnlySpan<char> text)
        {
            for (var i = 0; i < text.Length; i++)
            {
                if (char.IsWhiteSpace(text[i]))
                {
                    return i;
                }
            }

            return text.Length;
        }
    }
}
