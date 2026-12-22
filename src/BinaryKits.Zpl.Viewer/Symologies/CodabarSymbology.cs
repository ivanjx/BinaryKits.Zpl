using System;

using ZXing.OneD;

namespace BinaryKits.Zpl.Viewer.Symologies;

public static class CodabarSymbology
{
    /// <summary>
    /// Start and stop characters <see cref="CodaBarWriter"/> accepts in the content, with their alternate names
    /// </summary>
    private const string StartStopCharacters = "ABCDTN*E";

    /// <summary>
    /// Encodes the content between the start and stop character. Content that already has both is encoded as it is.
    /// </summary>
    public static (bool[] Data, string Interpretation) Encode(string content, char start, char stop)
    {
        if (string.IsNullOrEmpty(content))
        {
            throw new ArgumentException("Barcode content cannot be empty.", nameof(content));
        }

        string interpretation = $"{start}{content}{stop}";
        bool[] data = new CodaBarWriter().encode(HasStartAndStop(content) ? content : interpretation);

        return (data, interpretation);
    }

    private static bool HasStartAndStop(string content)
    {
        return content.Length > 1
            && StartStopCharacters.Contains(char.ToUpperInvariant(content[0]))
            && StartStopCharacters.Contains(char.ToUpperInvariant(content[^1]));
    }
}
