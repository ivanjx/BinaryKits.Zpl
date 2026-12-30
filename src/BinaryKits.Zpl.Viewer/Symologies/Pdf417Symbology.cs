using CodeGlyphX.Pdf417;

using System;
using System.Linq;
using System.Text;

namespace BinaryKits.Zpl.Viewer.Symologies;

public static class Pdf417Symbology
{
    private const int MaximumCodewords = 928;

    /// <summary>
    /// Encodes the field data of a ^B7
    /// </summary>
    /// <param name="content"></param>
    /// <param name="columns">data columns, chosen when it is null</param>
    /// <param name="rows">rows, chosen when it is null</param>
    /// <param name="securityLevel">0 to 8, chosen by the amount of data for other values</param>
    /// <param name="compact">without the row indicators and stop pattern on the right</param>
    /// <returns>modules by row</returns>
    /// <exception cref="ArgumentException">The data does not fit.</exception>
    public static bool[][] Encode(string content, int? columns, int? rows, int securityLevel, bool compact)
    {
        bool isLatin1 = content.All(o => o <= 0xFF);

        Pdf417EncodeOptions options = new()
        {
            TextEncoding = isLatin1 ? Encoding.Latin1 : null,
            DeclareEncoding = !isLatin1,
            KeepByteMode = true,
            Compact = compact
        };

        int dataCodewords = Pdf417Encoder.CountDataCodewords(content, options);
        int level = securityLevel is >= 0 and <= 8 ? securityLevel : GetRecommendedLevel(dataCodewords);

        // With the length descriptor and the error correction
        int codewords = 1 + dataCodewords + (2 << level);
        (int symbolColumns, int symbolRows) = GetDimensions(codewords, columns, rows, compact);

        options.MinColumns = symbolColumns;
        options.MaxColumns = symbolColumns;
        options.MinRows = symbolRows;
        options.MaxRows = symbolRows;
        options.ErrorCorrectionLevel = level;

        return Pdf417Encoder.Encode(content, options).ToModules();
    }

    /// <summary>
    /// Chooses the dimensions that are not given, so that the symbol looks like the printed one
    /// </summary>
    private static (int Columns, int Rows) GetDimensions(int codewords, int? columns, int? rows, bool compact)
    {
        int minColumns = columns ?? 1;
        int maxColumns = columns ?? 30;
        int maxRows = rows ?? 90;
        int minRows = rows ?? 3;

        if (rows.HasValue && !columns.HasValue)
        {
            // Not every number of rows can be reached with full columns
            minRows /= 2;
        }

        (int Columns, int Rows)? best = null;
        float bestDifference = 0;

        for (int column = minColumns; column <= maxColumns; column++)
        {
            int row = (codewords + column - 1) / column;

            if (row < minRows)
            {
                break;
            }

            if (row > maxRows || row * column > MaximumCodewords)
            {
                continue;
            }

            // Widths in modules: 17 for a column, 69 for the start, stop and row indicators
            int width = 17 * column + (compact ? 35 : 69);
            float difference = Math.Abs(width * 0.357f / (row * 2) - 1);

            if (best == null || difference <= bestDifference)
            {
                best = (column, row);
                bestDifference = difference;
            }
        }

        if (best == null && codewords <= minColumns * minRows)
        {
            best = (minColumns, minRows);
        }

        return best ?? throw new ArgumentException("The data does not fit into the columns and rows.");
    }

    private static int GetRecommendedLevel(int dataCodewords)
    {
        return dataCodewords switch
        {
            <= 40 => 2,
            <= 160 => 3,
            <= 320 => 4,
            _ => 5
        };
    }
}
