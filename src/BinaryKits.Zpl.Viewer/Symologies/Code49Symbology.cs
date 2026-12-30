using CodeGlyphX;
using CodeGlyphX.Code49;

using System;
using System.Collections.Generic;
using System.Text;

namespace BinaryKits.Zpl.Viewer.Symologies;

public static class Code49Symbology
{
    private const string Characters = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ-. $/+%";

    // What a character of the set above means after a shift. Shift 1 has nothing for the last one.
    private const string Shift1Characters =
        "'\u001B\u001C\u001D\u001E\u001F!\"#&\u0001\u0002\u0003\u0004\u0005\u0006\a\b\t\n\v\f\r\u000E\u000F\u0010\u0011\u0012\u0013\u0014\u0015\u0016\u0017\u0018\u0019\u001A()\0*,:";
    private const string Shift2Characters = "^;<=>?@[\\]abcdefghijklmnopqrstuvwxyz_`\u007F{|}~";

    private const int Shift1Codeword = 43;
    private const int Shift2Codeword = 44;
    private const int Fnc1Codeword = 45;
    private const int Fnc2Codeword = 46;
    private const int Fnc3Codeword = 47;
    private const int NumericShiftCodeword = 48;

    // Groups of 2 to 9 symbols
    private const int MaximumGroupCodeword = 44;

    // Quiet zones are part of the symbol: its first and last separator cover them
    private const int LeftQuietZone = 10;
    private const int RightQuietZone = 1;

    /// <summary>
    /// Encodes the field data of a ^B4
    /// </summary>
    /// <param name="content">text in the automatic mode, else the internal characters of Code 49</param>
    /// <param name="mode">starting mode from 0 to 5, automatic when it is null</param>
    /// <param name="moduleWidth">in dots</param>
    /// <param name="rowHeight">in modules</param>
    /// <returns>the symbol and what a scanner reads</returns>
    /// <exception cref="ArgumentException">The data is empty, too long or starts with an invalid sequence.</exception>
    public static (StackedSymbol Symbol, string Interpretation) Encode(string content, int? mode, int moduleWidth, int rowHeight)
    {
        ArgumentException.ThrowIfNullOrEmpty(content);

        if (!mode.HasValue)
        {
            return (CreateSymbol(Code49Encoder.Encode(content).Modules, moduleWidth, rowHeight), content);
        }

        (List<int> codewords, string interpretation) = Translate(content, mode.Value);

        return (CreateSymbol(Code49Encoder.EncodeCodewords(codewords, mode.Value).Modules, moduleWidth, rowHeight), interpretation);
    }

    /// <summary>
    /// Translates the internal characters up to the first invalid sequence
    /// </summary>
    private static (List<int> Codewords, string Interpretation) Translate(string content, int mode)
    {
        List<int> codewords = new(content.Length);
        StringBuilder interpretation = new(content.Length);
        int position = 0;
        bool isValid = true;

        // The mode takes the place of the first shift
        switch (mode)
        {
            case 0 or 1:
                break;
            case 2:
                isValid = AddDigits();
                break;
            case 3:
                int group = GetCodeword(content[position++]);
                isValid = group is >= 1 and <= MaximumGroupCodeword && content.Length > 1;
                codewords.Add(group);
                break;
            case 4:
                isValid = AddShifted(Shift1Characters);
                break;
            case 5:
                isValid = AddShifted(Shift2Characters);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(mode));
        }

        int start = codewords.Count;

        while (isValid && position < content.Length)
        {
            int codeword = GetCodeword(content[position]);

            if (codeword < 0)
            {
                break;
            }

            position++;
            codewords.Add(codeword);

            if (codeword < Characters.Length)
            {
                interpretation.Append(Characters[codeword]);
                continue;
            }

            isValid = codeword switch
            {
                Shift1Codeword => AddShifted(Shift1Characters),
                Shift2Codeword => AddShifted(Shift2Characters),
                NumericShiftCodeword => AddDigits(),
                _ => true
            };

            if (!isValid && codewords[^1] == codeword)
            {
                // The shift without its characters
                codewords.RemoveAt(codewords.Count - 1);
            }
        }

        if (codewords.Count == 0 || mode == 3 && codewords.Count == start)
        {
            throw new ArgumentException("The data does not start with a valid sequence for the mode.", nameof(content));
        }

        return (codewords, interpretation.ToString());

        bool AddShifted(string shiftedCharacters)
        {
            int index = position < content.Length ? Characters.IndexOf(content[position]) : -1;

            if (index < 0 || index >= shiftedCharacters.Length)
            {
                return false;
            }

            position++;
            codewords.Add(index);
            interpretation.Append(shiftedCharacters[index]);

            return true;
        }

        // Digits up to the end or the shift back
        bool AddDigits()
        {
            int end = position;

            while (end < content.Length && char.IsAsciiDigit(content[end]))
            {
                end++;
            }

            if (end == position)
            {
                return false;
            }

            ReadOnlySpan<char> digits = content.AsSpan(position, end - position);
            interpretation.Append(digits);
            position = end;
            bool isNumeric = PackDigits(digits, codewords);

            if (position == content.Length)
            {
                return true;
            }

            if (content[position] != '=')
            {
                return false;
            }

            position++;

            if (isNumeric)
            {
                codewords.Add(NumericShiftCodeword);
            }

            return true;
        }
    }

    /// <summary>
    /// Packs digits in base 48: 5 in three codewords, 4 in three, 3 in two and 1 in one
    /// </summary>
    /// <returns>whether the data is still in the numeric mode</returns>
    private static bool PackDigits(ReadOnlySpan<char> digits, List<int> codewords)
    {
        while (digits.Length >= 5 && digits.Length != 7)
        {
            Pack(int.Parse(digits[..5]), 3, codewords);
            digits = digits[5..];
        }

        if (digits.Length is 4 or 7)
        {
            Pack(100_000 + int.Parse(digits[..4]), 3, codewords);
            digits = digits[4..];
        }

        if (digits.Length == 3)
        {
            Pack(int.Parse(digits), 2, codewords);
            return true;
        }

        if (digits.Length > 0)
        {
            codewords.Add(digits[0] - '0');
        }

        if (digits.Length == 2)
        {
            // Numeric mode has no way to write two digits
            codewords.Add(NumericShiftCodeword);
            codewords.Add(digits[1] - '0');
            return false;
        }

        return true;
    }

    private static void Pack(int value, int count, List<int> codewords)
    {
        if (count == 3)
        {
            codewords.Add(value / (48 * 48));
            value %= 48 * 48;
        }

        codewords.Add(value / 48);
        codewords.Add(value % 48);
    }

    private static int GetCodeword(char character)
    {
        return character switch
        {
            '<' => Shift1Codeword,
            '>' => Shift2Codeword,
            ':' => Fnc1Codeword,
            ';' => Fnc2Codeword,
            '?' => Fnc3Codeword,
            '=' => NumericShiftCodeword,
            _ => Characters.IndexOf(character)
        };
    }

    private static StackedSymbol CreateSymbol(BitMatrix matrix, int moduleWidth, int rowHeight)
    {
        int width = (LeftQuietZone + matrix.Width + RightQuietZone) * moduleWidth;
        bool[] outerSeparator = new bool[width];
        Array.Fill(outerSeparator, true);

        // The library has 8 lines per row, a separator after each and one above the first
        bool[] innerSeparator = AddQuietZones(0);
        bool[][] rows = new bool[matrix.Height / 9 * 2 + 1][];
        int[] rowHeights = new int[rows.Length];

        for (int i = 0; i < rows.Length; i++)
        {
            bool isSeparator = i % 2 == 0;
            bool isOuter = i == 0 || i == rows.Length - 1;
            rows[i] = !isSeparator ? AddQuietZones(i / 2 * 9 + 1) : isOuter ? outerSeparator : innerSeparator;
            rowHeights[i] = isSeparator ? moduleWidth : rowHeight * moduleWidth;
        }

        return new StackedSymbol(rows, rowHeights);

        bool[] AddQuietZones(int line)
        {
            bool[] row = new bool[width];
            matrix.GetRow(line, moduleWidth).CopyTo(row, LeftQuietZone * moduleWidth);

            return row;
        }
    }
}
