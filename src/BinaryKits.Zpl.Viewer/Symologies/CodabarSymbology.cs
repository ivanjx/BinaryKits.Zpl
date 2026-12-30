using CodeGlyphX.Codabar;

using System;

namespace BinaryKits.Zpl.Viewer.Symologies;

public static class CodabarSymbology
{
    /// <summary>
    /// Encodes the content between the start and stop character. Content that already has both is encoded as it is.
    /// </summary>
    /// <returns>one module per narrow and several per wide element</returns>
    public static (bool[] Data, string Interpretation) Encode(string content, char start, char stop)
    {
        if (string.IsNullOrEmpty(content))
        {
            throw new ArgumentException("Barcode content cannot be empty.", nameof(content));
        }

        // The encoder would leave out spaces at the ends
        if (content.Contains(' '))
        {
            throw new ArgumentException("Barcode content can only have digits and -$:/.+", nameof(content));
        }

        return (CodabarEncoder.Encode(content, start, stop).ToModules(), $"{start}{content}{stop}");
    }
}
