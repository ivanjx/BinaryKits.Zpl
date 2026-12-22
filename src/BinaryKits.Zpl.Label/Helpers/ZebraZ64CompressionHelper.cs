using System;
using System.Buffers;
using System.IO;
using System.IO.Compression;
using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("BinaryKits.Zpl.Label.UnitTest")]

namespace BinaryKits.Zpl.Label.Helpers
{
    /// <summary>
    /// Z64 Data Compression Scheme for ~DG and ~DB Commands First compresses the data using the LZ77 algorithm to
    /// reduce its size, then compressed data is then encoded using Base64 A CRC is calculated across the Base64-encoded
    /// data. If the CRC-check fails or the download is aborted, the object can be invalidated by the printer. reduces
    /// the actual number of data bytes and the amount of time required to download graphic images and bitmapped fonts
    /// with the ~DG and ~DB commands
    /// </summary>
    public static class ZebraZ64CompressionHelper
    {
        private const string Header = ":Z64:";

        public static string Compress(string hexData)
        {
            return Compress(hexData.ToBytesFromHex());
        }

        public static string Compress(byte[] bytes)
        {
            using (var ms = new MemoryStream())
            {
                using (var compressor = new ZLibStream(ms, CompressionLevel.SmallestSize, true))
                {
                    compressor.Write(bytes, 0, bytes.Length);
                }

                return WrappedDataHelper.Wrap(Header, Convert.ToBase64String(ms.GetBuffer(), 0, (int)ms.Length));
            }
        }

        public static byte[] Uncompress(string hexData)
        {
            return Uncompress(hexData, false);
        }

        /// <summary>
        /// Decodes <c>:Z64:data:crc</c>.
        /// </summary>
        /// <param name="hexData">Z64 encoded data</param>
        /// <param name="verifyCrc">Check the CRC-16/CCITT-XMODEM of the Base64 text; throws <see cref="FormatException"/> on mismatch</param>
        public static byte[] Uncompress(string hexData, bool verifyCrc)
        {
            if (!TryUncompress(hexData, verifyCrc, out var bytes))
            {
                throw new FormatException("Hex string not in Z64 format");
            }

            return bytes;
        }

        /// <summary>
        /// Decodes <c>:Z64:data:crc</c>, or returns <see langword="false"/> when the text is not in that format.
        /// </summary>
        /// <param name="hexData">Z64 encoded data</param>
        /// <param name="verifyCrc">Check the CRC-16/CCITT-XMODEM of the Base64 text; throws <see cref="FormatException"/> on mismatch</param>
        /// <param name="bytes"></param>
        public static bool TryUncompress(string hexData, bool verifyCrc, out byte[] bytes)
        {
            return TryUncompress(hexData, verifyCrc, int.MaxValue, out bytes);
        }

        /// <summary>
        /// Decodes <c>:Z64:data:crc</c>, or returns <see langword="false"/> when the text is not in that format.
        /// </summary>
        /// <param name="hexData">Z64 encoded data</param>
        /// <param name="verifyCrc">Check the CRC-16/CCITT-XMODEM of the Base64 text; throws <see cref="FormatException"/> on mismatch</param>
        /// <param name="maxLength">Decoding stops when there are more bytes</param>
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

            using (var inputStream = new MemoryStream(ByteHelper.FromBase64(base64)))
            using (var decompressor = new ZLibStream(inputStream, CompressionMode.Decompress))
            using (var outputStream = new MemoryStream())
            {
                var buffer = ArrayPool<byte>.Shared.Rent(64 * 1024);
                try
                {
                    int count;
                    while ((count = decompressor.Read(buffer, 0, buffer.Length)) > 0)
                    {
                        if (count > maxLength - outputStream.Length)
                        {
                            bytes = null;
                            return true;
                        }

                        outputStream.Write(buffer, 0, count);
                    }
                }
                finally
                {
                    ArrayPool<byte>.Shared.Return(buffer);
                }

                bytes = outputStream.ToArray();
                return true;
            }
        }
    }
}
