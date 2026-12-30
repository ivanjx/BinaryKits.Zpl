using BinaryKits.Zpl.Label;

using CodeGlyphX;
using CodeGlyphX.CodablockF;

using System;
using System.Text;

namespace BinaryKits.Zpl.Viewer.Symologies;

public static class CodablockSymbology
{
    private const string CodablockACharacters = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ-. $/+%";
    private const int CodablockAMaximumRows = 22;
    private const int MinimumColumns = 2;
    private const int MaximumColumns = 62;
    private const int CodablockFMinimumColumns = 4;
    private const int CodablockFMinimumRows = 2;
    private const int CodablockFMaximumRows = 4;

    /// <summary>
    /// Encodes the field data of a ^BB
    /// </summary>
    /// <param name="content">FNC1 to FNC4 are U+0080 to U+0083 and NUL is U+0084 in the modes E and F</param>
    /// <param name="mode"></param>
    /// <param name="checkDigits">only for mode A, the others always have them</param>
    /// <param name="columns">characters per row, chosen when it is null</param>
    /// <param name="rows">chosen when it is null, a symbol gets more when the data needs them</param>
    /// <param name="moduleWidth">in dots</param>
    /// <param name="wideToNarrowRatio">only for mode A, the others have a fixed ratio</param>
    /// <param name="rowHeight">in modules</param>
    /// <exception cref="ArgumentException">The data is empty, too long or has invalid characters.</exception>
    public static StackedSymbol Encode(
        string content,
        CodablockMode mode,
        bool checkDigits,
        int? columns,
        int? rows,
        int moduleWidth,
        double wideToNarrowRatio,
        int rowHeight)
    {
        ArgumentException.ThrowIfNullOrEmpty(content);

        int maximumRows = mode == CodablockMode.A ? CodablockAMaximumRows : CodablockFMaximumRows;

        if (rows < 1 || rows > maximumRows)
        {
            throw new ArgumentOutOfRangeException(nameof(rows));
        }

        // The guide ignores too many columns when there are no rows
        if (columns > MaximumColumns && !rows.HasValue)
        {
            columns = null;
        }

        if (columns < MinimumColumns || columns > MaximumColumns)
        {
            throw new ArgumentOutOfRangeException(nameof(columns));
        }

        return mode switch
        {
            CodablockMode.A => EncodeA(content, checkDigits, columns, rows, moduleWidth, wideToNarrowRatio, rowHeight),
            CodablockMode.E => EncodeF(CodablockFEncoder.Fnc1 + ReplaceFunctions(content), columns, rows, moduleWidth, rowHeight),
            CodablockMode.F => EncodeF(ReplaceFunctions(content), columns, rows, moduleWidth, rowHeight),
            _ => throw new ArgumentOutOfRangeException(nameof(mode))
        };
    }

    /// <summary>
    /// CODABLOCK A, as in AIM HD-13-005: rows of Code 39 between row indicators
    /// </summary>
    private static StackedSymbol EncodeA(
        string content,
        bool checkDigits,
        int? columns,
        int? rows,
        int moduleWidth,
        double wideToNarrowRatio,
        int rowHeight)
    {
        if (content.AsSpan().ContainsAnyExcept(CodablockACharacters))
        {
            throw new ArgumentException("Codablock A has only the characters of Code 39.", nameof(content));
        }

        (int symbolColumns, int symbolRows) = GetDimensionsA(content.Length, checkDigits, columns, rows);

        // The guide has no check characters in a single row
        bool hasCheckDigits = checkDigits && symbolRows > 1;
        int cells = symbolColumns * symbolRows;
        string data = content.PadRight(hasCheckDigits ? cells - 2 : cells);

        if (hasCheckDigits)
        {
            data += GetCheckDigits(data);
        }

        int wide = (int)Math.Floor(wideToNarrowRatio * moduleWidth);
        bool[][] bars = new bool[symbolRows][];

        for (int row = 0; row < symbolRows; row++)
        {
            char indicator = CodablockACharacters[row == 0 ? symbolRows + 20 : row - 1];
            string text = indicator + data.Substring(row * symbolColumns, symbolColumns);

            if (symbolRows > 1)
            {
                text += indicator;
            }

            bars[row] = Code39Symbology.Encode(text).ApplyWidths(moduleWidth, wide);
        }

        bool[] outerSeparator = new bool[bars[0].Length];
        Array.Fill(outerSeparator, true);

        // The start and stop characters and the gaps beside them run through the inner separators
        int margin = 7 * moduleWidth + 3 * wide;
        bool[] innerSeparator = [.. bars[0]];
        innerSeparator.AsSpan(margin, innerSeparator.Length - 2 * margin).Fill(true);

        return Stack(bars, outerSeparator, innerSeparator, moduleWidth, rowHeight);
    }

    private static (int Columns, int Rows) GetDimensionsA(int length, bool checkDigits, int? columns, int? rows)
    {
        if (!columns.HasValue && rows is null or 1)
        {
            return (length, 1);
        }

        // A single row that was asked for has no check characters that need space
        if (rows == 1 && length <= columns)
        {
            return (columns.Value, 1);
        }

        int cells = checkDigits ? length + 2 : length;

        if (!columns.HasValue)
        {
            int derived = Math.Max(DivideRoundingUp(cells, rows.Value), MinimumColumns);

            if (derived > MaximumColumns)
            {
                throw new ArgumentException("The data is too long for the rows.");
            }

            return (derived, rows.Value);
        }

        int symbolRows = Math.Max(DivideRoundingUp(cells, columns.Value), rows ?? 1);

        if (symbolRows > CodablockAMaximumRows)
        {
            throw new ArgumentException("The data is too long for the columns.");
        }

        return (columns.Value, symbolRows);
    }

    private static string GetCheckDigits(string data)
    {
        int first = 0;
        int second = 0;

        for (int i = 0; i < data.Length; i++)
        {
            int value = CodablockACharacters.IndexOf(data[i]);
            first = (first + value * (i + 1)) % CodablockACharacters.Length;
            second = (second + value * i) % CodablockACharacters.Length;
        }

        return $"{CodablockACharacters[first]}{CodablockACharacters[second]}";
    }

    private static StackedSymbol EncodeF(string content, int? columns, int? rows, int moduleWidth, int rowHeight)
    {
        BitMatrix matrix = columns.HasValue
            ? CodablockFEncoder.Encode(content, columns.Value).Modules
            : EncodeWithRows(content, Math.Max(rows ?? 1, CodablockFMinimumRows));

        // The library has 10 lines per row, a separator after each and one above the first
        bool[][] bars = new bool[GetRowCount(matrix)][];

        for (int row = 0; row < bars.Length; row++)
        {
            bars[row] = matrix.GetRow(row * 11 + 1, moduleWidth);
        }

        return Stack(bars, matrix.GetRow(0, moduleWidth), matrix.GetRow(11, moduleWidth), moduleWidth, rowHeight);
    }

    /// <summary>
    /// Uses the fewest columns that reach the rows
    /// </summary>
    private static BitMatrix EncodeWithRows(string content, int rows)
    {
        // A column has at most two digits
        int columns = Math.Clamp(content.Length / (2 * rows), CodablockFMinimumColumns, MaximumColumns);
        BitMatrix matrix = CodablockFEncoder.Encode(content, columns).Modules;

        while (GetRowCount(matrix) > rows && columns < MaximumColumns)
        {
            columns++;
            matrix = CodablockFEncoder.Encode(content, columns).Modules;
        }

        return matrix;
    }

    private static int GetRowCount(BitMatrix matrix) => matrix.Height / 11;

    private static string ReplaceFunctions(string content)
    {
        StringBuilder text = new(content.Length);

        foreach (char character in content)
        {
            text.Append(character switch
            {
                < '\u0080' => character,
                '\u0080' => CodablockFEncoder.Fnc1,
                '\u0081' => CodablockFEncoder.Fnc2,
                '\u0082' => CodablockFEncoder.Fnc3,
                '\u0083' => CodablockFEncoder.Fnc4,
                '\u0084' => '\0',
                _ => throw new ArgumentException("Codablock E and F have only ASCII characters and the function codes.", nameof(content))
            });
        }

        return text.ToString();
    }

    /// <summary>
    /// Puts a separator of one module above, below and between the rows
    /// </summary>
    private static StackedSymbol Stack(bool[][] bars, bool[] outerSeparator, bool[] innerSeparator, int moduleWidth, int rowHeight)
    {
        bool[][] rows = new bool[bars.Length * 2 + 1][];
        int[] rowHeights = new int[rows.Length];

        for (int i = 0; i < rows.Length; i++)
        {
            bool isSeparator = i % 2 == 0;
            bool isOuter = i == 0 || i == rows.Length - 1;
            rows[i] = !isSeparator ? bars[i / 2] : isOuter ? outerSeparator : innerSeparator;
            rowHeights[i] = isSeparator ? moduleWidth : rowHeight * moduleWidth;
        }

        return new StackedSymbol(rows, rowHeights);
    }

    private static int DivideRoundingUp(int dividend, int divisor) => (dividend + divisor - 1) / divisor;
}
