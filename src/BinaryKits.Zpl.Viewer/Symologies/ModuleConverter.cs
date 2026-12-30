using CodeGlyphX;

using System;

namespace BinaryKits.Zpl.Viewer.Symologies;

/// <summary>
/// Converts the symbols of the encoder library, which stay out of the public signatures
/// </summary>
internal static class ModuleConverter
{
    /// <returns>modules from left to right, true for a bar</returns>
    public static bool[] ToModules(this Barcode1D barcode)
    {
        bool[] modules = new bool[barcode.TotalModules];
        int position = 0;

        foreach (BarSegment segment in barcode.Segments)
        {
            if (segment.IsBar)
            {
                modules.AsSpan(position, segment.Modules).Fill(true);
            }

            position += segment.Modules;
        }

        return modules;
    }

    /// <returns>modules by row, true for a dark module</returns>
    public static bool[][] ToModules(this BitMatrix matrix)
    {
        bool[][] modules = new bool[matrix.Height][];

        for (int row = 0; row < modules.Length; row++)
        {
            modules[row] = new bool[matrix.Width];

            for (int column = 0; column < matrix.Width; column++)
            {
                modules[row][column] = matrix[column, row];
            }
        }

        return modules;
    }
}
