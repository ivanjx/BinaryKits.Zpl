using BinaryKits.Zpl.Label;

using CodeGlyphX;

using System;

namespace BinaryKits.Zpl.Viewer.Symologies;

public static class QrCodeSymbology
{
    // Function code for GS1 data, written like the start of a Code 128 barcode
    private const string Gs1Prefix = ">;>8";

    /// <summary>
    /// Encodes the data of a ^BQ, or other text
    /// </summary>
    /// <param name="content">data without error correction level and input mode, GS1 when it starts with &gt;;&gt;8</param>
    /// <param name="errorCorrectionLevel"></param>
    /// <param name="mask">0 to 7, the best one for other values</param>
    /// <param name="declareEncoding">declare UTF-8 for ASCII text too, as in the symbols of ^BQ</param>
    /// <returns>modules by row</returns>
    /// <exception cref="ArgumentException">The data does not fit.</exception>
    public static bool[][] Encode(string content, ErrorCorrectionLevel errorCorrectionLevel, int? mask = null, bool declareEncoding = true)
    {
        ArgumentNullException.ThrowIfNull(content);

        QrEncodingOptions options = new()
        {
            ErrorCorrectionLevel = errorCorrectionLevel switch
            {
                ErrorCorrectionLevel.UltraHighReliability => QrErrorCorrectionLevel.H,
                ErrorCorrectionLevel.HighReliability => QrErrorCorrectionLevel.Q,
                ErrorCorrectionLevel.HighDensity => QrErrorCorrectionLevel.L,
                _ => QrErrorCorrectionLevel.M
            },
            ForceMask = mask is >= 0 and <= 7 ? mask : null,
            EciMode = declareEncoding ? QrEciMode.Always : QrEciMode.Auto,
            SingleSegment = true
        };

        bool isGs1 = content.Length > Gs1Prefix.Length && content.StartsWith(Gs1Prefix, StringComparison.Ordinal);
        QrCode qrCode = isGs1
            ? QrCodeEncoder.EncodeGs1(content[Gs1Prefix.Length..], options)
            : QrCodeEncoder.EncodeText(content, options);

        return qrCode.Modules.ToModules();
    }
}
