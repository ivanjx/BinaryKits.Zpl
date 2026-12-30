using BinaryKits.Zpl.Label;

using CodeGlyphX.Postal;

using System;
using System.Collections.Generic;

namespace BinaryKits.Zpl.Viewer.Symologies;

/// <summary>
/// Postal codes of ^BZ and ^B5
/// </summary>
public static class PostalSymbology
{
    /// <param name="content">
    /// POSTNET: 5, 9 or 11 digits. PLANET: 11 digits. Intelligent Mail: 20 digits and a routing code of 0, 5, 9 or 11.
    /// </param>
    /// <param name="type"></param>
    /// <param name="moduleWidth">width of a bar in dots</param>
    /// <param name="height">height of the tallest bar in dots</param>
    /// <exception cref="ArgumentException">The data cannot be encoded.</exception>
    public static StackedSymbol Encode(string content, PostalBarcodeType type, int moduleWidth, int height)
    {
        ArgumentException.ThrowIfNullOrEmpty(content);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(moduleWidth);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);

        if (content.AsSpan().ContainsAnyExceptInRange('0', '9'))
        {
            throw new ArgumentException("Postal codes can only have digits.", nameof(content));
        }

        bool isValidLength = type switch
        {
            PostalBarcodeType.Postnet => content.Length is 5 or 9 or 11,
            PostalBarcodeType.Planet => content.Length == 11,
            PostalBarcodeType.IntelligentMail => content.Length is 20 or 25 or 29 or 31,
            _ => throw new ArgumentOutOfRangeException(nameof(type))
        };

        if (!isValidLength)
        {
            throw new ArgumentException("The postal code does not have this number of digits.", nameof(content));
        }

        if (type == PostalBarcodeType.IntelligentMail)
        {
            bool[][] matrix = EncodeIntelligentMail(content);
            int outerHeight = height / 3;

            // The library draws the upper and the lower part three modules high, the middle two
            return CreateSymbol(
                [matrix[0], matrix[3], matrix[5]],
                [outerHeight, height - 2 * outerHeight, outerHeight],
                moduleWidth);
        }

        bool[][] rows = type == PostalBarcodeType.Postnet
            ? PostnetEncoder.Encode(content).ToModules()
            : PlanetEncoder.Encode(content).ToModules();
        int shortHeight = Math.Max(1, height * 2 / 5);

        return CreateSymbol(rows, [height - shortHeight, shortHeight], moduleWidth);
    }

    private static bool[][] EncodeIntelligentMail(string content)
    {
        try
        {
            return UspsImbEncoder.Encode(content).ToModules();
        }
        catch (InvalidOperationException exception)
        {
            throw new ArgumentException(exception.Message, nameof(content), exception);
        }
    }

    /// <param name="rows">a bar or nothing in the even columns, spaces in the odd ones</param>
    /// <param name="heights"></param>
    /// <param name="barWidth"></param>
    private static StackedSymbol CreateSymbol(bool[][] rows, int[] heights, int barWidth)
    {
        // The space is one and a half bars wide
        int pitch = barWidth + (3 * barWidth + 1) / 2;
        List<bool[]> symbolRows = [];
        List<int> symbolHeights = [];

        for (int i = 0; i < rows.Length; i++)
        {
            // The upper bars of a very low symbol disappear
            if (heights[i] == 0)
            {
                continue;
            }

            int bars = (rows[i].Length + 1) / 2;
            bool[] dots = new bool[(bars - 1) * pitch + barWidth];

            for (int bar = 0; bar < bars; bar++)
            {
                if (rows[i][bar * 2])
                {
                    dots.AsSpan(bar * pitch, barWidth).Fill(true);
                }
            }

            symbolRows.Add(dots);
            symbolHeights.Add(heights[i]);
        }

        return new StackedSymbol([.. symbolRows], [.. symbolHeights]);
    }
}
