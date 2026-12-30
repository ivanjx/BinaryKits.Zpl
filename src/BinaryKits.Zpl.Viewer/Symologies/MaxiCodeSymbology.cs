using CodeGlyphX;

using System;
using System.Linq;
using System.Text.RegularExpressions;

namespace BinaryKits.Zpl.Viewer.Symologies;

public static class MaxiCodeSymbology
{
    private static readonly Regex mode2Regex = new(@"^(?<preamble>)(?<service>\d{3})(?<country>\d{3})(?<zip>\d{1,9})", RegexOptions.Compiled);
    private static readonly Regex mode2GsRegex = new(@"^(?<preamble>\[\)>\x1e01\x1d(?<year>\d\d))(?<zip>\d{1,9})\x1d(?<country>\d{3})\x1d(?<service>\d{3})\x1d", RegexOptions.Compiled);
    private static readonly Regex mode3Regex = new(@"^(?<preamble>)(?<service>\d{3})(?<country>\d{3})(?<zip>[ 0-9A-Z]{1,6})", RegexOptions.Compiled);
    private static readonly Regex mode3GsRegex = new(@"^(?<preamble>\[\)>\x1e01\x1d(?<year>\d\d))(?<zip>[ 0-9A-Z]{1,6})\x1d(?<country>\d{3})\x1d(?<service>\d{3})\x1d", RegexOptions.Compiled);

    // 9 digits take 6 of the 93 codewords
    private const int MaximumLength = 140;

    /// <summary>
    /// Encodes the field data of a ^BD. Data that does not fit is cut off, and data without a valid primary message is
    /// encoded in mode 4.
    /// </summary>
    /// <returns>30 modules of the even rows and 29 of the odd rows, one after the other</returns>
    public static bool[] Encode(string content, int mode)
    {
        content = string.Concat(content.Where(o => o <= 0xFF));

        if (!TryCreateOptions(content, mode, out MaxiCodeEncodingOptions options, out string message))
        {
            options = new MaxiCodeEncodingOptions { Mode = MaxiCodeMode.Standard };
            message = content;
        }

        if (TryEncode(message, options, out bool[] modules))
        {
            return modules;
        }

        if (options.Mode == MaxiCodeMode.FullEcc)
        {
            options.Mode = MaxiCodeMode.Standard;

            if (TryEncode(message, options, out modules))
            {
                return modules;
            }
        }

        // Longest beginning that fits
        int length = 0;
        int tooLong = Math.Min(message.Length, MaximumLength);

        while (tooLong - length > 1)
        {
            int middle = (length + tooLong) / 2;

            if (TryEncode(message[..middle], options, out bool[] shortened))
            {
                length = middle;
                modules = shortened;
            }
            else
            {
                tooLong = middle;
            }
        }

        return modules;
    }

    /// <inheritdoc cref="Encode"/>
    /// <exception cref="ArgumentException">The data cannot be encoded completely in this mode.</exception>
    public static bool[] EncodeExact(string content, int mode)
    {
        if (content.Any(o => o > 0xFF))
        {
            throw new ArgumentException("The content contains a character outside ISO-8859-1", nameof(content));
        }

        if (!TryCreateOptions(content, mode, out MaxiCodeEncodingOptions options, out string message))
        {
            throw new ArgumentException($"The content does not contain a valid mode {mode} primary message", nameof(content));
        }

        if (!TryEncode(message, options, out bool[] modules))
        {
            throw new ArgumentException($"The content exceeds MaxiCode mode {mode} capacity", nameof(content));
        }

        return modules;
    }

    /// <summary>
    /// Reads service class, country and postal code of the modes 2 and 3
    /// </summary>
    /// <param name="message">data of the secondary message</param>
    private static bool TryCreateOptions(string content, int mode, out MaxiCodeEncodingOptions options, out string message)
    {
        options = new MaxiCodeEncodingOptions { Mode = (MaxiCodeMode)mode };
        message = content;

        if (mode is not (2 or 3))
        {
            return true;
        }

        Match match = (mode == 2 ? mode2Regex : mode3Regex).Match(content);

        if (!match.Success)
        {
            match = (mode == 2 ? mode2GsRegex : mode3GsRegex).Match(content);
        }

        if (!match.Success)
        {
            return false;
        }

        string postalCode = match.Groups["zip"].Value;
        options.ServiceClass = int.Parse(match.Groups["service"].Value);
        options.CountryCode = int.Parse(match.Groups["country"].Value);
        options.PostalCode = mode == 2 && options.CountryCode == 840 ? postalCode.PadRight(9, '0') : postalCode;
        message = match.Groups["preamble"].Value + content[match.Length..];

        return true;
    }

    private static bool TryEncode(string message, MaxiCodeEncodingOptions options, out bool[] modules)
    {
        modules = null;

        // Never fits, and the encoder takes long for it
        if (message.Length > MaximumLength)
        {
            return false;
        }

        BitMatrix matrix;

        try
        {
            matrix = MaxiCodeEncoder.EncodeText(message, options).Modules;
        }
        catch (InvalidOperationException)
        {
            return false;
        }

        modules = new bool[17 * 30 + 16 * 29];
        int index = 0;

        for (int row = 0; row < matrix.Height; row++)
        {
            for (int column = 0; column < matrix.Width - row % 2; column++)
            {
                modules[index++] = matrix[column, row];
            }
        }

        return true;
    }
}
