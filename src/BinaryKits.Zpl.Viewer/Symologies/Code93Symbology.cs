using CodeGlyphX.Code93;

using System;
using System.Text;

namespace BinaryKits.Zpl.Viewer.Symologies;

public static class Code93Symbology
{
    private const string alphabet = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ-. $/+%abcd";
    private const string displayAlphabet = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ-. $/+%!#&@";
    public const string StartStopInterpretationCharacter = "▯";

    /// <summary>
    /// Encodes the content with its check digits. All of ASCII is allowed.
    /// </summary>
    public static bool[] Encode(string content)
    {
        // The library writes the four shift characters as U+00F1 to U+00F4
        string symbols = ConvertToExtended(content)
            .Replace('a', '\u00F1')
            .Replace('b', '\u00F2')
            .Replace('c', '\u00F3')
            .Replace('d', '\u00F4');

        return Code93Encoder.Encode(symbols).ToModules();
    }

    public static string BuildInterpretation(string content, bool includeCheckDigits)
    {
        string interpretation = StartStopInterpretationCharacter + content;

        if (!includeCheckDigits)
        {
            return interpretation + StartStopInterpretationCharacter;
        }

        string extended = ConvertToExtended(content);
        int checkC = ComputeChecksumIndex(extended, 20);
        extended += alphabet[checkC];
        int checkK = ComputeChecksumIndex(extended, 15);

        return interpretation +
            MapDisplayChar(alphabet[checkC]) +
            MapDisplayChar(alphabet[checkK]) +
            StartStopInterpretationCharacter;
    }

    private static int ComputeChecksumIndex(string content, int maxWeight)
    {
        int weight = 1;
        int total = 0;

        for (int i = content.Length - 1; i >= 0; i--)
        {
            int index = alphabet.IndexOf(content[i]);

            if (index < 0)
            {
                throw new ArgumentException("Invalid Code 93 content.", nameof(content));
            }

            total += index * weight;

            if (++weight > maxWeight)
            {
                weight = 1;
            }
        }

        return total % 47;
    }

    private static char MapDisplayChar(char character)
    {
        int index = alphabet.IndexOf(character);

        if (index < 0)
        {
            throw new ArgumentException("Invalid Code 93 character.", nameof(character));
        }

        return displayAlphabet[index];
    }

    private static string ConvertToExtended(string content)
    {
        StringBuilder extendedContent = new(content.Length * 2);

        foreach (char character in content)
        {
            if (character == 0)
            {
                extendedContent.Append("bU");
            }
            else if (character <= 26)
            {
                extendedContent.Append('a');
                extendedContent.Append((char)('A' + character - 1));
            }
            else if (character <= 31)
            {
                extendedContent.Append('b');
                extendedContent.Append((char)('A' + character - 27));
            }
            else if (character is ' ' or '$' or '%' or '+')
            {
                extendedContent.Append(character);
            }
            else if (character <= ',')
            {
                extendedContent.Append('c');
                extendedContent.Append((char)('A' + character - '!'));
            }
            else if (character <= '9')
            {
                extendedContent.Append(character);
            }
            else if (character == ':')
            {
                extendedContent.Append("cZ");
            }
            else if (character <= '?')
            {
                extendedContent.Append('b');
                extendedContent.Append((char)('F' + character - ';'));
            }
            else if (character == '@')
            {
                extendedContent.Append("bV");
            }
            else if (character <= 'Z')
            {
                extendedContent.Append(character);
            }
            else if (character <= '_')
            {
                extendedContent.Append('b');
                extendedContent.Append((char)('K' + character - '['));
            }
            else if (character == '`')
            {
                extendedContent.Append("bW");
            }
            else if (character <= 'z')
            {
                extendedContent.Append('d');
                extendedContent.Append((char)('A' + character - 'a'));
            }
            else if (character <= 127)
            {
                extendedContent.Append('b');
                extendedContent.Append((char)('P' + character - '{'));
            }
            else
            {
                throw new ArgumentException($"Requested content contains a non-encodable character: '{character}'", nameof(content));
            }
        }

        return extendedContent.ToString();
    }
}
