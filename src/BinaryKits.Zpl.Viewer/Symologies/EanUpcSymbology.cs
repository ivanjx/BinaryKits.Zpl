using CodeGlyphX;
using CodeGlyphX.Ean;
using CodeGlyphX.UpcE;

using System;

namespace BinaryKits.Zpl.Viewer.Symologies;

public static class EanUpcSymbology
{
    /// <param name="content">12 digits, the check digit is added</param>
    public static bool[] EncodeEan13(string content)
    {
        return EanEncoder.Encode(content).ToModules();
    }

    /// <param name="content">7 digits, the check digit is added</param>
    public static bool[] EncodeEan8(string content)
    {
        return EanEncoder.Encode(content).ToModules();
    }

    /// <param name="content">11 digits, the check digit is added</param>
    public static bool[] EncodeUpcA(string content)
    {
        return EncodeEan13($"0{content}");
    }

    /// <param name="content">number system 0 or 1 and 6 digits</param>
    public static bool[] EncodeUpcE(string content)
    {
        UpcENumberSystem numberSystem = content[0] switch
        {
            '0' => UpcENumberSystem.Zero,
            '1' => UpcENumberSystem.One,
            _ => throw new ArgumentException("The number system must be 0 or 1.", nameof(content))
        };

        return UpcEEncoder.Encode(content[1..], numberSystem).ToModules();
    }

    /// <param name="content">number system and 6 digits of a UPC-E barcode</param>
    /// <returns>11 digits of the UPC-A barcode, without the check digit</returns>
    public static string ExpandUpcE(string content)
    {
        string numberSystem = content[..1];
        string digits = content.Substring(1, 6);

        return digits[5] switch
        {
            '0' or '1' or '2' => $"{numberSystem}{digits[..2]}{digits[5]}0000{digits[2..5]}",
            '3' => $"{numberSystem}{digits[..3]}00000{digits[3..5]}",
            '4' => $"{numberSystem}{digits[..4]}00000{digits[4]}",
            _ => $"{numberSystem}{digits[..5]}0000{digits[5]}"
        };
    }
}
