using CodeGlyphX;
using CodeGlyphX.Plessey;

using System;
using System.Collections.Generic;

namespace BinaryKits.Zpl.Viewer.Symologies;

public static class PlesseySymbology
{
    private const string Alphabet = "0123456789ABCDEF";

    // A bit is a bar and a space
    private const int ElementsPerCharacter = 8;
    private const int StartElements = 8;

    /// <summary>
    /// Encodes the content with its two check digits
    /// </summary>
    /// <param name="content">0 to 9 and A to F</param>
    /// <param name="narrow">narrow element in dots</param>
    /// <param name="wide">wide element in dots</param>
    /// <returns>dots from left to right, and the check digits</returns>
    /// <exception cref="ArgumentException">The data is empty or has other characters.</exception>
    public static (bool[] Data, string CheckDigits) Encode(string content, int narrow, int wide)
    {
        ArgumentException.ThrowIfNullOrEmpty(content);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(narrow);
        ArgumentOutOfRangeException.ThrowIfLessThan(wide, narrow);

        if (content.AsSpan().ContainsAnyExcept(Alphabet))
        {
            throw new ArgumentException("Plessey data can only have the characters 0 to 9 and A to F.", nameof(content));
        }

        IReadOnlyList<BarSegment> segments = PlesseyEncoder.Encode(content).Segments;
        int checkStart = StartElements + content.Length * ElementsPerCharacter;
        int terminationBar = checkStart + 2 * ElementsPerCharacter;
        List<bool> data = [];

        for (int i = 0; i < segments.Count; i++)
        {
            // Printers draw the termination bar wider than the library
            int width = i == terminationBar ? wide + narrow
                : segments[i].Modules > 1 ? wide
                : narrow;

            for (int dot = 0; dot < width; dot++)
            {
                data.Add(segments[i].IsBar);
            }
        }

        string checkDigits = new([ReadCharacter(segments, checkStart), ReadCharacter(segments, checkStart + ElementsPerCharacter)]);

        return ([.. data], checkDigits);
    }

    private static char ReadCharacter(IReadOnlyList<BarSegment> segments, int start)
    {
        int value = 0;

        // Lowest bit first, a wide bar is a 1
        for (int bit = 0; bit < 4; bit++)
        {
            if (segments[start + bit * 2].Modules > 1)
            {
                value |= 1 << bit;
            }
        }

        return Alphabet[value];
    }
}
