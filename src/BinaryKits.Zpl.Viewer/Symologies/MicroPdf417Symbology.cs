using CodeGlyphX;
using CodeGlyphX.Pdf417;

using System;
using System.Linq;
using System.Text;

namespace BinaryKits.Zpl.Viewer.Symologies;

public static class MicroPdf417Symbology
{
    // By mode, from the ^BF page of the ZPL guide
    private static readonly (int Columns, int Rows)[] sizes =
    [
        (1, 11), (1, 14), (1, 17), (1, 20), (1, 24), (1, 28),
        (2, 8), (2, 11), (2, 14), (2, 17), (2, 20), (2, 23), (2, 26),
        (3, 6), (3, 8), (3, 10), (3, 12), (3, 15), (3, 20), (3, 26), (3, 32), (3, 38), (3, 44),
        (4, 6), (4, 8), (4, 10), (4, 12), (4, 15), (4, 20), (4, 26), (4, 32), (4, 38), (4, 44),
        (4, 4)
    ];

    /// <summary>
    /// Encodes the field data of a ^BF
    /// </summary>
    /// <param name="content"></param>
    /// <param name="mode">0 to 33, selects the columns and rows</param>
    /// <param name="moduleWidth">in dots</param>
    /// <param name="rowHeight">in dots</param>
    /// <exception cref="ArgumentException">The data is empty or does not fit into the size of the mode.</exception>
    public static StackedSymbol Encode(string content, int mode, int moduleWidth, int rowHeight)
    {
        if (mode < 0 || mode >= sizes.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(mode));
        }

        (int columns, int rows) = sizes[mode];

        return Encode(content, columns, rows, false, moduleWidth, rowHeight);
    }

    /// <summary>
    /// Encodes the part of a TLC39 above the Code 39, in the smallest symbol of four columns
    /// </summary>
    internal static StackedSymbol EncodeLinked(string content, int moduleWidth, int rowHeight)
    {
        return Encode(content, 4, null, true, moduleWidth, rowHeight);
    }

    private static StackedSymbol Encode(string content, int columns, int? rows, bool isLinkedToLinear, int moduleWidth, int rowHeight)
    {
        ArgumentException.ThrowIfNullOrEmpty(content);

        bool isLatin1 = content.All(o => o <= 0xFF);

        MicroPdf417EncodeOptions options = new()
        {
            Columns = columns,
            Rows = rows,
            IsLinkedToLinear = isLinkedToLinear,
            TextEncoding = isLatin1 ? Encoding.Latin1 : null,
            DeclareEncoding = !isLatin1
        };

        BitMatrix matrix = MicroPdf417Encoder.Encode(content, options);
        bool[][] symbolRows = new bool[matrix.Height][];
        int[] rowHeights = new int[matrix.Height];
        Array.Fill(rowHeights, rowHeight);

        for (int row = 0; row < symbolRows.Length; row++)
        {
            symbolRows[row] = matrix.GetRow(row, moduleWidth);
        }

        return new StackedSymbol(symbolRows, rowHeights);
    }
}
