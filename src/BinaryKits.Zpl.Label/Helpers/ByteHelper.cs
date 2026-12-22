using System;
using System.Buffers;
using System.Text;

namespace BinaryKits.Zpl.Label.Helpers
{
    public static class ByteHelper
    {
        public static string ToBase64(this byte[] bytes) { return Convert.ToBase64String(bytes); }

        public static byte[] FromBase64(this string base64) { return Convert.FromBase64String(base64); }

        public static string ToHexFromBytes(this byte[] bytes) { return BytesToHex(bytes); }

        public static byte[] ToBytesFromHex(this string hex) { return HexToBytes(hex); }

        public static byte[] EncodeBytes(this string hex) { return Encoding.ASCII.GetBytes(hex); }

        public static byte[] HexToBytes(string hex)
        {
            if (!ContainsLineBreak(hex))
            {
                return Convert.FromHexString(hex);
            }

            var buffer = ArrayPool<char>.Shared.Rent(hex.Length);
            try
            {
                var length = CopyWithoutLineBreaks(hex, buffer);
                return Convert.FromHexString(buffer.AsSpan(0, length));
            }
            finally
            {
                ArrayPool<char>.Shared.Return(buffer);
            }
        }

        public static string BytesToHex(byte[] bytes)
        {
            return Convert.ToHexString(bytes);
        }

        internal static bool ContainsLineBreak(ReadOnlySpan<char> value)
        {
            return value.IndexOfAny('\r', '\n') >= 0;
        }

        /// <summary>
        /// Copy everything but \r and \n. The destination can be the source itself.
        /// </summary>
        /// <param name="source"></param>
        /// <param name="destination"></param>
        /// <returns>The number of characters copied</returns>
        internal static int CopyWithoutLineBreaks(ReadOnlySpan<char> source, Span<char> destination)
        {
            var length = 0;

            while (true)
            {
                var index = source.IndexOfAny('\r', '\n');
                ReadOnlySpan<char> line = index < 0 ? source : source.Slice(0, index);

                line.CopyTo(destination.Slice(length));
                length += line.Length;

                if (index < 0)
                {
                    return length;
                }

                source = source.Slice(index + 1);
            }
        }

        /// <summary>
        /// Decode Base64 without white space
        /// </summary>
        /// <param name="base64"></param>
        /// <returns></returns>
        internal static byte[] FromBase64(ReadOnlySpan<char> base64)
        {
            var padding = base64.EndsWith("==") ? 2 : base64.EndsWith("=") ? 1 : 0;
            var bytes = new byte[Math.Max(0, base64.Length / 4 * 3 - padding)];

            if (!Convert.TryFromBase64Chars(base64, bytes, out var bytesWritten) || bytesWritten != bytes.Length)
            {
                throw new FormatException("The data is not a valid Base64 string.");
            }

            return bytes;
        }
    }
}
