using System;
using System.Linq;

namespace BinaryKits.Zpl.Viewer.Symologies;

/// <summary>
/// TCIF Linked Code 39: a Code 39 with a MicroPDF417 on top, laid out as in US 2001/0045461 A1
/// </summary>
public static class Tlc39Symbology
{
    private const int EciLength = 6;
    private const int MaximumFieldLength = 25;
    private const int MaximumAdditionalLength = 150;
    private const int QuietZone = 10;

    /// <summary>
    /// Encodes the field data of a ^BT
    /// </summary>
    /// <param name="content">six digits, and optionally the serial number and additional fields, each after a comma</param>
    /// <param name="moduleWidth">of the Code 39, in dots</param>
    /// <param name="wideToNarrowRatio">of the Code 39</param>
    /// <param name="height">of the Code 39, in dots</param>
    /// <param name="microPdfModuleWidth">in dots</param>
    /// <param name="microPdfRowHeight">in dots</param>
    /// <exception cref="ArgumentException">The data has no six digits, or a field is empty, too long or not alphanumeric.</exception>
    public static StackedSymbol Encode(
        string content,
        int moduleWidth,
        double wideToNarrowRatio,
        int height,
        int microPdfModuleWidth,
        int microPdfRowHeight)
    {
        ArgumentException.ThrowIfNullOrEmpty(content);

        if (content.Length < EciLength || !content.Take(EciLength).All(char.IsAsciiDigit))
        {
            throw new ArgumentException("TLC39 starts with six digits.", nameof(content));
        }

        int wide = (int)Math.Floor(wideToNarrowRatio * moduleWidth);
        bool[] code39 = Code39Symbology.Encode(content[..EciLength]).ApplyWidths(moduleWidth, wide);

        if (content.Length <= EciLength + 1 || content[EciLength] != ',')
        {
            return new StackedSymbol([code39], [height]);
        }

        string additional = content[(EciLength + 1)..];
        string[] fields = additional.Split(',');

        if (additional.Length > MaximumAdditionalLength
            || fields.Any(field => field.Length is 0 or > MaximumFieldLength || !field.All(char.IsAsciiLetterOrDigit)))
        {
            throw new ArgumentException("The serial number and the additional fields have 1 to 25 letters and digits.", nameof(content));
        }

        StackedSymbol microPdf = MicroPdf417Symbology.EncodeLinked(string.Join('\u001D', fields), microPdfModuleWidth, microPdfRowHeight);

        // Tells a scanner about the MicroPDF417: the character T alone, after the quiet zone of the Code 39
        int characterWidth = 6 * moduleWidth + 3 * wide;
        ReadOnlySpan<bool> linkageFlag = Code39Symbology.Encode("T")
            .ApplyWidths(moduleWidth, wide)
            .AsSpan(characterWidth + moduleWidth, characterWidth);
        int linkageFlagStart = code39.Length + QuietZone * moduleWidth;

        // The MicroPDF417 starts above the first space of the Code 39
        int microPdfStart = moduleWidth;
        int width = Math.Max(linkageFlagStart + characterWidth, microPdfStart + microPdf.Rows[0].Length);

        bool[][] rows = new bool[microPdf.Rows.Length + 1][];

        for (int row = 0; row < microPdf.Rows.Length; row++)
        {
            rows[row] = new bool[width];
            microPdf.Rows[row].CopyTo(rows[row], microPdfStart);
        }

        bool[] linear = new bool[width];
        code39.CopyTo(linear, 0);
        linkageFlag.CopyTo(linear.AsSpan(linkageFlagStart));
        rows[^1] = linear;

        return new StackedSymbol(rows, [.. microPdf.RowHeights, height]);
    }

    /// <summary>
    /// Sizes of the parameters that a ^BT omits
    /// </summary>
    public static (int ModuleWidth, int Height, int MicroPdfModuleWidth, int MicroPdfRowHeight) GetDefaultSizes(int dpmm)
    {
        return dpmm switch
        {
            24 => (4, 120, 4, 8),
            12 => (2, 60, 2, 4),
            _ => (2, 40, 2, 4)
        };
    }
}
