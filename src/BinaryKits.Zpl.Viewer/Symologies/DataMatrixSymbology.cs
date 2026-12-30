using CodeGlyphX;
using CodeGlyphX.DataMatrix;

using System;
using System.Linq;
using System.Text;

namespace BinaryKits.Zpl.Viewer.Symologies;

public static class DataMatrixSymbology
{
    // FNC1 in the first position, with the usual escape character
    private const string Gs1Prefix = "_1";

    /// <summary>
    /// Encodes the field data of a ^BX as an ECC 200 symbol
    /// </summary>
    /// <param name="content">data, GS1 when it starts with _1</param>
    /// <param name="aspectRatio">1 for a square, 2 for a rectangle</param>
    /// <param name="columns">exact number of columns, only used with <paramref name="rows"/></param>
    /// <param name="rows">exact number of rows, only used with <paramref name="columns"/></param>
    /// <returns>modules by row</returns>
    /// <exception cref="ArgumentException">The data does not fit, or there is no symbol of this size and shape.</exception>
    public static bool[][] Encode(string content, int? aspectRatio = null, int? columns = null, int? rows = null)
    {
        ArgumentNullException.ThrowIfNull(content);

        DataMatrixEncodingOptions options = new();

        if (columns.HasValue && rows.HasValue)
        {
            options.Columns = columns;
            options.Rows = rows;
        }

        bool isRectangle = aspectRatio == 2 || (aspectRatio != 1 && options.Columns != options.Rows);
        options.Shape = isRectangle ? DataMatrixShape.OriginalRectangular : DataMatrixShape.Square;

        if (content.Length > Gs1Prefix.Length && content.StartsWith(Gs1Prefix, StringComparison.Ordinal))
        {
            options.IsGs1 = true;
            content = content[Gs1Prefix.Length..];
        }

        // The encoder would mix Latin-1 and UTF-8 in one symbol
        bool needsUtf8 = !options.IsGs1 && content.Any(o => o > 0xFF);
        BitMatrix matrix = needsUtf8
            ? DataMatrixEncoder.EncodeBytes(Encoding.UTF8.GetBytes(content), options)
            : DataMatrixEncoder.Encode(content, options);

        return matrix.ToModules();
    }
}
