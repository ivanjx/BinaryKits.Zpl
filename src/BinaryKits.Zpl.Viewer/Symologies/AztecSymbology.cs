using CodeGlyphX;
using CodeGlyphX.Aztec;

namespace BinaryKits.Zpl.Viewer.Symologies;

public static class AztecSymbology
{
    /// <summary>
    /// Encodes the field data of a ^BO
    /// </summary>
    /// <param name="content"></param>
    /// <param name="errorControl">
    /// 1 to 99 for the error correction in percent, 101 to 104 for a compact symbol with 1 to 4 layers, 201 to 232 for a
    /// full-range symbol with 1 to 32 layers, the default error correction for other values
    /// </param>
    /// <returns>modules by row</returns>
    /// <exception cref="System.ArgumentException">The data does not fit.</exception>
    public static bool[][] Encode(string content, int errorControl)
    {
        AztecEncodeOptions options = new();

        if (errorControl is >= 1 and <= 99)
        {
            options.ErrorCorrectionPercent = errorControl;
        }
        else if (errorControl is >= 101 and <= 104)
        {
            options.Layers = errorControl - 100;
            options.Compact = true;
        }
        else if (errorControl is >= 201 and <= 232)
        {
            options.Layers = errorControl - 200;
            options.Compact = false;
        }

        return AztecCode.Encode(content, options).Modules.ToModules();
    }
}
