namespace BinaryKits.Zpl.Viewer.Symologies;

/// <summary>
/// Symbol whose rows can have different heights
/// </summary>
/// <param name="Rows">dots by row, true for black. All rows have the same width.</param>
/// <param name="RowHeights">height of each row in dots</param>
public sealed record StackedSymbol(bool[][] Rows, int[] RowHeights);
