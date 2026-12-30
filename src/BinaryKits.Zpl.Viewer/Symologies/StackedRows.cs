using CodeGlyphX;

using System;

namespace BinaryKits.Zpl.Viewer.Symologies;

/// <summary>
/// Converts modules to the rows in dots of a <see cref="StackedSymbol"/>
/// </summary>
internal static class StackedRows
{
    /// <returns>dots of one row, true for a dark one</returns>
    public static bool[] GetRow(this BitMatrix matrix, int row, int moduleWidth)
    {
        bool[] dots = new bool[matrix.Width * moduleWidth];

        for (int column = 0; column < matrix.Width; column++)
        {
            if (matrix[column, row])
            {
                dots.AsSpan(column * moduleWidth, moduleWidth).Fill(true);
            }
        }

        return dots;
    }

    /// <summary>
    /// Applies the widths to modules that start with a bar and have one module per narrow and several per wide element
    /// </summary>
    public static bool[] ApplyWidths(this bool[] modules, int narrow, int wide)
    {
        int length = 0;

        for (int start = 0; start < modules.Length;)
        {
            int end = GetElementEnd(modules, start);
            length += end - start == 1 ? narrow : wide;
            start = end;
        }

        bool[] dots = new bool[length];
        int position = 0;

        for (int start = 0; start < modules.Length;)
        {
            int end = GetElementEnd(modules, start);
            int width = end - start == 1 ? narrow : wide;
            dots.AsSpan(position, width).Fill(modules[start]);
            position += width;
            start = end;
        }

        return dots;
    }

    private static int GetElementEnd(bool[] modules, int start)
    {
        int end = start + 1;

        while (end < modules.Length && modules[end] == modules[start])
        {
            end++;
        }

        return end;
    }
}
