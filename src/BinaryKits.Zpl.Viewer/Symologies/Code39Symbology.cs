using CodeGlyphX.Code39;

using System;
using System.Buffers;

namespace BinaryKits.Zpl.Viewer.Symologies;

public static class Code39Symbology
{
    private static readonly SearchValues<char> charset = SearchValues.Create("0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ-. $/+%");

    /// <summary>
    /// Encodes the content between the start and stop character, as full ASCII when it has other characters than Code 39
    /// </summary>
    /// <returns>one module per narrow and several per wide element</returns>
    public static bool[] Encode(string content)
    {
        bool isFullAscii = content.AsSpan().ContainsAnyExcept(charset);

        return Code39Encoder.Encode(content, includeChecksum: false, fullAsciiMode: isFullAscii).ToModules();
    }
}
