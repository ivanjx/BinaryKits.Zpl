using System;
using System.Buffers;
using System.Text;

namespace BinaryKits.Zpl.Label.Helpers
{
    /// <summary>
    /// Alternative Data Compression Scheme (ACS) for ~DG and ~DB Commands
    /// There is an alternative data compression scheme recognized by the Zebra printer. This scheme further
    /// reduces the actual number of data bytes and the amount of time required to download graphic images and
    /// bitmapped fonts with the ~DG and ~DB commands
    /// </summary>
    /// <remarks>
    /// The repeat count of a character is written in front of it: <c>G</c> to <c>Y</c> stand for 1 to 19,
    /// <c>g</c> to <c>z</c> for 20 to 400 in steps of 20, and several of them add up.
    /// </remarks>
    public static class ZebraACSCompressionHelper
    {
        /// <summary>
        /// Step of the counts from g to z
        /// </summary>
        private const int CompressionBlockCount = 20;

        /// <summary>
        /// Count of z
        /// </summary>
        private const int MaxCompressionRepeatCount = 400;

        /// <summary>
        /// Longest string of .NET, the limit of the uncompressed data
        /// </summary>
        private const int MaxHexLength = 0x3FFFFFDF;

        /// <summary>
        /// Compress hex
        /// </summary>
        /// <param name="hexData">Clean hex data 000000\nFFFFFF</param>
        /// <param name="bytesPerRow"></param>
        /// <returns></returns>
        public static string Compress(string hexData, int bytesPerRow)
        {
            if (!ByteHelper.ContainsLineBreak(hexData))
            {
                return CompressRows(hexData, bytesPerRow * 2);
            }

            var buffer = ArrayPool<char>.Shared.Rent(hexData.Length);
            try
            {
                var length = ByteHelper.CopyWithoutLineBreaks(hexData, buffer);
                return CompressRows(buffer.AsSpan(0, length), bytesPerRow * 2);
            }
            finally
            {
                ArrayPool<char>.Shared.Return(buffer);
            }
        }

        /// <summary>
        /// Compress raw data
        /// </summary>
        /// <param name="bytes"></param>
        /// <param name="bytesPerRow"></param>
        /// <returns></returns>
        public static string Compress(byte[] bytes, int bytesPerRow)
        {
            var buffer = ArrayPool<char>.Shared.Rent(bytes.Length * 2);
            try
            {
                Convert.TryToHexString(bytes, buffer, out var length);
                return CompressRows(buffer.AsSpan(0, length), bytesPerRow * 2);
            }
            finally
            {
                ArrayPool<char>.Shared.Return(buffer);
            }
        }

        private static string CompressRows(ReadOnlySpan<char> hexData, int chunkSize)
        {
            var compressedLines = new StringBuilder();
            ReadOnlySpan<char> previousLine = default;

            for (var rowCount = hexData.Length / chunkSize; rowCount > 0; rowCount--)
            {
                ReadOnlySpan<char> dataLine = hexData.Slice(0, chunkSize);
                hexData = hexData.Slice(chunkSize);

                if (dataLine.SequenceEqual(previousLine))
                {
                    //previous line is repeated
                    compressedLines.Append(':');
                    continue;
                }

                AppendCompressedLine(compressedLines, dataLine);
                previousLine = dataLine;
            }

            return compressedLines.ToString();
        }

        private static void AppendCompressedLine(StringBuilder compressedLines, ReadOnlySpan<char> dataLine)
        {
            while (true)
            {
                var c = dataLine[0];
                var charRepeatCount = dataLine.IndexOfAnyExcept(c);

                if (charRepeatCount >= 0)
                {
                    AppendZebraCharCount(compressedLines, charRepeatCount);
                    compressedLines.Append(c);
                    dataLine = dataLine.Slice(charRepeatCount);
                    continue;
                }

                //last char in dataLine
                if (c == '0')
                {
                    //fills the line, to the right, with zeros
                    compressedLines.Append(',');
                }
                else if (c == '1')
                {
                    //fills the line, to the right, with ones
                    compressedLines.Append('!');
                }
                else
                {
                    AppendZebraCharCount(compressedLines, dataLine.Length);
                    compressedLines.Append(c);
                }

                return;
            }
        }

        /// <summary>
        /// Uncompress data
        /// </summary>
        /// <param name="compressedHexData"></param>
        /// <param name="bytesPerRow"></param>
        /// <returns>Hex data with a line break after every row</returns>
        public static string Uncompress(string compressedHexData, int bytesPerRow)
        {
            var hexData = UncompressToBuffer(compressedHexData, bytesPerRow, out var length);
            try
            {
                return new string(hexData, 0, length);
            }
            finally
            {
                ArrayPool<char>.Shared.Return(hexData);
            }
        }

        /// <summary>
        /// Uncompress data to raw bytes
        /// </summary>
        /// <param name="compressedHexData"></param>
        /// <param name="bytesPerRow"></param>
        /// <returns></returns>
        public static byte[] UncompressToBytes(string compressedHexData, int bytesPerRow)
        {
            var hexData = UncompressToBuffer(compressedHexData, bytesPerRow, out var length);
            try
            {
                length = ByteHelper.CopyWithoutLineBreaks(hexData.AsSpan(0, length), hexData);
                return Convert.FromHexString(hexData.AsSpan(0, length));
            }
            finally
            {
                ArrayPool<char>.Shared.Return(hexData);
            }
        }

        /// <summary>
        /// Uncompress data to raw bytes
        /// </summary>
        /// <param name="compressedHexData"></param>
        /// <param name="bytesPerRow"></param>
        /// <param name="maxLength"></param>
        /// <returns><see langword="null"/> when there are more than <paramref name="maxLength"/> bytes, before they are uncompressed</returns>
        public static byte[] UncompressToBytes(string compressedHexData, int bytesPerRow, int maxLength)
        {
            return GetHexLength(compressedHexData, bytesPerRow * 2) > maxLength * 2L
                ? null
                : UncompressToBytes(compressedHexData, bytesPerRow);
        }

        /// <summary>
        /// Number of uncompressed characters without the line breaks; at least that many for invalid data
        /// </summary>
        private static long GetHexLength(string compressedHexData, int chunkSize)
        {
            long length = 0;
            long lineIndex = 0;
            long totalCount = 0;

            foreach (var c in compressedHexData)
            {
                if (c == ':')
                {
                    length += chunkSize;
                }
                else if (c == ',' || c == '!')
                {
                    length += Math.Max(0, chunkSize - lineIndex);
                    lineIndex = 0;
                }
                else if (c >= 'G' && c <= 'Y')
                {
                    totalCount += c - 'G' + 1;
                }
                else if (c >= 'g' && c <= 'z')
                {
                    totalCount += (c - 'g' + 1) * CompressionBlockCount;
                }
                else
                {
                    totalCount = Math.Max(1, totalCount);
                    length += totalCount;
                    lineIndex += totalCount;
                    totalCount = 0;

                    if (lineIndex == chunkSize)
                    {
                        lineIndex = 0;
                    }
                }
            }

            return length;
        }

        /// <summary>
        /// Uncompress to hex data with a line break after every row
        /// </summary>
        /// <returns>Buffer of the shared pool, which the caller returns</returns>
        private static char[] UncompressToBuffer(string compressedHexData, int bytesPerRow, out int length)
        {
            var hexData = ArrayPool<char>.Shared.Rent(Math.Max(compressedHexData.Length, 256));
            var chunkSize = bytesPerRow * 2;
            var lineIndex = 0;
            var totalCount = 0;
            length = 0;

            foreach (var c in compressedHexData)
            {
                if (c == ':')
                {
                    //repeat the previous line with its line break
                    Span<char> repeatedLine = Append(ref hexData, ref length, chunkSize + 1);
                    hexData.AsSpan(length - 2 * repeatedLine.Length, repeatedLine.Length).CopyTo(repeatedLine);
                    continue;
                }

                if (c == ',' || c == '!')
                {
                    //fill the line, to the right, with zeros or ones
                    Append(ref hexData, ref length, chunkSize - lineIndex).Fill(c == ',' ? '0' : '1');
                    Append(ref hexData, ref length, 1)[0] = '\n';
                    lineIndex = 0;
                    continue;
                }

                if (c >= 'G' && c <= 'Y')
                {
                    totalCount += c - 'G' + 1;
                    continue;
                }

                if (c >= 'g' && c <= 'z')
                {
                    totalCount += (c - 'g' + 1) * CompressionBlockCount;
                    continue;
                }

                if (totalCount == 0)
                {
                    totalCount = 1;
                }

                Append(ref hexData, ref length, totalCount).Fill(c);
                lineIndex += totalCount;
                totalCount = 0;

                if (lineIndex == chunkSize)
                {
                    Append(ref hexData, ref length, 1)[0] = '\n';
                    lineIndex = 0;
                }
            }

            return hexData;
        }

        /// <summary>
        /// Extend the data by <paramref name="count"/> characters, which the caller sets
        /// </summary>
        private static Span<char> Append(ref char[] buffer, ref int length, int count)
        {
            if (count < 0 || count > MaxHexLength - length)
            {
                throw new FormatException("Invalid ACS data.");
            }

            var start = length;
            length += count;

            if (length > buffer.Length)
            {
                var largerBuffer = ArrayPool<char>.Shared.Rent(Math.Max(length, (int)Math.Min(buffer.Length * 2L, MaxHexLength)));
                buffer.AsSpan(0, start).CopyTo(largerBuffer);
                ArrayPool<char>.Shared.Return(buffer);
                buffer = largerBuffer;
            }

            return buffer.AsSpan(start, count);
        }

        public static string GetZebraCharCount(int charRepeatCount)
        {
            var compressionKeys = new StringBuilder(5);
            AppendZebraCharCount(compressionKeys, charRepeatCount);
            return compressionKeys.ToString();
        }

        private static void AppendZebraCharCount(StringBuilder compressionKeys, int charRepeatCount)
        {
            //only append if the repeated character is than 1 otherwise the compression scheme uses 2 characters to represent 1
            if (charRepeatCount == 1)
            {
                return;
            }

            while (charRepeatCount > MaxCompressionRepeatCount)
            {
                compressionKeys.Append('z');
                charRepeatCount -= MaxCompressionRepeatCount;
            }

            if (charRepeatCount >= CompressionBlockCount)
            {
                compressionKeys.Append((char)('g' + charRepeatCount / CompressionBlockCount - 1));
                charRepeatCount %= CompressionBlockCount;
            }

            if (charRepeatCount > 0)
            {
                compressionKeys.Append((char)('G' + charRepeatCount - 1));
            }
        }
    }
}
