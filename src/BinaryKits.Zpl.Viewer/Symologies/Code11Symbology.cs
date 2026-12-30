using BinaryKits.Zpl.Label;

using CodeGlyphX.Code11;

using System;

namespace BinaryKits.Zpl.Viewer.Symologies;

public static class Code11Symbology
{
    private const string Charset = "0123456789-";
    public const string StartStopInterpretationCharacter = "▵";
    public const string LargeStopInterpretationCharacter = "△";

    public static (bool[] Data, string Interpretation) Encode(string content, Code11CheckDigitCount checkDigitCount)
    {
        if (content == null)
        {
            throw new ArgumentNullException(nameof(content));
        }

        if (content.Length == 0)
        {
            throw new ArgumentException("Barcode content cannot be empty.", nameof(content));
        }

        if (content.AsSpan().ContainsAnyExcept(Charset))
        {
            throw new ArgumentException("Barcode content can only have digits and dashes.", nameof(content));
        }

        string encodedContent = content + BuildCheckDigits(content, checkDigitCount);
        string stopInterpretationCharacter = checkDigitCount == Code11CheckDigitCount.Two
            ? LargeStopInterpretationCharacter
            : StartStopInterpretationCharacter;

        bool[] data = Code11Encoder.Encode(encodedContent, includeChecksum: false).ToModules();

        return (data, StartStopInterpretationCharacter + encodedContent + stopInterpretationCharacter);
    }

    private static string BuildCheckDigits(string content, Code11CheckDigitCount checkDigitCount)
    {
        char cCheckDigit = ComputeCheckDigit(content, 10);
        if (checkDigitCount == Code11CheckDigitCount.One)
        {
            return cCheckDigit.ToString();
        }

        char kCheckDigit = ComputeCheckDigit(content + cCheckDigit, 9);
        return new string([cCheckDigit, kCheckDigit]);
    }

    private static char ComputeCheckDigit(string content, int maximumWeight)
    {
        int weight = 1;
        int sum = 0;

        for (int i = content.Length - 1; i >= 0; i--)
        {
            int value = Charset.IndexOf(content[i]);
            sum += value * weight;
            weight += 1;

            if (weight > maximumWeight)
            {
                weight = 1;
            }
        }

        return Charset[sum % 11];
    }
}
