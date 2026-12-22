using System;

namespace BinaryKits.Zpl.Label.Helpers
{
    /// <summary>
    /// B64 Data Compression Scheme for ~DG and ~DB Commands Raw data is encoded using Base64 A CRC is calculated across
    /// the Base64-encoded data. If the CRC-check fails or the download is aborted, the object can be invalidated by the
    /// printer. This scheme is not very efficient and only added for compatibility reasons.
    /// </summary>
    public static class ZebraB64CompressionHelper
    {
        private const string Header = ":B64:";

        public static string Compress(string hexData)
        {
            return Compress(hexData.ToBytesFromHex());
        }

        public static string Compress(byte[] bytes)
        {
            return WrappedDataHelper.Wrap(Header, Convert.ToBase64String(bytes));
        }

        public static byte[] Uncompress(string hexData)
        {
            return Uncompress(hexData, false);
        }

        /// <summary>
        /// Decodes <c>:B64:data:crc</c>.
        /// </summary>
        /// <param name="hexData">B64 encoded data</param>
        /// <param name="verifyCrc">Check the CRC-16/CCITT-XMODEM of the Base64 text; throws <see cref="FormatException"/> on mismatch</param>
        public static byte[] Uncompress(string hexData, bool verifyCrc)
        {
            if (!TryUncompress(hexData, verifyCrc, out var bytes))
            {
                throw new FormatException("Hex string not in B64 format");
            }

            return bytes;
        }

        /// <summary>
        /// Decodes <c>:B64:data:crc</c>, or returns <see langword="false"/> when the text is not in that format.
        /// </summary>
        /// <param name="hexData">B64 encoded data</param>
        /// <param name="verifyCrc">Check the CRC-16/CCITT-XMODEM of the Base64 text; throws <see cref="FormatException"/> on mismatch</param>
        /// <param name="bytes"></param>
        public static bool TryUncompress(string hexData, bool verifyCrc, out byte[] bytes)
        {
            return TryUncompress(hexData, verifyCrc, int.MaxValue, out bytes);
        }

        /// <summary>
        /// Decodes <c>:B64:data:crc</c>, or returns <see langword="false"/> when the text is not in that format.
        /// </summary>
        /// <param name="hexData">B64 encoded data</param>
        /// <param name="verifyCrc">Check the CRC-16/CCITT-XMODEM of the Base64 text; throws <see cref="FormatException"/> on mismatch</param>
        /// <param name="maxLength">Longer data is not decoded</param>
        /// <param name="bytes"><see langword="null"/> when there are more than <paramref name="maxLength"/> bytes</param>
        public static bool TryUncompress(string hexData, bool verifyCrc, int maxLength, out byte[] bytes)
        {
            if (!WrappedDataHelper.TryParse(hexData, Header, out var base64, out var crcHex))
            {
                bytes = null;
                return false;
            }

            if (verifyCrc)
            {
                WrappedDataHelper.VerifyCrc(base64, crcHex);
            }

            // Up to 2 bytes are padding
            if (base64.Length / 4 * 3L - 2 > maxLength)
            {
                bytes = null;
                return true;
            }

            bytes = ByteHelper.FromBase64(base64);
            if (bytes.Length > maxLength)
            {
                bytes = null;
            }

            return true;
        }
    }
}
